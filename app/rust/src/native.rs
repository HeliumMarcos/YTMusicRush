use crate::Event;
use eframe::egui;
use raw_window_handle::{HasWindowHandle, RawWindowHandle};
use std::{
    cell::Cell,
    sync::mpsc::Sender,
    time::{Duration, Instant},
};
use windows::{
    Win32::{
        Foundation::{HWND, POINTL},
        System::{
            Com::{DVASPECT_CONTENT, FORMATETC, IDataObject, TYMED_HGLOBAL},
            Memory::{GlobalLock, GlobalSize, GlobalUnlock},
            Ole::*,
            SystemServices::MODIFIERKEYS_FLAGS,
        },
        UI::{
            Shell::*,
            WindowsAndMessaging::{IDI_INFORMATION, LoadIconW},
        },
    },
    core::implement,
};
use windows_core::Result;
use ytmusicrush::parse;

#[implement(IDropTarget)]
struct DropTarget {
    sender: Sender<Event>,
    context: egui::Context,
    accepts: Cell<bool>,
}

fn format() -> FORMATETC {
    FORMATETC {
        cfFormat: CF_UNICODETEXT.0,
        dwAspect: DVASPECT_CONTENT.0,
        lindex: -1,
        tymed: TYMED_HGLOBAL.0 as u32,
        ..Default::default()
    }
}
fn extract(words: &[u16]) -> Option<String> {
    let end = words.iter().position(|w| *w == 0)?;
    let text = String::from_utf16(&words[..end]).ok()?;
    let links: Vec<_> = text.split_whitespace().collect();
    if links.is_empty() || links.len() > 100 {
        return None;
    }
    let normalized = links
        .iter()
        .map(|s| parse(s).map(|l| l.url))
        .collect::<Option<Vec<_>>>()?;
    Some(normalized.join(" "))
}
fn read_text(data: &IDataObject) -> Option<String> {
    // OLE owns the medium. Never retain a pointer after GlobalUnlock.
    unsafe {
        let mut medium = data.GetData(&format()).ok()?;
        let mut value = None;
        if medium.tymed == TYMED_HGLOBAL.0 as u32 {
            let mem = medium.u.hGlobal;
            let bytes = GlobalSize(mem);
            if (2..=409_600).contains(&bytes) {
                let ptr = GlobalLock(mem);
                if !ptr.is_null() {
                    value = extract(std::slice::from_raw_parts(ptr.cast::<u16>(), bytes / 2));
                    let _ = GlobalUnlock(mem);
                }
            }
        }
        ReleaseStgMedium(&mut medium);
        value
    }
}
fn effect(out: *mut DROPEFFECT, enabled: bool) {
    // OLE provides an in/out bit mask of allowed operations.
    if let Some(effect) = unsafe { out.as_mut() } {
        *effect = if enabled && effect.0 & DROPEFFECT_COPY.0 != 0 {
            DROPEFFECT_COPY
        } else {
            DROPEFFECT_NONE
        };
    }
}
impl IDropTarget_Impl for DropTarget_Impl {
    fn DragEnter(
        &self,
        data: Option<&IDataObject>,
        _: MODIFIERKEYS_FLAGS,
        _: &POINTL,
        out: *mut DROPEFFECT,
    ) -> Result<()> {
        self.accepts
            .set(data.is_some_and(|d| unsafe { d.QueryGetData(&format()).is_ok() }));
        effect(out, self.accepts.get());
        Ok(())
    }
    fn DragOver(&self, _: MODIFIERKEYS_FLAGS, _: &POINTL, out: *mut DROPEFFECT) -> Result<()> {
        effect(out, self.accepts.get());
        Ok(())
    }
    fn DragLeave(&self) -> Result<()> {
        self.accepts.set(false);
        Ok(())
    }
    fn Drop(
        &self,
        data: Option<&IDataObject>,
        _: MODIFIERKEYS_FLAGS,
        _: &POINTL,
        out: *mut DROPEFFECT,
    ) -> Result<()> {
        self.accepts.set(false);
        let text = data.and_then(read_text);
        effect(out, text.is_some());
        let _ = self.sender.send(match text {
            Some(value) => Event::Dropped(value),
            None => Event::Notice("Arraste um link de vídeo ou playlist do YouTube.".into()),
        });
        self.context.request_repaint();
        Ok(())
    }
}

