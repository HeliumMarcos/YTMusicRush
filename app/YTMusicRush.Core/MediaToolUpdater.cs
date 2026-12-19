using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace YTMusicRush.Core;

public sealed class MediaToolUpdater(ReleaseTransport transport, IProcessRunner? processRunner = null)
{
    private readonly IProcessRunner _runner = processRunner ?? new ProcessRunner();
    private static readonly string[] Names = ["ffmpeg.exe", "ffprobe.exe"];
    private sealed record SavedFile(string Name, bool Existed, string Hash);
    public static bool HasRollback(string directory) => File.Exists(Path.Combine(directory, "media-tools.previous.json"));
    public async Task<ReleaseFile> CheckAsync(CancellationToken token = default)
    {
        using var json = JsonDocument.Parse(await transport.ReadAsync(new("https://api.github.com/repos/GyanD/codexffmpeg/releases/latest"), true, 4_000_000, token)); var root = json.RootElement; var version = root.GetProperty("tag_name").GetString() ?? "";
        if (!Regex.IsMatch(version, "^[0-9]+\\.[0-9]+(?:\\.[0-9]+)?$") || root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean()) throw new IOException("A distribuição estável de FFmpeg não foi reconhecida.");
        return ReleaseTransport.Asset(root, "GyanD/codexffmpeg", version, $"ffmpeg-{version}-full_build.zip");
    }
    public static bool IsNewer(string available, string installed) => Version.TryParse(available, out var a) && (!Version.TryParse(Regex.Match(installed, "^[0-9]+\\.[0-9]+(?:\\.[0-9]+)?").Value, out var b) || a > b);
    private static string FileHash(string file) { using var stream = File.OpenRead(file); return Convert.ToHexString(SHA256.HashData(stream)); }
    private async Task VerifyAsync(string path, string? expected, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token); timeout.CancelAfter(TimeSpan.FromSeconds(15));
        var reply = await _runner.RunAsync(path, ["-version"], null, timeout.Token); var match = Regex.Match(reply.Output, "^(ffmpeg|ffprobe) version ([0-9]+\\.[0-9]+(?:\\.[0-9]+)?)(?:[- \\r\\n]|$)");
        if (reply.ExitCode != 0 || !match.Success || match.Groups[1].Value != Path.GetFileNameWithoutExtension(path) || expected is not null && match.Groups[2].Value != expected) throw new IOException("Um dos executáveis FFmpeg/ffprobe falhou na verificação de versão.");
    }
    private static string BackupDirectory(string directory) => Path.Combine(directory, "media-tools.previous");
    public async Task RecoverAsync(string directory, CancellationToken token = default)
    {
        var journal = Path.Combine(directory, "media-tools.transaction.json"); if (!File.Exists(journal)) return;
        await RestoreAsync(directory, journal, token); File.Delete(journal);
    }
    private static async Task<List<SavedFile>> ReadBackupAsync(string directory, string manifest, CancellationToken token)
    {
        if (new FileInfo(manifest).Length > 4096) throw new IOException("Registro de restauração inválido.");
        List<SavedFile> saved;
        try { saved = JsonSerializer.Deserialize<List<SavedFile>>(await File.ReadAllTextAsync(manifest, token)) ?? throw new IOException("Registro de restauração inválido."); }
        catch (JsonException ex) { throw new IOException("Registro de restauração inválido.", ex); }
        if (saved.Count != 2 || saved.Any(s => s is null) || !Names.All(n => saved.Count(s => s.Name == n) == 1)) throw new IOException("Registro de restauração inválido.");
        foreach (var item in saved) if (item.Existed && (!File.Exists(Path.Combine(BackupDirectory(directory), item.Name)) || FileHash(Path.Combine(BackupDirectory(directory), item.Name)) != item.Hash)) throw new IOException("A cópia anterior de FFmpeg/ffprobe está alterada.");
        return saved;
    }
    private static async Task RestoreAsync(string directory, string manifest, CancellationToken token)
    {
        var saved = await ReadBackupAsync(directory, manifest, token);
        // Validate both backups before replacing either file; keep backups for interrupted recovery.
        foreach (var item in saved) { var target = Path.Combine(directory, item.Name); if (item.Existed) File.Copy(Path.Combine(BackupDirectory(directory), item.Name), target, true); else if (File.Exists(target)) File.Delete(target); }
    }
    public async Task InstallAsync(string directory, ReleaseFile release, IProgress<double>? progress, CancellationToken token = default)
    {
        if (!Path.IsPathFullyQualified(directory) || !Regex.IsMatch(release.Version, "^[0-9]+\\.[0-9]+(?:\\.[0-9]+)?$") || release.Name != $"ffmpeg-{release.Version}-full_build.zip" || release.AssetUrl.Host != "api.github.com" || !Regex.IsMatch(release.AssetUrl.AbsolutePath,"^/repos/GyanD/codexffmpeg/releases/assets/[0-9]+$")) throw new IOException("Pacote de FFmpeg/ffprobe não reconhecido.");
        Directory.CreateDirectory(directory); await RecoverAsync(directory, token);
        var stage = Path.Combine(directory, "media-stage-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(stage); var zipPath = Path.Combine(stage, "tools.zip"); var journal = Path.Combine(directory, "media-tools.transaction.json");
        try
        {
            await transport.DownloadAsync(release, zipPath, progress, token);
            using (var archive = ZipFile.OpenRead(zipPath))
            {
                string? parent = null;
                foreach (var name in Names)
                {
                    var entry = archive.Entries.SingleOrDefault(e => e.FullName.EndsWith("/bin/" + name, StringComparison.Ordinal));
                    if (entry is null || entry.Length is <= 0 or > 400_000_000 || entry.FullName.Contains('\\') || entry.FullName.Split('/').Any(s => s == "..")) throw new IOException("O pacote não contém um par FFmpeg/ffprobe válido.");
                    var folder = entry.FullName[..^name.Length]; if (parent is not null && folder != parent) throw new IOException("Os executáveis não pertencem ao mesmo conjunto."); parent = folder;
                    await using var source = entry.Open(); await using var output = new FileStream(Path.Combine(stage, name), FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true); await source.CopyToAsync(output, token);
                }
            }
            foreach (var name in Names) await VerifyAsync(Path.Combine(stage, name), release.Version, token);
            token.ThrowIfCancellationRequested(); Directory.CreateDirectory(BackupDirectory(directory)); var saved = new List<SavedFile>();
            foreach (var name in Names) { var path = Path.Combine(directory, name); var exists = File.Exists(path); if (exists) File.Copy(path, Path.Combine(BackupDirectory(directory), name), true); saved.Add(new(name, exists, exists ? FileHash(path) : "")); }
            var content = JsonSerializer.Serialize(saved); await File.WriteAllTextAsync(journal + ".tmp", content, token); File.Move(journal + ".tmp", journal, true);
            foreach (var name in Names) File.Move(Path.Combine(stage, name), Path.Combine(directory, name), true);
            foreach (var name in Names) await VerifyAsync(Path.Combine(directory, name), release.Version, token);
            File.WriteAllText(Path.Combine(directory, "media-tools.previous.json"), content); File.Delete(journal);
        }
        catch { if (File.Exists(journal)) await RecoverAsync(directory, CancellationToken.None); throw; }
        finally { if (Directory.Exists(stage)) Directory.Delete(stage, true); }
    }
    public async Task RollbackAsync(string directory, CancellationToken token = default)
    {
        await RecoverAsync(directory, token); var manifest = Path.Combine(directory, "media-tools.previous.json"); if (!File.Exists(manifest)) throw new IOException("Não há um conjunto anterior para restaurar.");
        await ReadBackupAsync(directory, manifest, token);
        foreach (var name in Names) if (File.Exists(Path.Combine(BackupDirectory(directory), name))) await VerifyAsync(Path.Combine(BackupDirectory(directory), name), null, token);
        // The same journal makes a rollback recoverable after power loss.
        File.Copy(manifest, Path.Combine(directory, "media-tools.transaction.json"), true); await RecoverAsync(directory, token); File.Delete(manifest);
    }
}
