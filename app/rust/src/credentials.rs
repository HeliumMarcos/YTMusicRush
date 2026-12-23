//! Only consulted after the public API reaches its rate limit.
use anyhow::{Context, Result, ensure};
use std::{
    fs,
    os::windows::process::CommandExt,
    path::{Path, PathBuf},
    process::Command,
};
use windows::{
    Win32::{
        Foundation::{HLOCAL, LocalFree},
        Security::Cryptography::*,
    },
    core::w,
};

fn crypt(bytes: &[u8], store: bool) -> Result<Vec<u8>> {
    ensure!(
        !bytes.is_empty() && bytes.len() < 16384,
        "Credencial inválida"
    );
    let input = CRYPT_INTEGER_BLOB {
        cbData: bytes.len() as u32,
        pbData: bytes.as_ptr().cast_mut(),
    };
    let mut out = CRYPT_INTEGER_BLOB::default();
    // DPAPI allocates the result and scopes it to the current Windows user.
    unsafe {
        if store {
            CryptProtectData(
                &input,
                w!("YTMusicRush GitHub"),
                None,
                None,
                None,
                CRYPTPROTECT_UI_FORBIDDEN,
                &mut out,
            )?;
        } else {
            CryptUnprotectData(
                &input,
                None,
                None,
                None,
                None,
                CRYPTPROTECT_UI_FORBIDDEN,
                &mut out,
            )?;
        }
        ensure!(!out.pbData.is_null(), "Credencial ausente");
        let data = std::slice::from_raw_parts_mut(out.pbData, out.cbData as usize);
        let result = data.to_vec();
        for b in data {
            std::ptr::write_volatile(b, 0)
        }
        let _ = LocalFree(HLOCAL(out.pbData.cast()));
        Ok(result)
    }
}
fn validate(value: &str) -> Result<()> {
    ensure!(
        (10..=512).contains(&value.len()) && value.bytes().all(|b| b.is_ascii_graphic()),
        "Token inválido"
    );
    Ok(())
}
pub fn save(path: &Path, token: &str) -> Result<()> {
    let token = token.trim();
    validate(token)?;
    let tmp = path.with_extension("new");
    fs::write(&tmp, crypt(token.as_bytes(), true)?)?;
    fs::rename(tmp, path)?;
    Ok(())
}
pub fn load(path: &Path, cli: bool) -> Result<String> {
    let bytes = if path.try_exists()? {
        crypt(&fs::read(path)?, false)?
    } else {
        ensure!(
            cli,
            "Limite público do GitHub atingido. Tente novamente mais tarde."
        );
        let exe = [
            std::env::var_os("ProgramFiles").map(PathBuf::from),
            dirs::data_local_dir().map(|p| p.join("Programs")),
        ]
        .into_iter()
        .flatten()
        .map(|p| p.join("GitHub CLI/gh.exe"))
        .find(|p| p.is_file())
        .context("GitHub CLI não encontrado")?;
        let result = Command::new(exe)
            .creation_flags(0x08000000)
            .args(["auth", "token", "--hostname", "github.com"])
            .output()?;
        ensure!(
            result.status.success(),
            "Entre no GitHub CLI para usar a sessão local."
        );
        result.stdout
    };
    let token = std::str::from_utf8(&bytes)?.trim();
    validate(token)?;
    Ok(token.to_string())
}
#[test]
fn protected_roundtrip() {
    let dir = tempfile::tempdir().unwrap();
    let f = dir.path().join("github-access.bin");
    assert!(save(&f, "too short").is_err());
    let dummy = "test_credential_123";
    save(&f, dummy).unwrap();
    assert_ne!(fs::read(&f).unwrap(), dummy.as_bytes());
    assert_eq!(load(&f, false).unwrap(), dummy);
}