pub struct Desktop {
    hwnd: HWND,
    until: Option<Instant>,
    count: usize,
    failures: usize,
}
impl Desktop {
    pub fn attach(cc: &eframe::CreationContext<'_>, sender: Sender<Event>) -> Option<Self> {
        let RawWindowHandle::Win32(h) = cc.window_handle().ok()?.as_raw() else {
            return None;
        };
        let hwnd = HWND(h.hwnd.get() as _);
        let target: IDropTarget = DropTarget {
            sender,
            context: cc.egui_ctx.clone(),
            accepts: Cell::new(false),
        }
        .into();
        // winit registers its file-only drop target on this thread before creation.
        unsafe {
            OleInitialize(None).ok()?;
            let _ = RevokeDragDrop(hwnd);
            if RegisterDragDrop(hwnd, &target).is_err() {
                OleUninitialize();
                return None;
            }
        }
        Some(Self {
            hwnd,
            until: None,
            count: 0,
            failures: 0,
        })
    }
    fn icon(&self) -> NOTIFYICONDATAW {
        NOTIFYICONDATAW {
            cbSize: size_of::<NOTIFYICONDATAW>() as u32,
            hWnd: self.hwnd,
            uID: 1,
            ..Default::default()
        }
    }
    pub fn notify(&mut self, ctx: &egui::Context, title: &str, failed: bool) {
        self.count += 1;
        self.failures += usize::from(failed);
        let text = if self.count == 1 {
            format!("{} • {title}", if failed { "Falha" } else { "Concluído" })
        } else {
            format!(
                "Concluídos: {}   •   Falhas: {}",
                self.count - self.failures,
                self.failures
            )
        };
        let mut icon = self.icon();
        icon.uFlags = NIF_INFO | NIF_ICON | NIF_TIP;
        icon.dwInfoFlags = if self.failures > 0 {
            NIIF_ERROR
        } else {
            NIIF_INFO
        };
        for (buf, value) in [
            (&mut icon.szTip[..], "YTMusicRush"),
            (&mut icon.szInfoTitle[..], "YTMusicRush"),
            (&mut icon.szInfo[..], text.as_str()),
        ] {
            let limit = buf.len() - 1;
            for (slot, c) in buf.iter_mut().take(limit).zip(value.encode_utf16()) {
                *slot = c
            }
        }
        unsafe {
            icon.hIcon = LoadIconW(None, IDI_INFORMATION).unwrap_or_default();
            if !Shell_NotifyIconW(NIM_MODIFY, &icon).as_bool() {
                let _ = Shell_NotifyIconW(NIM_ADD, &icon);
            }
        }
        self.until = Some(Instant::now() + Duration::from_secs(10));
        ctx.request_repaint_after(Duration::from_secs(10));
    }
    pub fn tick(&mut self, ctx: &egui::Context) {
        if let Some(until) = self.until {
            if until <= Instant::now() {
                self.hide()
            } else {
                ctx.request_repaint_after(until.saturating_duration_since(Instant::now()))
            }
        }
    }
    fn hide(&mut self) {
        if self.until.take().is_some() {
            unsafe {
                let _ = Shell_NotifyIconW(NIM_DELETE, &self.icon());
            }
        }
        self.count = 0;
        self.failures = 0;
    }
}
impl Drop for Desktop {
    fn drop(&mut self) {
        self.hide();
        unsafe {
            let _ = RevokeDragDrop(self.hwnd);
            OleUninitialize();
        }
    }
}
#[test]
fn drag_text() {
    let decode = |s: &str| extract(&s.encode_utf16().collect::<Vec<_>>());
    assert!(
        decode("https://youtu.be/abcdefghijk\0")
            .unwrap()
            .contains("watch?v=")
    );
    assert!(decode("https://youtu.be/abcdefghijk").is_none());
    assert!(decode("file:///local\0").is_none());
    assert!(decode("https://youtu.be/abcdefghijk https://bad.invalid/\0").is_none());
}
