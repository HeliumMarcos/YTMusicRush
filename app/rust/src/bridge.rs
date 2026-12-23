use anyhow::{Context, Result};
use serde_json::{Value, json};
use std::{
    io::{Read, Write},
    time::Duration,
};
use tokio::{
    net::windows::named_pipe::ClientOptions,
    time::{Instant, sleep, timeout},
};
use ytmusicrush::*;
async fn dispatch() -> Result<Value> {
    let mut input = std::io::stdin().lock();
    let mut len = [0; 4];
    input.read_exact(&mut len)?;
    let n = u32::from_le_bytes(len);
    anyhow::ensure!((1..=8192).contains(&n), "Tamanho inválido");
    let mut buf = vec![0; n as usize];
    input.read_exact(&mut buf)?;
    let req = normalize(&serde_json::from_slice(&buf)?).context("Pedido inválido")?;
    if req["action"] == "ping" {
        return Ok(
            json!({"ok":true,"message":"YTMusicRush conectado.","version":VERSION,"extensionDirectory":home().join("ChromeExtension")}),
        );
    }
    let start = Instant::now();
    let mut launched = false;
    let mut client = loop {
        match ClientOptions::new().open(pipe()) {
            Ok(c) => break c,
            Err(e) if matches!(e.raw_os_error(), Some(2 | 231)) => {
                if !launched && start.elapsed() > Duration::from_millis(300) {
                    let _child = std::process::Command::new(home().join("YTMusicRush.exe"))
                        .current_dir(home())
                        .stdin(std::process::Stdio::null())
                        .stdout(std::process::Stdio::null())
                        .stderr(std::process::Stdio::null())
                        .spawn()?;
                    launched = true;
                }
                sleep(Duration::from_millis(60)).await;
            }
            Err(e) => return Err(e.into()),
        }
    };
    write(&mut client, &req).await?;
    read(&mut client).await
}
#[tokio::main(flavor = "current_thread")]
async fn main() -> std::process::ExitCode {
    if std::env::args().nth(1).as_deref() != Some(ORIGIN) {
        return std::process::ExitCode::FAILURE;
    }
    let reply=timeout(Duration::from_secs(30),dispatch()).await.ok().and_then(Result::ok).unwrap_or_else(||json!({"ok":false,"message":"Não foi possível confirmar o pedido. Confira a fila do YTMusicRush."}));
    let buf = serde_json::to_vec(&reply).unwrap();
    let mut out = std::io::stdout().lock();
    if out
        .write_all(&(buf.len() as u32).to_le_bytes())
        .and_then(|_| out.write_all(&buf))
        .and_then(|_| out.flush())
        .is_ok()
        && reply["ok"] == true
    {
        std::process::ExitCode::SUCCESS
    } else {
        std::process::ExitCode::FAILURE
    }
}
