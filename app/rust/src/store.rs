use anyhow::{Result, ensure};
use serde::{Deserialize, Serialize};
use serde_json::{Value, json};
use sha2::{Digest, Sha256};
use std::{
    collections::{HashMap, HashSet},
    fs,
    io::Write,
    path::{Path, PathBuf},
};
use ytmusicrush::parse;
pub fn id() -> String {
    uuid::Uuid::new_v4().to_string()
}
#[derive(Clone, Serialize, Deserialize)]
#[serde(default, rename_all = "camelCase")]
pub struct Settings {
    pub audio_format: String,
    pub quality: u32,
    pub best_quality: bool,
    pub destination: PathBuf,
    pub naming_pattern: String,
    pub embed_cover: bool,
    pub number_tracks: bool,
    pub max_concurrent_downloads: usize,
    pub theme: String,
    pub history: bool,
    pub auto_paste: bool,
    pub check_app_updates: bool,
    pub notifications: bool,
    pub profiles: Vec<Value>,
    #[serde(flatten)]
    pub extra: HashMap<String, Value>,
}
impl Default for Settings {
    fn default() -> Self {
        Self {
            audio_format: "mp3".into(),
            quality: 192,
            best_quality: true,
            destination: dirs::audio_dir()
                .or_else(dirs::home_dir)
                .unwrap()
                .join("YTMusicRush"),
            naming_pattern: "title".into(),
            embed_cover: true,
            number_tracks: true,
            max_concurrent_downloads: 2,
            theme: "dark".into(),
            history: true,
            auto_paste: true,
            check_app_updates: true,
            notifications: true,
            profiles: vec![],
            extra: HashMap::new(),
        }
    }
}
#[derive(Clone, Copy, Debug, PartialEq, Eq, Serialize, Deserialize, Default)]
#[serde(rename_all = "camelCase")]
pub enum Status {
    #[default]
    #[serde(alias = "Queued")]
    Queued,
    #[serde(alias = "Preparing")]
    Preparing,
    #[serde(alias = "Downloading")]
    Downloading,
    #[serde(alias = "Converting")]
    Converting,
    #[serde(alias = "Verifying")]
    Verifying,
    #[serde(alias = "Paused")]
    Paused,
    #[serde(alias = "Error")]
    Error,
    #[serde(alias = "Completed")]
    Completed,
    #[serde(alias = "Cancelled")]
    Cancelled,
}
use Status::*;
impl Status {
    pub fn rank(self) -> u8 {
        match self {
            Preparing | Downloading | Converting | Verifying => 0,
            Queued => 1,
            Paused => 2,
            Error => 3,
            Cancelled => 4,
            Completed => 5,
        }
    }
    pub fn label(self) -> &'static str {
        match self {
            Preparing => "Preparando",
            Downloading => "Baixando",
            Converting => "Convertendo",
            Verifying => "Verificando",
            Queued => "Na fila",
            Paused => "Pausado",
            Error => "Falha",
            Cancelled => "Cancelado",
            Completed => "Concluído",
        }
    }
}
#[derive(Default, Clone, Serialize, Deserialize)]
#[serde(default, rename_all = "camelCase")]
pub struct Job {
    pub id: String,
    pub url: String,
    pub title: String,
    pub channel: String,
    pub status: Status,
    pub progress: f64,
    pub speed: f64,
    pub eta: f64,
    pub destination: PathBuf,
    pub root_destination: Option<PathBuf>,
    pub file_path: Option<PathBuf>,
    pub error: Option<String>,
    pub audio_format: String,
    pub quality: u32,
    pub best_quality: bool,
    pub embed_cover: bool,
    pub number_tracks: bool,
    pub naming_pattern: String,
    pub playlist_id: Option<String>,
    pub playlist_title: Option<String>,
    pub track_number: usize,
    pub output_version: u32,
    pub created_at: i64,
    #[serde(flatten)]
    pub other: HashMap<String, Value>,
}
impl Job {
    pub fn new(
        s: &Settings,
        url: String,
        title: String,
        list: Option<String>,
        album: Option<String>,
        track: usize,
    ) -> Self {
        let now = chrono::Local::now();
        let mut dest = s.destination.join(now.format("%Y-%m-%d").to_string());
        if let Some(l) = &list {
            let name: String = album
                .as_deref()
                .unwrap_or("Playlist")
                .chars()
                .take(60)
                .map(|c| {
                    if c.is_control() || r#"<>:"/\|?*"#.contains(c) {
                        '_'
                    } else {
                        c
                    }
                })
                .collect();
            dest.push(format!(
                "{} [{:.12}]",
                name.trim().trim_end_matches('.'),
                format!("{:x}", Sha256::digest(l.as_bytes()))
            ))
        }
        Self {
            id: id(),
            url,
            title,
            channel: "YouTube".into(),
            destination: dest,
            root_destination: Some(s.destination.clone()),
            audio_format: s.audio_format.clone(),
            quality: s.quality,
            best_quality: s.best_quality,
            embed_cover: s.embed_cover,
            number_tracks: s.number_tracks,
            naming_pattern: s.naming_pattern.clone(),
            playlist_id: list,
            playlist_title: album,
            track_number: track,
            output_version: 2,
            created_at: now.timestamp_millis(),
            ..Default::default()
        }
    }
    pub fn root(&self) -> &Path {
        self.root_destination
            .as_deref()
            .unwrap_or(&self.destination)
    }
    pub fn remember(&self) -> Value {
        json!({"url":self.url,"root":self.root(),"playlistId":self.playlist_id,"bestQuality":self.best_quality,"quality":self.quality,"filePath":self.file_path,"audioFormat":self.audio_format})
    }
    pub fn matches(&self, m: &Value) -> bool {
        m["url"] == self.url
            && m["playlistId"].as_str() == self.playlist_id.as_deref()
            && m["root"]
                .as_str()
                .is_some_and(|r| r.eq_ignore_ascii_case(&self.root().to_string_lossy()))
            && m["audioFormat"].as_str().unwrap_or("mp3") == self.audio_format
            && (self.audio_format != "mp3"
                || (m["bestQuality"] == self.best_quality
                    && (self.best_quality || m["quality"] == self.quality)))
    }
}
#[derive(Default, Deserialize)]
#[serde(default, rename_all = "camelCase")]
pub struct Library {
    pub settings: Settings,
    pub jobs: Vec<Job>,
    pub media: Vec<Value>,
    version: u32,
    pending_jobs: Vec<Job>,
    history_jobs: Vec<Job>,
    job_order: Vec<String>,
    imported_legacy: bool,
    #[serde(flatten)]
    extra: HashMap<String, Value>,
}
impl Library {
    pub fn load(path: &Path) -> Result<Self> {
        if !path.try_exists()? {
            return Ok(Self::default());
        }
        let raw = fs::read(path)?;
        let mut db: Self =
            serde_json::from_slice(raw.strip_prefix(&[239, 187, 191]).unwrap_or(&raw))?;
        ensure!(db.version <= 3, "Biblioteca de uma versão mais recente");
        db.jobs.append(&mut db.pending_jobs);
        db.jobs.append(&mut db.history_jobs);
        let mut seen = HashSet::new();
        for j in &mut db.jobs {
            ensure!(
                uuid::Uuid::parse_str(&j.id).is_ok()
                    && seen.insert(j.id.clone())
                    && j.destination.is_absolute()
                    && parse(&j.url).and_then(|l| l.video).is_some(),
                "Registro inválido. Biblioteca preservada"
            );
            if j.status.rank() <= 1 {
                j.status = Paused
            }
            j.speed = 0.;
            j.eta = 0.;
            if j.audio_format.is_empty() {
                j.audio_format = "mp3".into()
            }
        }
        let order: HashMap<_, _> = db
            .job_order
            .drain(..)
            .enumerate()
            .map(|(i, k)| (k, i))
            .collect();
        db.jobs
            .sort_by_key(|j| order.get(&j.id).copied().unwrap_or(usize::MAX));
        db.settings.max_concurrent_downloads = db.settings.max_concurrent_downloads.clamp(1, 8);
        let backup = path.with_extension("pre-rust.json");
        if !backup.try_exists()? {
            fs::copy(path, backup)?;
        }
        Ok(db)
    }
    pub fn add(&mut self, j: Job) -> Result<()> {
        ensure!(j.destination.is_absolute(), "Escolha uma pasta válida");
        ensure!(
            self.jobs.iter().filter(|x| x.status.rank() < 4).count() < 100,
            "Fila cheia"
        );
        ensure!(
            !self
                .jobs
                .iter()
                .any(|x| x.status.rank() < 4 && j.matches(&x.remember())),
            "Já está na fila"
        );
        ensure!(
            !self.media.iter().any(|m| j.matches(m)
                && m["filePath"]
                    .as_str()
                    .is_some_and(|p| Path::new(p).is_file())),
            "Já existe na biblioteca"
        );
        self.jobs.push(j);
        Ok(())
    }
    pub fn save(&self, path: &Path) -> Result<()> {
        let pending: Vec<_> = self.jobs.iter().filter(|j| j.status.rank() < 4).collect();
        let mut history: Vec<_> = self
            .jobs
            .iter()
            .rev()
            .filter(|j| j.status.rank() >= 4)
            .take(if self.settings.history { 100 } else { 0 })
            .collect();
        history.reverse();
        let ids: HashSet<_> = pending.iter().chain(&history).map(|j| &j.id).collect();
        let order: Vec<_> = self
            .jobs
            .iter()
            .filter(|j| ids.contains(&j.id))
            .map(|j| &j.id)
            .collect();
        let mut v = json!({"version":3,"settings":self.settings,"pendingJobs":pending,"historyJobs":history,"media":self.media,"jobOrder":order,"importedLegacy":self.imported_legacy});
        v.as_object_mut().unwrap().extend(self.extra.clone());
        let tmp = path.with_extension("rust.tmp");
        let mut f = fs::File::create(&tmp)?;
        serde_json::to_writer(&mut f, &v)?;
        f.flush()?;
        f.sync_all()?;
        drop(f);
        fs::rename(tmp, path)?;
        Ok(())
    }
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn roundtrip() -> Result<()> {
        let p = std::env::temp_dir().join(id());
        fs::create_dir(&p)?;
        let path = p.join("library.json");
        let mut db = Library::default();
        let mut j = Job::new(
            &db.settings,
            "https://youtu.be/abcdefghijk".into(),
            "Teste".into(),
            None,
            None,
            0,
        );
        j.status = Downloading;
        db.add(j.clone())?;
        assert!(db.add(j).is_err());
        db.settings.history = false;
        db.jobs.push(Job {
            id: id(),
            status: Error,
            ..db.jobs[0].clone()
        });
        db.jobs.push(Job {
            id: id(),
            status: Completed,
            ..db.jobs[0].clone()
        });
        db.save(&path)?;
        let recovered = Library::load(&path)?;
        assert_eq!(recovered.jobs.len(), 2);
        assert_eq!(recovered.jobs[0].status, Paused);
        assert_eq!(recovered.jobs[1].status, Error);
        assert_eq!(
            fs::read(&path)?,
            fs::read(path.with_extension("pre-rust.json"))?
        );
        fs::remove_dir_all(p)?;
        Ok(())
    }
}
