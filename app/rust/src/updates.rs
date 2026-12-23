use crate::engine::{run, tools};
use anyhow::{Context, Result, ensure};
use serde_json::Value;
use sha2::{Digest, Sha256};
use std::{
    fs,
    io::{Read, Write},
    path::{Path, PathBuf},
    time::Duration,
};
use ytmusicrush::VERSION;
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Kind {
    App,
    Engine,
    Media,
}
use Kind::*;
impl Kind {
    fn repo(self) -> &'static str {
        match self {
            App => "HeliumMarcos/YTMusicRush",
            Engine => "yt-dlp/yt-dlp",
            Media => "GyanD/codexffmpeg",
        }
    }
    fn files(self) -> &'static [&'static str] {
        match self {
            App => &[],
            Engine => &["yt-dlp.exe"],
            Media => &["ffmpeg.exe", "ffprobe.exe"],
        }
    }
    fn backup(self) -> PathBuf {
        tools().join(format!("{self:?}-rollback"))
    }
}

#[cfg(test)]
#[test]
#[ignore = "queries public GitHub releases and local tool versions without installing"]
fn public_updates() -> Result<()> {
    for kind in [App, Engine, Media] {
        let repo = kind.repo();
        let local = if kind == App {
            VERSION.to_owned()
        } else {
            installed(kind.files()[0])?
        };
        let available = check(kind, None)?.map(|r| r.version);
        println!("{repo} • {local} • atualização disponível {available:?}");
    }
    Ok(())
}
#[derive(Clone)]
pub struct Release {
    pub kind: Kind,
    pub version: String,
    url: String,
    hash: String,
    size: u64,
}
fn get(url: &str, auth: Option<(&Path, bool)>) -> Result<ureq::Response> {
    let mut next = url.to_owned();
    let agent = ureq::AgentBuilder::new()
        .redirects(0)
        .timeout(Duration::from_secs(300))
        .timeout_connect(Duration::from_secs(12))
        .build();
    for _ in 0..6 {
        let u = url::Url::parse(&next)?;
        ensure!(
            u.scheme() == "https"
                && u.port().is_none()
                && matches!(
                    u.host_str(),
                    Some(
                        "github.com"
                            | "api.github.com"
                            | "release-assets.githubusercontent.com"
                            | "objects.githubusercontent.com"
                    )
                ),
            "Origem inválida"
        );
        let request = agent.get(&next).set("User-Agent", "YTMusicRush");
        let r = match request.clone().call() {
            Err(ureq::Error::Status(code, response))
                if (code == 429
                    || (code == 403 && response.header("X-RateLimit-Remaining") == Some("0")))
                    && next == url
                    && u.host_str() == Some("api.github.com")
                    && auth.is_some() =>
            {
                let (path, cli) = auth.unwrap();
                let token = crate::credentials::load(path, cli)?;
                request
                    .set("Authorization", &format!("Bearer {token}"))
                    .call()
                    .map_err(|_| {
                        anyhow::anyhow!(
                            "Não foi possível consultar o GitHub com a credencial local."
                        )
                    })?
            }
            other => other?,
        };
        if r.status() == 200 {
            return Ok(r);
        }
        next = r.header("Location").context("Resposta inválida")?.into();
    }
    anyhow::bail!("Redirecionamentos em excesso")
}
fn numeric(s: &str) -> Result<Vec<u32>> {
    let v = s
        .split('.')
        .map(str::parse)
        .collect::<std::result::Result<Vec<u32>, _>>()?;
    ensure!((2..=3).contains(&v.len()), "Versão inválida");
    Ok(v)
}
pub fn installed(name: &str) -> Result<String> {
    let mut line = String::new();
    run(
        &tools().join(name),
        &[if name.starts_with("ff") {
            "-version"
        } else {
            "--version"
        }
        .into()],
        &Default::default(),
        15,
        |s| {
            if line.is_empty() {
                line = s
            }
        },
    )?;
    Ok(line
        .split_whitespace()
        .nth(if name.starts_with("ff") { 2 } else { 0 })
        .context("Sem versão")?
        .split('-')
        .next()
        .unwrap()
        .to_owned())
}
pub fn check(kind: Kind, auth: Option<(&Path, bool)>) -> Result<Option<Release>> {
    let repo = kind.repo();
    let v: Value = serde_json::from_reader(
        get(
            &format!("https://api.github.com/repos/{repo}/releases/latest"),
            auth,
        )?
        .into_reader()
        .take(4_000_000),
    )?;
    ensure!(
        v["draft"] == false && v["prerelease"] == false,
        "Versão experimental"
    );
    let tag = v["tag_name"].as_str().context("Tag ausente")?;
    let version = if kind == App {
        tag.strip_prefix('v').context("Tag inválida")?
    } else {
        tag
    };
    let name = match kind {
        App => format!("YTMusicRush-{version}-win-x64-Setup.exe"),
        Engine => "yt-dlp.exe".into(),
        Media => format!("ffmpeg-{version}-full_build.zip"),
    };
    if kind == App {
        if semver::Version::parse(version)? <= semver::Version::parse(VERSION)? {
            return Ok(None);
        }
    } else if numeric(version)? <= numeric(&installed(kind.files()[0])?)? {
        return Ok(None);
    }
    let asset = v["assets"]
        .as_array()
        .and_then(|a| a.iter().find(|a| a["name"] == name))
        .context("Arquivo não disponível")?;
    let url = format!("https://github.com/{repo}/releases/download/{tag}/{name}");
    let hash = asset["digest"]
        .as_str()
        .and_then(|s| s.strip_prefix("sha256:"))
        .context("Falta SHA-256")?;
    let size = asset["size"].as_u64().unwrap_or_default();
    ensure!(
        asset["browser_download_url"] == url
            && hash.len() == 64
            && hash.bytes().all(|b| b.is_ascii_hexdigit())
            && (1..=800_000_000).contains(&size),
        "Arquivo inválido"
    );
    Ok(Some(Release {
        kind,
        version: version.into(),
        url,
        hash: hash.into(),
        size,
    }))
}
fn hash(path: &Path) -> Result<String> {
    let mut h = Sha256::new();
    std::io::copy(&mut fs::File::open(path)?, &mut h)?;
    Ok(format!("{:x}", h.finalize()))
}
pub fn restore(kind: Kind) -> Result<()> {
    restore_at(kind, &tools())
}
fn restore_at(kind: Kind, root: &Path) -> Result<()> {
    let dir = root.join(format!("{kind:?}-rollback"));
    for name in kind.files() {
        ensure!(
            hash(&dir.join(name))? == fs::read_to_string(dir.join(format!("{name}.sha256")))?,
            "Backup inválido"
        )
    }
    fs::write(dir.join("pending"), "1")?;
    for name in kind.files() {
        let tmp = root.join(format!("{name}.restore"));
        fs::copy(dir.join(name), &tmp)?;
        fs::rename(tmp, root.join(name))?;
    }
    let journal = dir.join("pending");
    if journal.exists() {
        fs::remove_file(journal)?
    }
    Ok(())
}
pub fn recover() -> Result<()> {
    for k in [Engine, Media] {
        if k.backup().join("pending").exists() {
            restore(k)?
        }
    }
    Ok(())
}
pub fn apply(r: &Release) -> Result<String> {
    let kind = r.kind;
    let stage = tempfile::tempdir_in(tools())?;
    let payload = stage.path().join("download");
    {
        let mut f = fs::File::create(&payload)?;
        let n = std::io::copy(
            &mut get(&r.url, None)?.into_reader().take(r.size + 1),
            &mut f,
        )?;
        f.flush()?;
        ensure!(n == r.size, "Arquivo incompleto");
    }
    ensure!(hash(&payload)? == r.hash, "SHA-256 divergente");
    if kind == App {
        let path = tools().join(format!("YTMusicRush-{}-Setup.exe", r.version));
        fs::rename(payload, &path)?;
        std::process::Command::new(path)
            .args(["/S", "/RESTART"])
            .spawn()?;
        return Ok("Instalador iniciado".into());
    }
    if kind == Engine {
        fs::rename(payload, stage.path().join("yt-dlp.exe"))?
    } else {
        let mut archive = zip::ZipArchive::new(fs::File::open(payload)?)?;
        for name in kind.files() {
            let mut entry =
                archive.by_name(&format!("ffmpeg-{}-full_build/bin/{name}", r.version))?;
            ensure!(entry.size() < 500_000_000, "Tamanho inesperado");
            std::io::copy(&mut entry, &mut fs::File::create(stage.path().join(name))?)?;
        }
    }
    let backup = kind.backup();
    fs::create_dir_all(&backup)?;
    for name in kind.files() {
        let mut first = String::new();
        run(
            &stage.path().join(name),
            &[if kind == Engine {
                "--version"
            } else {
                "-version"
            }
            .into()],
            &Default::default(),
            20,
            |s| {
                if first.is_empty() {
                    first = s
                }
            },
        )?;
        ensure!(
            first == r.version
                || first.starts_with(&format!(
                    "{} version {}-",
                    name.trim_end_matches(".exe"),
                    r.version
                )),
            "Versão inesperada"
        );
        fs::copy(tools().join(name), backup.join(name))?;
        fs::write(
            backup.join(format!("{name}.sha256")),
            hash(&backup.join(name))?,
        )?;
    }
    fs::write(backup.join("pending"), "1")?;
    for name in kind.files() {
        if let Err(e) = fs::rename(stage.path().join(name), tools().join(name)) {
            restore(kind)?;
            return Err(e.into());
        }
    }
    fs::remove_file(backup.join("pending"))?;
    Ok(format!("Atualizado para {}", r.version))
}
#[test]
fn interrupted_media_transaction() {
    let root = tempfile::tempdir().unwrap();
    let dir = root.path().join("Media-rollback");
    fs::create_dir(&dir).unwrap();
    for name in Media.files() {
        fs::write(dir.join(name), name).unwrap();
        fs::write(
            dir.join(format!("{name}.sha256")),
            hash(&dir.join(name)).unwrap(),
        )
        .unwrap();
        fs::write(root.path().join(name), "new").unwrap();
    }
    fs::write(dir.join("pending"), "1").unwrap();
    fs::write(dir.join("ffprobe.exe"), "corrupt").unwrap();
    assert!(restore_at(Media, root.path()).is_err());
    assert_eq!(
        fs::read_to_string(root.path().join("ffmpeg.exe")).unwrap(),
        "new"
    );
    fs::write(dir.join("ffprobe.exe"), "ffprobe.exe").unwrap();
    restore_at(Media, root.path()).unwrap();
    assert!(!dir.join("pending").exists());
    for name in Media.files() {
        assert_eq!(fs::read_to_string(root.path().join(name)).unwrap(), *name);
    }
}
