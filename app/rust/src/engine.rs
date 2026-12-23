use crate::store::{Job, Status::*};
use anyhow::{Context, Result, ensure};
use serde_json::Value;
use std::{
    io::{BufRead, BufReader},
    os::windows::{io::AsRawHandle, process::CommandExt},
    path::{Path, PathBuf},
    process::{Command, Stdio},
    sync::{
        Arc,
        atomic::{AtomicBool, Ordering},
    },
    thread,
    time::{Duration, Instant},
};
use windows_sys::Win32::{
    Foundation::{CloseHandle, HANDLE},
    System::JobObjects::*,
};
use ytmusicrush::parse;
pub type Stop = Arc<AtomicBool>;
#[cfg(not(test))]
pub fn tools() -> PathBuf {
    ytmusicrush::home().join("tools")
}
#[cfg(test)]
pub fn tools() -> PathBuf {
    Path::new(env!("CARGO_MANIFEST_DIR")).join("../../bin")
}
struct Tree(HANDLE);
impl Drop for Tree {
    fn drop(&mut self) {
        unsafe {
            CloseHandle(self.0);
        }
    }
}
impl Tree {
    fn attach(handle: HANDLE) -> Result<Self> {
        // The job owns every subprocess, including FFmpeg. Closing it ends the whole tree.
        unsafe {
            let t = Self(CreateJobObjectW(std::ptr::null(), std::ptr::null()));
            ensure!(!t.0.is_null(), "Falha ao criar grupo de processos");
            let mut info: JOBOBJECT_EXTENDED_LIMIT_INFORMATION = std::mem::zeroed();
            info.BasicLimitInformation.LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE;
            if SetInformationJobObject(
                t.0,
                JobObjectExtendedLimitInformation,
                (&info as *const JOBOBJECT_EXTENDED_LIMIT_INFORMATION).cast(),
                size_of_val(&info) as u32,
            ) == 0
                || AssignProcessToJobObject(t.0, handle) == 0
            {
                return Err(std::io::Error::last_os_error().into());
            }
            Ok(t)
        }
    }
}
pub fn run(
    exe: &Path,
    args: &[String],
    stop: &Stop,
    seconds: u64,
    mut callback: impl FnMut(String) + Send,
) -> Result<()> {
    ensure!(!stop.load(Ordering::Relaxed), "Cancelado");
    let mut child = Command::new(exe)
        .creation_flags(0x08000000)
        .args(args)
        .stdin(Stdio::null())
        .stdout(Stdio::piped())
        .stderr(Stdio::piped())
        .spawn()
        .with_context(|| format!("Não foi possível iniciar {}", exe.display()))?;
    let tree = match Tree::attach(child.as_raw_handle()) {
        Ok(t) => t,
        Err(e) => {
            let _ = child.kill();
            let _ = child.wait();
            return Err(e);
        }
    };
    let out = child.stdout.take().unwrap();
    let err = child.stderr.take().unwrap();
    thread::scope(|s| {
        let stdout = s.spawn(move || {
            for l in BufReader::new(out).split(b'\n').map_while(Result::ok) {
                callback(String::from_utf8_lossy(&l).trim().to_owned())
            }
        });
        let stderr = s.spawn(move || {
            let mut msg = String::new();
            for l in BufReader::new(err).lines().map_while(Result::ok) {
                if !l.is_empty() {
                    msg = l.chars().take(500).collect()
                }
            }
            msg
        });
        let start = Instant::now();
        let status = loop {
            if stop.load(Ordering::Relaxed) || start.elapsed().as_secs() >= seconds {
                drop(tree);
                let _ = child.wait();
                anyhow::bail!("Operação interrompida ou tempo esgotado")
            }
            if let Some(st) = child.try_wait()? {
                break st;
            }
            thread::sleep(Duration::from_millis(80));
        };
        drop(tree);
        stdout.join().unwrap();
        let msg = stderr.join().unwrap();
        if !status.success() {
            anyhow::bail!(
                "{}",
                if msg.contains("confirm your age") || msg.contains("age-restricted") {
                    "O YouTube exige confirmação de idade. Confira o vídeo no navegador."
                } else if msg.contains("Sign in") {
                    "O YouTube exige autenticação. Abra o vídeo no navegador."
                } else if msg.is_empty() {
                    "A ferramenta foi interrompida."
                } else {
                    &msg
                }
            )
        }
        Ok(())
    })
}
fn strings(a: &[&str]) -> Vec<String> {
    a.iter().map(|s| s.to_string()).collect()
}
fn base() -> Vec<String> {
    strings(&[
        "--ignore-config",
        "--no-plugin-dirs",
        "--no-colors",
        "--encoding",
        "utf-8",
        "--socket-timeout",
        "20",
        "--js-runtimes",
        &format!("node:{}", tools().join("node.exe").display()),
    ])
}
pub fn inspect(url: &str, playlist: bool, stop: &Stop) -> Result<Value> {
    let link = parse(url).context("Link inválido")?;
    let mut a = base();
    a.extend(strings(&[
        "--dump-single-json",
        "--skip-download",
        "--flat-playlist",
        "--playlist-end",
        "100",
        if playlist {
            "--yes-playlist"
        } else {
            "--no-playlist"
        },
        "--",
        &link.url,
    ]));
    let mut result = None;
    run(&tools().join("yt-dlp.exe"), &a, stop, 120, |s| {
        if let Ok(v) = serde_json::from_str(&s) {
            result = Some(v)
        }
    })?;
    result.context("Nenhuma faixa disponível")
}
fn args(j: &Job, tmp: &Path) -> Result<Vec<String>> {
    let mut a = base();
    let selector = match j.audio_format.as_str() {
        "m4a" => "bestaudio[ext=m4a][acodec^=mp4a]/bestaudio[ext=m4a][acodec=aac]",
        "opus" => "bestaudio[acodec=opus]",
        "mp3" => "bestaudio/best",
        _ => anyhow::bail!("Formato inválido"),
    };
    let title = match j.naming_pattern.as_str() {
        "artist-title" => {
            "%(artist,creator,channel,uploader|YouTube).60B - %(track,title).100B".into()
        }
        "track-title" if j.track_number > 0 => {
            format!("{:03} - %(track,title).140B", j.track_number)
        }
        _ => "%(track,title).140B".to_owned(),
    };
    let mode = if j.audio_format != "mp3" {
        "original".into()
    } else if j.best_quality {
        "VBR".into()
    } else {
        format!("{}k", j.quality)
    };
    let template = if j.output_version >= 2 {
        format!("{title} [%(id)s] [{mode}].%(ext)s")
    } else if !j.best_quality && j.output_version == 0 {
        "%(title).160B [%(id)s].%(ext)s".into()
    } else {
        format!("%(title).160B [%(id)s] [{mode}].%(ext)s")
    };
    a.extend(strings(&["--no-playlist","--no-simulate","--newline","--progress","--progress-delta","0.3","--retries","3","--continue","--no-overwrites","--windows-filenames","--format",selector,"--extract-audio","--audio-format",&j.audio_format,"--paths",&j.destination.to_string_lossy(),"--paths",&format!("temp:{}",tmp.display()),"--output",&template,"--ffmpeg-location",&tools().to_string_lossy(),"--embed-metadata","--parse-metadata","%(track,title)s:%(meta_title)s","--parse-metadata","%(artist,creator,channel,uploader|YouTube)s:%(meta_artist)s",
 "--print",r#"before_dl:M{"title":%(title)j,"channel":%(channel,uploader|YouTube)j,"thumbnail":%(thumbnail)j,"duration":%(duration|0)j,"sourceCodec":%(acodec)j,"sourceBitrate":%(abr|0)j,"sourceSampleRate":%(asr|0)j}"#,
 "--print","after_move:F%(filepath)j","--progress-template",r#"download:P[%(progress.downloaded_bytes|0)j,%(progress.total_bytes,progress.total_bytes_estimate|0)j,%(progress.speed|0)j,%(progress.eta|0)j]"#,"--progress-template","postprocess:C"]));
    if j.audio_format == "mp3" {
        a.push("--audio-quality".into());
        a.push(if j.best_quality {
            "0".into()
        } else {
            format!("{}K", j.quality)
        })
    }
    if let Some(album) = &j.playlist_title {
        a.extend(strings(&[
            "--parse-metadata",
            "%(album|__YTMR_ALBUM__)s:%(meta_album)s",
            "--replace-in-metadata",
            "meta_album",
            "^__YTMR_ALBUM__$",
            &album.replace('\\', "\\\\"),
        ]))
    }
    if j.number_tracks && j.track_number > 0 {
        a.extend(strings(&[
            "--parse-metadata",
            &format!("{}:%(meta_track)s", j.track_number),
        ]))
    }
    if j.embed_cover {
        a.extend(strings(&[
            "--embed-thumbnail",
            "--convert-thumbnails",
            "jpg",
            "--paths",
            &format!("thumbnail:{}", tmp.display()),
        ]))
    }
    a.push("--".into());
    a.push(
        parse(&j.url)
            .and_then(|l| l.video)
            .context("Link inválido")?,
    );
    Ok(a)
}
pub fn safe(root: &Path, path: &Path) -> bool {
    path.is_absolute()
        && matches!(
            path.extension().and_then(|s| s.to_str()),
            Some("mp3" | "opus" | "m4a")
        )
        && path.is_file()
        && matches!((root.canonicalize(),path.canonicalize()),(Ok(r),Ok(p)) if p.starts_with(&r))
}
pub fn download(j: &mut Job, stop: &Stop, mut report: impl FnMut(&Job) + Send) -> Result<()> {
    let tmp = j.destination.join(".ytmusicrush").join(&j.id);
    std::fs::create_dir_all(&tmp)?;
    let a = args(j, &tmp)?;
    #[cfg(test)]
    let a = if tmp
        .parent()
        .unwrap()
        .parent()
        .unwrap()
        .join("test.json")
        .is_file()
    {
        let mut a = a;
        a.truncate(a.len() - 2);
        a.extend(strings(&[
            "--enable-file-urls",
            "--load-info-json",
            &j.destination.join("test.json").to_string_lossy(),
        ]));
        a
    } else {
        a
    };
    j.file_path = None;
    run(&tools().join("yt-dlp.exe"), &a, stop, 21600, |line| {
        if line == "C" {
            j.status = Converting;
            j.progress = 99.
        } else if let Some(s) = line
            .strip_prefix('M')
            .and_then(|s| serde_json::from_str::<Value>(s).ok())
        {
            for key in [
                "thumbnail",
                "duration",
                "sourceCodec",
                "sourceBitrate",
                "sourceSampleRate",
            ] {
                if s[key].is_number() || matches!(key, "thumbnail" | "sourceCodec") {
                    j.other.insert(key.into(), s[key].clone());
                }
            }
            j.title = s["title"].as_str().unwrap_or("Música").into();
            j.channel = s["channel"].as_str().unwrap_or("YouTube").into();
        } else if let Some(v) = line
            .strip_prefix('P')
            .and_then(|s| serde_json::from_str::<Value>(s).ok())
        {
            let n = |i: usize| v[i].as_f64().unwrap_or_default();
            j.status = Downloading;
            j.progress = if n(1) > 0. {
                (100. * n(0) / n(1)).clamp(0., 99.)
            } else {
                0.
            };
            j.speed = n(2);
            j.eta = n(3);
        } else if let Some(p) = line
            .strip_prefix('F')
            .and_then(|s| serde_json::from_str::<PathBuf>(s).ok())
        {
            j.file_path = Some(p)
        } else {
            return;
        }
        report(j)
    })?;
    j.status = Verifying;
    report(j);
    let p = j.file_path.as_ref().context("Nenhum arquivo gerado")?;
    ensure!(
        safe(&j.destination, p) && p.extension().unwrap() == j.audio_format.as_str(),
        "Saída de áudio inválida"
    );
    let mut buf = String::new();
    run(
        &tools().join("ffprobe.exe"),
        &strings(&[
            "-v",
            "error",
            "-show_streams",
            "-show_format",
            "-of",
            "json",
            &p.to_string_lossy(),
        ]),
        stop,
        30,
        |s| buf.push_str(&s),
    )?;
    let v: Value = serde_json::from_str(&buf)?;
    let codec = if j.audio_format == "m4a" {
        "aac"
    } else {
        &j.audio_format
    };
    let stream = v["streams"]
        .as_array()
        .and_then(|a| a.iter().find(|s| s["codec_name"] == codec))
        .context("Codec incorreto")?;
    let rate = stream["sample_rate"]
        .as_str()
        .unwrap_or("")
        .parse::<f64>()
        .unwrap_or_default();
    if j.audio_format != "mp3"
        && let Some(src) = j.other.get("sourceSampleRate").and_then(Value::as_f64)
    {
        ensure!(src <= 0. || src == rate, "Frequência de áudio alterada")
    }
    j.other.insert(
        "metadataSummary".into(),
        Value::String(format!("{codec} • {rate} Hz")),
    );
    j.status = Completed;
    j.progress = 100.;
    let _ = std::fs::remove_dir(tmp);
    Ok(())
}

#[cfg(test)]
#[test]
#[ignore = "explicit live interruption test with an authorized URL"]
fn live_resume() -> Result<()> {
    let root = tempfile::tempdir()?;
    let settings = crate::store::Settings {
        destination: root.path().into(),
        audio_format: "mp3".into(),
        embed_cover: false,
        ..Default::default()
    };
    let mut job = Job::new(
        &settings,
        std::env::var("YTMR_TEST_URL")?,
        "Teste".into(),
        None,
        None,
        0,
    );
    let tmp = job.destination.join(".ytmusicrush").join(&job.id);
    std::fs::create_dir_all(&tmp)?;
    let mut limited = strings(&["--limit-rate", "48K"]);
    limited.extend(args(&job, &tmp)?);
    let stop = Stop::default();
    let interrupted = run(&tools().join("yt-dlp.exe"), &limited, &stop, 120, |line| {
        if let Some(p) = line
            .strip_prefix('P')
            .and_then(|s| serde_json::from_str::<Value>(s).ok())
            && p[0].as_u64().unwrap_or(0) >= 131072
        {
            stop.store(true, Ordering::Relaxed)
        }
    });
    ensure!(
        stop.load(Ordering::Relaxed) && interrupted.is_err(),
        "Não interrompeu o download"
    );
    let part = tmp
        .read_dir()?
        .flatten()
        .map(|e| e.path())
        .find(|p| p.extension().is_some_and(|x| x == "part"))
        .context("Sem parcial")?;
    let size = part.metadata()?.len();
    ensure!(size > 0, "Parcial vazio");
    println!("Interrompido com {size} bytes");
    let mut first_progress = None;
    download(&mut job, &Stop::default(), |j| {
        if j.status == Downloading && j.progress > 0. {
            first_progress.get_or_insert(j.progress);
        }
    })?;
    println!("Primeiro progresso ao retomar: {first_progress:?}%");
    assert_eq!(job.status, Completed);
    assert!(!part.exists());
    println!(
        "MP3 verificado com {} bytes",
        job.file_path.unwrap().metadata()?.len()
    );
    Ok(())
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::store::{Job, Settings};
    #[test]
    #[ignore = "requires restored Windows tools"]
    fn offline_media() -> Result<()> {
        let root = tempfile::tempdir()?;
        for (format, ext, codec) in [
            ("mp3", "m4a", "aac"),
            ("opus", "webm", "libopus"),
            ("m4a", "m4a", "aac"),
        ] {
            let settings = Settings {
                destination: root.path().into(),
                audio_format: format.into(),
                embed_cover: false,
                ..Default::default()
            };
            let mut j = Job::new(
                &settings,
                "https://youtu.be/12345678901".into(),
                "Teste".into(),
                None,
                None,
                0,
            );
            j.destination = root.path().join(format);
            std::fs::create_dir_all(&j.destination)?;
            let input = j.destination.join(format!("input.{ext}"));
            let stop = Stop::default();
            run(
                &tools().join("ffmpeg.exe"),
                &strings(&[
                    "-f",
                    "lavfi",
                    "-i",
                    "sine=frequency=440:duration=1",
                    "-c:a",
                    codec,
                    &input.to_string_lossy(),
                ]),
                &stop,
                15,
                |_| {},
            )?;
            let url = url::Url::from_file_path(&input).unwrap();
            let data = serde_json::json!({"id":"12345678901","title":"Teste de áudio","channel":"YTMusicRush","webpage_url":j.url,"extractor":"generic","extractor_key":"Generic","formats":[{"format_id":"1","url":url.as_str(),"ext":ext,"acodec":if codec=="aac"{"mp4a.40.2"}else{"opus"},"vcodec":"none"}]});
            std::fs::write(j.destination.join("test.json"), data.to_string())?;
            download(&mut j, &stop, |_| {})?;
            assert_eq!(j.status, Completed);
            assert!(j.file_path.unwrap().is_file());
        }
        Ok(())
    }
}

#[cfg(test)]
#[test]
#[ignore = "explicit live YouTube test with an authorized URL"]
fn live_youtube() -> Result<()> {
    use crate::store::Settings;
    let url = std::env::var("YTMR_TEST_URL")?;
    let link = parse(&url).and_then(|l| l.video).context("URL inválida")?;
    let root = tempfile::tempdir()?;
    for format in ["mp3", "m4a", "opus"] {
        let settings = Settings {
            destination: root.path().into(),
            audio_format: format.into(),
            ..Default::default()
        };
        let mut job = Job::new(&settings, link.clone(), "Teste".into(), None, None, 0);
        let mut last = job.status;
        download(&mut job, &Stop::default(), |j| {
            if j.status != last {
                last = j.status;
                println!("{format} {last:?}");
            }
        })?;
        assert_eq!(job.status, Completed);
        let file = job.file_path.unwrap();
        let bytes = file.metadata()?.len();
        ensure!(bytes > 0, "Áudio vazio");
        println!(
            "{format} {bytes} bytes, {:?}",
            job.other.get("metadataSummary")
        );
    }
    Ok(())
}
