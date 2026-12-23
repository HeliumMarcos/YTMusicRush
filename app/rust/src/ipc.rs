use crate::Event;
use serde_json::{Value, json};
use std::{collections::VecDeque, sync::mpsc::Sender, time::Duration};
use tokio::{
    net::windows::named_pipe::{NamedPipeServer, ServerOptions},
    time::timeout,
};
use windows_sys::Win32::{
    Foundation::*,
    Security::{
        Authorization::ConvertStringSecurityDescriptorToSecurityDescriptorW, SECURITY_ATTRIBUTES,
    },
    System::Threading::CreateMutexW,
};
use ytmusicrush::*;
pub struct Instance(HANDLE);
impl Drop for Instance {
    fn drop(&mut self) {
        unsafe {
            CloseHandle(self.0);
        }
    }
}
pub fn lock() -> anyhow::Result<Option<Instance>> {
    let name: Vec<u16> = "Local\\YTMusicRush.Desktop\0".encode_utf16().collect();
    unsafe {
        let guard = Instance(CreateMutexW(std::ptr::null(), 0, name.as_ptr()));
        if guard.0.is_null() {
            return Err(std::io::Error::last_os_error().into());
        }
        if GetLastError() == ERROR_ALREADY_EXISTS {
            return Ok(None);
        }
        Ok(Some(guard))
    }
}
fn server(name: &str) -> std::io::Result<NamedPipeServer> {
    // Protected DACL: grant access only to the owner of this pipe.
    let acl: Vec<_> = "D:P(A;;GA;;;OW)\0".encode_utf16().collect();
    unsafe {
        let mut desc = std::ptr::null_mut();
        if ConvertStringSecurityDescriptorToSecurityDescriptorW(
            acl.as_ptr(),
            1,
            &mut desc,
            std::ptr::null_mut(),
        ) == 0
        {
            return Err(std::io::Error::last_os_error());
        }
        let mut attrs = SECURITY_ATTRIBUTES {
            nLength: size_of::<SECURITY_ATTRIBUTES>() as u32,
            lpSecurityDescriptor: desc,
            bInheritHandle: 0,
        };
        let result = ServerOptions::new()
            .reject_remote_clients(true)
            .first_pipe_instance(true)
            .create_with_security_attributes_raw(
                name,
                (&mut attrs as *mut SECURITY_ATTRIBUTES).cast(),
            );
        LocalFree(desc);
        result
    }
}
pub fn listen(tx: Sender<Event>, ctx: eframe::egui::Context) {
    std::thread::spawn(move || {
        let rt = tokio::runtime::Builder::new_current_thread()
            .enable_all()
            .build()
            .unwrap();
        rt.block_on(async {
            let mut seen: VecDeque<(Value, Value)> = VecDeque::new();
            loop {
                let Ok(mut stream) = server(&pipe()) else {
                    let _ = tx.send(Event::Notice(
                        "Conector indisponível. Feche outras instâncias.".into(),
                    ));
                    ctx.request_repaint();
                    break;
                };
                if stream.connect().await.is_err() {
                    continue;
                }
                let _ = timeout(Duration::from_secs(20), async {
                    let req = normalize(&read(&mut stream).await?)
                        .ok_or_else(|| anyhow::anyhow!("Pedido inválido"))?;
                    let reply = if let Some((old, v)) = seen
                        .iter()
                        .find(|(k, _)| k["requestId"] == req["requestId"])
                    {
                        if old == &req {
                            v.clone()
                        } else {
                            json!({"ok":false,"message":"Pedido repetido com outro vídeo."})
                        }
                    } else {
                        let (send, recv) = tokio::sync::oneshot::channel();
                        tx.send(Event::Browser(req.clone(), send))
                            .map_err(|_| anyhow::anyhow!("Encerrando"))?;
                        ctx.request_repaint();
                        let v = recv.await?;
                        if v["ok"] == true {
                            seen.push_back((req, v.clone()));
                            if seen.len() > 256 {
                                seen.pop_front();
                            }
                        }
                        v
                    };
                    write(&mut stream, &reply).await
                })
                .await;
            }
        })
    });
}
#[cfg(test)]
mod tests {
    use super::*;
    #[tokio::test]
    async fn private_pipe() {
        let p = format!(r"\\.\pipe\{}", std::process::id());
        let mut s = server(&p).unwrap();
        let mut c = tokio::net::windows::named_pipe::ClientOptions::new()
            .open(&p)
            .unwrap();
        s.connect().await.unwrap();
        let v = json!({"action":"ping"});
        write(&mut c, &v).await.unwrap();
        assert_eq!(read(&mut s).await.unwrap(), v);
    }
}
