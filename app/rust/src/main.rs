#![cfg_attr(not(test), windows_subsystem = "windows")]
mod credentials;
mod engine;
mod ipc;
mod native;
mod store;
mod ui;
mod updates;
use eframe::egui::{self, ViewportCommand};
use engine::Stop;
use serde_json::{Value, json};
use std::{
    collections::{HashMap, HashSet},
    path::PathBuf,
    sync::{
        atomic::Ordering,
        mpsc::{self, Receiver, Sender},
    },
    thread,
    time::{Duration, Instant},
};
use store::{Job, Library, Status::*};
use updates::{Kind, Release};
use ytmusicrush::{Link, home, parse};
enum Event {
    Progress(Box<Job>, bool),
    Browser(Value, tokio::sync::oneshot::Sender<Value>),
    Notice(String),
    Dropped(String),
    Inspected(String, Link, Result<Value, String>),
    Checked(Result<Option<Release>, String>),
    Maintained(String),
}
enum Dialog {
    Settings,
    Choice(Link),
    Inspect(String, Stop),
    Tracks(Link, String, Vec<(usize, String, String, bool)>, usize),
    Update(Release),
}
struct App {
    path: PathBuf,
    db: Library,
    tx: Sender<Event>,
    rx: Receiver<Event>,
    active: HashMap<String, Stop>,
    dirty: bool,
    last_save: Instant,
    save_error: Option<String>,
    url: String,
    notice: String,
    filter: usize,
    query: String,
    order: usize,
    select_mode: bool,
    selected: HashSet<String>,
    undo: Vec<(usize, Job)>,
    dialog: Option<Dialog>,
    maintenance: bool,
    profile: String,
    token: String,
    draft: Option<store::Settings>,
    isolated: bool,
    desktop: Option<native::Desktop>,
    pasted: bool,
    release: Option<Release>,
}
impl App {
    fn new(path: PathBuf, db: Library, ctx: &egui::Context, isolated: bool) -> Self {
        let (tx, rx) = mpsc::channel();
        if !isolated {
            ipc::listen(tx.clone(), ctx.clone())
        }
        let app = Self {
            path,
            db,
            tx,
            rx,
            active: Default::default(),
            dirty: false,
            last_save: Instant::now(),
            save_error: None,
            url: String::new(),
            notice: String::new(),
            filter: 0,
            query: String::new(),
            order: 0,
            select_mode: false,
            selected: Default::default(),
            undo: vec![],
            dialog: None,
            maintenance: false,
            profile: String::new(),
            token: String::new(),
            draft: None,
            isolated,
            desktop: None,
            pasted: false,
            release: None,
        };
        if !isolated && app.db.settings.check_app_updates {
            app.check(ctx, Kind::App)
        }
        app
    }
    fn work(&self, ctx: &egui::Context, f: impl FnOnce() -> Event + Send + 'static) {
        let tx = self.tx.clone();
        let ctx = ctx.clone();
        thread::spawn(move || {
            let _ = tx.send(f());
            ctx.request_repaint();
        });
    }
    fn check(&self, ctx: &egui::Context, k: Kind) {
        let path = self.path.with_file_name("github-access.bin");
        let cli = self
            .db
            .settings
            .extra
            .get("useGitHubCli")
            .and_then(Value::as_bool)
            .unwrap_or(false);
        let isolated = self.isolated;
        self.work(ctx, move || {
            Event::Checked(
                updates::check(k, (!isolated).then_some((path.as_path(), cli)))
                    .map_err(|e| e.to_string()),
            )
        })
    }
    fn persist(&mut self) -> bool {
        if !self.dirty {
            return true;
        }
        self.last_save = Instant::now();
        match self.db.save(&self.path) {
            Ok(()) => {
                self.dirty = false;
                self.save_error = None;
                true
            }
            Err(e) => {
                self.save_error = Some(format!("Falha ao salvar a fila • {e}"));
                false
            }
        }
    }
    fn enqueue(
        &mut self,
        url: String,
        title: String,
        list: Option<String>,
        album: Option<String>,
        track: usize,
    ) -> anyhow::Result<()> {
        let job = Job::new(&self.db.settings, url, title, list, album, track);
        self.db.add(job)?;
        self.dirty = true;
        self.filter = 0;
        self.query.clear();
        Ok(())
    }
    fn analyze(&mut self, ctx: &egui::Context, l: Link) {
        let key = store::id();
        let stop = Stop::default();
        self.dialog = Some(Dialog::Inspect(key.clone(), stop.clone()));
        self.work(ctx, move || {
            let result =
                engine::inspect(&l.url, l.list.is_some(), &stop).map_err(|e| e.to_string());
            Event::Inspected(key, l, result)
        })
    }
    fn submit(&mut self, ctx: &egui::Context, l: Link) -> anyhow::Result<bool> {
        match (&l.video, &l.list) {
            (Some(_), Some(_)) => self.dialog = Some(Dialog::Choice(l)),
            (Some(v), None) => {
                self.enqueue(v.clone(), "Música do YouTube".into(), None, None, 0)?;
                self.notice = "Música adicionada à fila.".into();
                self.url.clear();
                return Ok(false);
            }
            _ => self.analyze(ctx, l),
        }
        Ok(true)
    }
    fn receive(&mut self, ctx: &egui::Context) {
        while let Ok(event) = self.rx.try_recv() {
            match event {
                Event::Notice(s) => self.notice = s,
                Event::Dropped(text) => {
                    if self.dialog.is_none() && !self.maintenance {
                        self.url = text;
                        self.pasted = true;
                        ctx.send_viewport_cmd(ViewportCommand::Focus);
                    }
                }
                Event::Browser(req, reply) => {
                    ctx.send_viewport_cmd(ViewportCommand::Minimized(false));
                    ctx.send_viewport_cmd(ViewportCommand::Focus);
                    let result = if req["action"] == "download" {
                        if self.dialog.is_some() || self.maintenance {
                            json!({"ok":false,"message":"Finalize a escolha aberta no aplicativo."})
                        } else {
                            let l = parse(req["url"].as_str().unwrap()).unwrap();
                            match self.submit(ctx, l) {
                                Ok(choice) => {
                                    json!({"ok":self.persist(),"requiresChoice":choice,"message":if self.save_error.is_some(){"Erro ao salvar a fila"}else if choice{"Escolha música ou playlist no aplicativo."}else{"Música adicionada à fila."}})
                                }
                                Err(e) => json!({"ok":false,"message":e.to_string()}),
                            }
                        }
                    } else {
                        json!({"ok":true,"message":"Fila aberta."})
                    };
                    let _ = reply.send(result);
                }
                Event::Progress(job, done) => {
                    let stopped = self
                        .active
                        .get(&job.id)
                        .is_none_or(|s| s.load(Ordering::Relaxed));
                    if done {
                        self.active.remove(&job.id);
                    }
                    if stopped {
                        continue;
                    }
                    if let Some(old) = self.db.jobs.iter_mut().find(|j| j.id == job.id) {
                        let changed = old.status != job.status;
                        if job.status == Completed {
                            self.db.media.push(job.remember())
                        }
                        if done {
                            self.notice = format!("{} • {}", job.status.label(), job.title);
                            if self.db.settings.notifications
                                && !self.isolated
                                && !ctx.input(|i| i.focused)
                            {
                                if let Some(win) = &mut self.desktop {
                                    win.notify(ctx, &job.title, job.status == Error);
                                }
                                ctx.send_viewport_cmd(ViewportCommand::RequestUserAttention(
                                    egui::UserAttentionType::Informational,
                                ));
                            }
                        }
                        *old = *job;
                        self.dirty = true;
                        if changed || done {
                            self.persist();
                        }
                    }
                }
                Event::Inspected(key, l, result) => {
                    if !matches!(&self.dialog,Some(Dialog::Inspect(k,_)) if k==&key) {
                        continue;
                    }
                    self.dialog = None;
                    match result {
                        Ok(v) => {
                            let title = v["title"].as_str().unwrap_or("Playlist").to_string();
                            let entries = v["entries"]
                                .as_array()
                                .map(Vec::as_slice)
                                .unwrap_or(std::slice::from_ref(&v));
                            let tracks: Vec<_> = entries
                                .iter()
                                .take(100)
                                .enumerate()
                                .filter_map(|(i, x)| {
                                    let id = x["id"].as_str()?;
                                    if id.len() != 11
                                        || matches!(
                                            x["title"].as_str(),
                                            Some("[Deleted video]" | "[Private video]")
                                        )
                                        || matches!(
                                            x["availability"].as_str(),
                                            Some("private" | "premium_only" | "subscriber_only")
                                        )
                                    {
                                        return None;
                                    }
                                    let video = parse(&format!("https://youtu.be/{id}"))?.video?;
                                    Some((
                                        i + 1,
                                        video,
                                        x["title"].as_str().unwrap_or("Música do YouTube").into(),
                                        true,
                                    ))
                                })
                                .collect();
                            if tracks.is_empty() {
                                self.notice = "Nenhuma faixa disponível.".into()
                            } else {
                                let unavailable = entries.len().min(100) - tracks.len();
                                self.dialog = Some(Dialog::Tracks(l, title, tracks, unavailable))
                            }
                        }
                        Err(e) => self.notice = e,
                    }
                }
                Event::Checked(r) => match r {
                    Ok(Some(r)) => {
                        self.notice = format!("Atualização disponível • {}", r.version);
                        self.release = Some(r)
                    }
                    Ok(None) => self.notice = "Versão atualizada.".into(),
                    Err(e) => self.notice = format!("Falha na consulta • {e}"),
                },
                Event::Maintained(msg) => {
                    self.maintenance = false;
                    self.notice = msg;
                }
            }
        }
    }
    fn pump(&mut self, ctx: &egui::Context) {
        if self.maintenance || self.save_error.is_some() {
            return;
        }
        while self.active.len() < self.db.settings.max_concurrent_downloads {
            let Some(j) = self
                .db
                .jobs
                .iter_mut()
                .find(|j| j.status == Queued && !self.active.contains_key(&j.id))
            else {
                break;
            };
            j.status = Preparing;
            let mut job = j.clone();
            self.dirty = true;
            if !self.persist() {
                self.db
                    .jobs
                    .iter_mut()
                    .find(|j| j.id == job.id)
                    .unwrap()
                    .status = Queued;
                break;
            }
            let stop = Stop::default();
            self.active.insert(job.id.clone(), stop.clone());
            let tx = self.tx.clone();
            let repaint = ctx.clone();
            self.work(ctx, move || {
                if let Err(e) = engine::download(&mut job, &stop, |j| {
                    let _ = tx.send(Event::Progress(Box::new(j.clone()), false));
                    repaint.request_repaint();
                }) {
                    job.status = Error;
                    job.error = Some(e.to_string());
                }
                job.speed = 0.;
                job.eta = 0.;
                Event::Progress(Box::new(job), true)
            })
        }
    }
    fn reorder(&mut self, from: &str, to: &str) {
        let position = |id: &str| self.db.jobs.iter().position(|j| j.id == id);
        let (Some(a), Some(b)) = (position(from), position(to)) else {
            return;
        };
        if a == b
            || self.db.jobs[a].status != self.db.jobs[b].status
            || !matches!(self.db.jobs[a].status, Queued | Paused)
        {
            return;
        }
        let job = self.db.jobs.remove(a);
        self.db.jobs.insert(b, job);
        self.order = 0;
        self.dirty = true;
        self.persist();
    }
    fn action(&mut self, ids: &HashSet<String>, a: &str) {
        let mut removed = vec![];
        for i in 0..self.db.jobs.len() {
            let job = &self.db.jobs[i];
            if !ids.contains(&job.id) {
                continue;
            }
            if a == "Tentar novamente" && matches!(job.status, Error | Cancelled) {
                let mut pending = self.db.jobs.iter().filter(|x| x.status.rank() <= 2);
                if pending.clone().count() >= 100 {
                    self.notice = "Fila cheia. Aguarde uma vaga para tentar novamente.".into();
                    continue;
                }
                if pending.any(|other| job.matches(&other.remember())) {
                    self.notice = "Esta música já está na fila.".into();
                    continue;
                }
            }
            let j = &mut self.db.jobs[i];
            match a {
                "Pausar" | "Cancelar" if j.status.rank() <= 2 => {
                    if let Some(s) = self.active.get(&j.id) {
                        s.store(true, Ordering::Relaxed)
                    }
                    j.status = if a == "Pausar" { Paused } else { Cancelled };
                    j.speed = 0.;
                    j.eta = 0.
                }
                "Retomar" | "Tentar novamente"
                    if (a == "Retomar" && j.status == Paused)
                        || (a == "Tentar novamente" && matches!(j.status, Error | Cancelled)) =>
                {
                    j.status = Queued;
                    j.error = None;
                    j.file_path = None;
                }
                "Remover" => {
                    if j.status.rank() == 0 {
                        if let Some(stop) = self.active.get(&j.id) {
                            stop.store(true, Ordering::Relaxed);
                        }
                        j.status = Paused;
                        j.speed = 0.;
                        j.eta = 0.;
                    }
                    removed.push((i, j.clone()));
                    self.selected.remove(&j.id);
                }
                _ => continue,
            }
            self.dirty = true;
        }
        if !removed.is_empty() {
            for (i, _) in removed.iter().rev() {
                self.db.jobs.remove(*i);
            }
            self.undo = removed;
            self.notice = "Removido da lista. Arquivos preservados.".into()
        }
        self.persist();
    }
    fn shutdown(&mut self) {
        #[cfg(feature = "visual-tests")]
        if self.isolated && std::env::var_os("YTMR_RENDER_TEST").is_some() {
            return;
        }
        if let Some(Dialog::Inspect(_, stop)) = &self.dialog {
            stop.store(true, Ordering::Relaxed)
        }
        for s in self.active.values() {
            s.store(true, Ordering::Relaxed)
        }
        for j in &mut self.db.jobs {
            if j.status.rank() <= 1 {
                j.status = Paused;
                j.speed = 0.;
                j.eta = 0.;
                self.dirty = true
            }
        }
        self.persist();
    }
}
impl eframe::App for App {
    fn update(&mut self, ctx: &egui::Context, _: &mut eframe::Frame) {
        #[cfg(feature = "visual-tests")]
        if self.isolated && std::env::var_os("YTMR_RENDER_TEST").is_some() {
            let frame = ctx.cumulative_pass_nr();
            if frame == 0 {
                ctx.set_pixels_per_point(1.);
                if std::env::var_os("TEST_LIGHT").is_some() {
                    self.db.settings.theme = "light".into();
                }
            }
            if frame == 0 {
                for (index, status) in [Completed, Queued, Downloading].into_iter().enumerate() {
                    let mut j = Job::new(
                        &self.db.settings,
                        format!("https://youtu.be/abcdefghij{index}"),
                        format!("Música 000{}", index + 1),
                        None,
                        None,
                        0,
                    );
                    j.status = status;
                    j.channel = "Artista".into();
                    j.best_quality = false;
                    j.progress = 46.;
                    j.speed = 0.;
                    if status == Error {
                        j.error =
                            Some("O YouTube exige autenticação. Abra o vídeo no navegador.".into())
                    }
                    self.db.jobs.push(j);
                }
            }
            if frame == 2 {
                ctx.send_viewport_cmd(ViewportCommand::InnerSize(egui::vec2(
                    if std::env::var_os("TEST_NARROW").is_some() {
                        640.
                    } else {
                        1220.
                    },
                    928.,
                )));
            }
            if frame == 5 {
                match std::env::var("YTMR_RENDER_TEST").unwrap().as_str() {
                    "choice" => {
                        self.dialog = Some(Dialog::Choice(
                            parse("https://youtu.be/abcdefghijk?list=RDabcdefghijk").unwrap(),
                        ))
                    }
                    "settings" => self.dialog = Some(Dialog::Settings),
                    _ => (),
                }
            }
            self.render(ctx);
            if frame == 14 {
                ctx.send_viewport_cmd(ViewportCommand::Screenshot(Default::default()))
            }
            let shot = ctx.input(|i| {
                i.events.iter().find_map(|e| {
                    if let egui::Event::Screenshot { image, .. } = e {
                        Some(image.clone())
                    } else {
                        None
                    }
                })
            });
            if let Some(img) = shot {
                image::save_buffer(
                    self.path.with_file_name("render.png"),
                    &img.pixels
                        .iter()
                        .flat_map(|p| p.to_array())
                        .collect::<Vec<_>>(),
                    img.width() as u32,
                    img.height() as u32,
                    image::ColorType::Rgba8,
                )
                .unwrap();
                self.dirty = false;
                self.db.jobs.clear();
                ctx.send_viewport_cmd(ViewportCommand::Close);
            }
            ctx.request_repaint();
            return;
        }
        if let Some(win) = &mut self.desktop {
            win.tick(ctx);
        }
        self.receive(ctx);
        if ctx.input(|i| i.viewport().close_requested()) {
            if self.maintenance {
                ctx.send_viewport_cmd(ViewportCommand::CancelClose);
                self.notice = "Aguarde a atualização terminar.".into()
            } else {
                self.shutdown();
                if self.save_error.is_none() {
                    return;
                }
                ctx.send_viewport_cmd(ViewportCommand::CancelClose);
            }
        }
        self.render(ctx);
        self.pump(ctx);
        if self.dirty {
            if self.last_save.elapsed() >= Duration::from_secs(2) {
                self.persist();
            }
            ctx.request_repaint_after(Duration::from_secs(2));
        }
    }
    fn on_exit(&mut self) {
        self.shutdown()
    }
}
fn start() -> anyhow::Result<()> {
    let mut args = std::env::args_os();
    let custom = args
        .find(|s| s == "--data-dir")
        .and_then(|_| args.next())
        .map(PathBuf::from);
    let isolated = custom.is_some();
    let _guard = if !isolated {
        let Some(g) = ipc::lock()? else {
            use windows_sys::Win32::UI::WindowsAndMessaging::*;
            unsafe {
                let h = FindWindowW(
                    std::ptr::null(),
                    "YTMusicRush\0".encode_utf16().collect::<Vec<_>>().as_ptr(),
                );
                if !h.is_null() {
                    ShowWindow(h, SW_RESTORE);
                    SetForegroundWindow(h);
                }
            }
            return Ok(());
        };
        Some(g)
    } else {
        None
    };
    let data = custom.unwrap_or_else(|| dirs::data_dir().unwrap().join("YTMusicRush"));
    std::fs::create_dir_all(&data)?;
    let path = data.join("library.json");
    if !isolated {
        updates::recover()?;
        let legacy = data
            .parent()
            .unwrap()
            .join("ytmusic-downloader/library.json");
        if !path.try_exists()? && legacy.is_file() {
            std::fs::copy(legacy, &path)?;
        }
    }
    let db = if cfg!(feature = "visual-tests")
        && isolated
        && std::env::var_os("YTMR_RENDER_TEST").is_some()
    {
        anyhow::ensure!(!path.exists(), "O teste visual exige um perfil vazio");
        Library::default()
    } else {
        Library::load(&path)?
    };
    let icon =
        eframe::icon_data::from_png_bytes(include_bytes!("../../distribution/assets/icon.png"))?;
    let opts = eframe::NativeOptions {
        viewport: egui::ViewportBuilder::default()
            .with_icon(icon)
            .with_inner_size([1220., 928.])
            .with_min_inner_size([640., 528.]),
        ..Default::default()
    };
    eframe::run_native(
        "YTMusicRush",
        opts,
        Box::new(move |cc| {
            ui::fonts(&cc.egui_ctx);
            egui_extras::install_image_loaders(&cc.egui_ctx);
            let mut app = App::new(path, db, &cc.egui_ctx, isolated);
            app.desktop = native::Desktop::attach(cc, app.tx.clone());
            Ok(Box::new(app))
        }),
    )
    .map_err(|e| anyhow::anyhow!("{e}"))
}
fn main() {
    if let Err(e) = start() {
        rfd::MessageDialog::new()
            .set_level(rfd::MessageLevel::Error)
            .set_title("YTMusicRush")
            .set_description(format!("Não foi possível abrir o aplicativo.\n{e}"))
            .show();
        std::process::exit(1)
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn extension_to_queue_and_recovery() {
        let tmp = tempfile::tempdir().unwrap();
        let path = tmp.path().join("library.json");
        let ctx = egui::Context::default();
        let mut app = App::new(path.clone(), Library::default(), &ctx, true);
        for url in [
            "https://youtu.be/abcdefghijk",
            "https://youtu.be/abcdefghijk?list=RDabcdefghijk",
        ] {
            let (s, mut r) = tokio::sync::oneshot::channel();
            app.tx
                .send(Event::Browser(json!({"action":"download","url":url}), s))
                .unwrap();
            app.receive(&ctx);
            let v = r.try_recv().unwrap();
            assert_eq!(v["ok"], true);
            assert_eq!(v["requiresChoice"], url.contains("list="));
        }
        assert_eq!(app.db.jobs.len(), 1);
        assert!(matches!(app.dialog, Some(Dialog::Choice(_))));
        assert_eq!(Library::load(&path).unwrap().jobs[0].status, Paused);
    }
    #[test]
    fn reorder_preserves_identity_and_disk_order() {
        let tmp = tempfile::tempdir().unwrap();
        let path = tmp.path().join("library.json");
        let mut app = App::new(
            path.clone(),
            Library::default(),
            &egui::Context::default(),
            true,
        );
        for i in 0..3 {
            app.enqueue(
                format!("https://youtu.be/abcdefghij{i}"),
                format!("{i}"),
                None,
                None,
                0,
            )
            .unwrap()
        }
        let id = app.db.jobs[0].id.clone();
        app.selected.insert(id.clone());
        app.reorder(&id, &app.db.jobs[2].id.clone());
        assert_eq!(Library::load(&path).unwrap().jobs[2].id, id);
        assert!(app.selected.contains(&id));
    }
    #[test]
    fn retry_and_remove_running() {
        let tmp = tempfile::tempdir().unwrap();
        let ctx = egui::Context::default();
        let mut app = App::new(
            tmp.path().join("library.json"),
            Library::default(),
            &ctx,
            true,
        );
        let make = || {
            Job::new(
                &app.db.settings,
                "https://youtu.be/abcdefghijk".into(),
                "Teste".into(),
                None,
                None,
                0,
            )
        };
        let mut a = make();
        let mut b = make();
        a.status = Error;
        b.status = Error;
        let ids = HashSet::from([a.id.clone(), b.id.clone()]);
        app.db.jobs = vec![a, b];
        app.action(&ids, "Tentar novamente");
        assert_eq!(app.db.jobs[0].status, Queued);
        assert_eq!(app.db.jobs[1].status, Error);
        app.db.jobs[0].status = Downloading;
        let stop = Stop::default();
        let mut late = app.db.jobs[0].clone();
        app.active.insert(late.id.clone(), stop.clone());
        app.action(&ids, "Remover");
        assert!(stop.load(Ordering::Relaxed));
        assert_eq!(app.undo[0].1.status, Paused);
        late.status = Completed;
        app.tx.send(Event::Progress(Box::new(late), true)).unwrap();
        app.receive(&ctx);
        assert!(app.db.jobs.is_empty() && app.db.media.is_empty() && app.active.is_empty());
    }
    #[test]
    fn remove_one_error() {
        let tmp = tempfile::tempdir().unwrap();
        let path = tmp.path().join("library.json");
        let mut app = App::new(
            path.clone(),
            Library::default(),
            &egui::Context::default(),
            true,
        );
        for status in [Completed, Error, Queued, Downloading] {
            let mut j = Job::new(
                &app.db.settings,
                "https://youtu.be/abcdefghijk".into(),
                "Teste".into(),
                None,
                None,
                0,
            );
            j.status = status;
            app.db.jobs.push(j)
        }
        assert_eq!(app.visible(), vec![3, 2, 1, 0]);
        let ids = HashSet::from([app.db.jobs[1].id.clone()]);
        app.action(&ids, "Remover");
        assert_eq!(app.db.jobs.len(), 3);
        assert_eq!(app.undo.len(), 1);
        assert!(
            !Library::load(&path)
                .unwrap()
                .jobs
                .iter()
                .any(|j| j.status == Error)
        );
    }
    #[test]
    #[ignore = "reads a live playlist without downloading its tracks"]
    fn live_playlist() -> anyhow::Result<()> {
        let tmp = tempfile::tempdir()?;
        let ctx = egui::Context::default();
        let mut app = App::new(
            tmp.path().join("library.json"),
            Library::default(),
            &ctx,
            true,
        );
        let link = parse(&std::env::var("YTMR_PLAYLIST_URL")?)
            .filter(|l| l.list.is_some())
            .ok_or_else(|| anyhow::anyhow!("Playlist inválida"))?;
        let source = engine::inspect(&link.url, true, &Stop::default())?;
        let entries = source["entries"]
            .as_array()
            .ok_or_else(|| anyhow::anyhow!("Sem faixas"))?
            .len();
        app.dialog = Some(Dialog::Inspect("live".into(), Stop::default()));
        app.tx
            .send(Event::Inspected("live".into(), link, Ok(source)))
            .unwrap();
        app.receive(&ctx);
        let Some(Dialog::Tracks(_, _, tracks, unavailable)) = app.dialog else {
            anyhow::bail!("{}", app.notice)
        };
        println!("Disponíveis {} • omitidas {unavailable}", tracks.len());
        assert_eq!(tracks.len() + unavailable, entries.min(100));
        assert!(app.db.jobs.is_empty());
        Ok(())
    }
    #[test]
    fn playlist_omits_unavailable_and_preserves_track_numbers() {
        let tmp = tempfile::tempdir().unwrap();
        let ctx = egui::Context::default();
        let mut app = App::new(
            tmp.path().join("library.json"),
            Library::default(),
            &ctx,
            true,
        );
        let link = parse("https://youtu.be/abcdefghijk?list=RDabcdefghijk").unwrap();
        let entries = json!({"title":"Teste","entries":[
            {"id":"abcdefghijk","title":"Primeira"},
            {"id":"abcdefghij1","title":"[Deleted video]"},
            {"id":"abcdefghij2","availability":"private"},
            null,
            {"id":"abcdefghij3","title":"Última"}
        ]});
        app.dialog = Some(Dialog::Inspect("atual".into(), Stop::default()));
        app.tx
            .send(Event::Inspected(
                "anterior".into(),
                link.clone(),
                Err("Cancelada".into()),
            ))
            .unwrap();
        app.tx
            .send(Event::Inspected("atual".into(), link, Ok(entries)))
            .unwrap();
        app.receive(&ctx);
        let Some(Dialog::Tracks(_, title, tracks, unavailable)) = app.dialog else {
            panic!("Sem seleção")
        };
        assert_eq!(title, "Teste");
        assert_eq!(unavailable, 3);
        assert_eq!(
            tracks
                .iter()
                .filter(|t| t.3)
                .map(|t| t.0)
                .collect::<Vec<_>>(),
            vec![1, 5]
        );
        assert!(app.db.jobs.is_empty());
    }
    #[test]
    fn read_only_legacy() {
        let Some(file) = std::env::var_os("YTMR_LEGACY_FIXTURE") else {
            return;
        };
        let tmp = tempfile::tempdir().unwrap();
        let path = tmp.path().join("library.json");
        std::fs::copy(file, &path).unwrap();
        let db = Library::load(&path).unwrap();
        db.save(&path).unwrap();
        let after = Library::load(&path).unwrap();
        assert_eq!(db.media, after.media);
        assert_eq!(json!(db.settings), json!(after.settings));
        assert_eq!(db.jobs.len(), after.jobs.len());
    }
}
