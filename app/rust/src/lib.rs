use anyhow::{Result, ensure};
use serde_json::{Value, json};
use sha2::{Digest, Sha256};
use tokio::io::{AsyncReadExt, AsyncWriteExt};
pub const VERSION: &str = env!("CARGO_PKG_VERSION");
pub const ORIGIN: &str = "chrome-extension://fdjdjedbnfebocdbjfkpildhcmcobmjc/";
pub fn home() -> std::path::PathBuf {
    std::env::current_exe()
        .unwrap()
        .parent()
        .unwrap()
        .to_owned()
}
pub fn pipe() -> String {
    let local = dirs::data_local_dir().unwrap();
    format!(
        r"\\.\pipe\YTMusicRush.Browser.{:.20}",
        format!("{:X}", Sha256::digest(local.to_string_lossy().as_bytes()))
    )
}
#[derive(Clone, Debug)]
pub struct Link {
    pub url: String,
    pub video: Option<String>,
    pub list: Option<String>,
}
pub fn parse(input: &str) -> Option<Link> {
    if input.len() > 2048 {
        return None;
    }
    let u = url::Url::parse(input.trim()).ok()?;
    if !matches!(u.scheme(), "https" | "http")
        || u.port().is_some()
        || !u.username().is_empty()
        || u.password().is_some()
    {
        return None;
    }
    let parts: Vec<_> = u.path_segments()?.filter(|s| !s.is_empty()).collect();
    let query = |key: &str| {
        u.query_pairs()
            .find(|(k, _)| k == key)
            .map(|(_, v)| v.into_owned())
    };
    let id = match u.host_str()? {
        "youtu.be" | "www.youtu.be" => parts.first().map(|s| s.to_string()),
        "www.youtube.com" | "youtube.com" | "music.youtube.com" | "m.youtube.com" => {
            match parts.as_slice() {
                ["watch"] => query("v"),
                ["shorts" | "embed" | "live", id, ..] => Some(id.to_string()),
                _ => None,
            }
        }
        _ => return None,
    };
    let valid = |s: &String| {
        s.bytes()
            .all(|b| b.is_ascii_alphanumeric() || b == b'-' || b == b'_')
    };
    let video = id
        .filter(|s| s.len() == 11 && valid(s))
        .map(|id| format!("https://www.youtube.com/watch?v={id}"));
    let list = query("list").filter(|s| (10..=160).contains(&s.len()) && valid(s));
    let url = match (&video, &list) {
        (Some(v), Some(l)) => format!("{v}&list={l}"),
        (Some(v), _) => v.clone(),
        (_, Some(l)) => format!("https://www.youtube.com/playlist?list={l}"),
        _ => return None,
    };
    Some(Link { url, video, list })
}
pub fn normalize(v: &Value) -> Option<Value> {
    let a = v["action"].as_str()?;
    if a == "ping" {
        return Some(json!({"action":"ping"}));
    }
    let id = v["requestId"].as_str()?;
    let id = uuid::Uuid::parse_str(id)
        .ok()
        .filter(|_| id.len() == 36)?
        .to_string();
    match a {
        "show" => Some(json!({"action":a,"requestId":id})),
        "download" => {
            let l = parse(v["url"].as_str()?)?;
            l.video?;
            Some(json!({"action":a,"requestId":id,"url":l.url}))
        }
        _ => None,
    }
}
pub async fn read(r: &mut (impl AsyncReadExt + Unpin)) -> Result<Value> {
    let n = r.read_u32_le().await?;
    ensure!((1..=8192).contains(&n), "Mensagem inválida");
    let mut buf = vec![0; n as usize];
    r.read_exact(&mut buf).await?;
    Ok(serde_json::from_slice(&buf)?)
}
pub async fn write(w: &mut (impl AsyncWriteExt + Unpin), msg: &Value) -> Result<()> {
    let buf = serde_json::to_vec(msg)?;
    ensure!(buf.len() <= 8192, "Resposta grande demais");
    w.write_u32_le(buf.len() as u32).await?;
    w.write_all(&buf).await?;
    w.flush().await?;
    Ok(())
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn links() {
        for url in [
            "https://youtube.com.evil/watch?v=abcdefghijk",
            "https://me@youtube.com/watch?v=abcdefghijk",
            "https://youtu.be:123/abcdefghijk",
            "file:///abc",
            "https://youtu.be/abc",
        ] {
            assert!(parse(url).is_none())
        }
        assert_eq!(
            parse("https://youtu.be/abcdefghijk?list=RDabcdefghijk&start_radio=1")
                .unwrap()
                .url,
            "https://www.youtube.com/watch?v=abcdefghijk&list=RDabcdefghijk"
        );
    }
    #[tokio::test]
    async fn frames() {
        let mut buf = vec![];
        let v = json!({"action":"ping"});
        write(&mut buf, &v).await.unwrap();
        assert_eq!(read(&mut &buf[..]).await.unwrap(), v);
        for mut b in [&[0u8; 4][..], &[255u8; 4], &buf[..5]] {
            assert!(read(&mut b).await.is_err())
        }
    }
    #[test]
    fn ids() {
        assert!(normalize(&json!({"action":"show","requestId":"fake"})).is_none());
    }
}
