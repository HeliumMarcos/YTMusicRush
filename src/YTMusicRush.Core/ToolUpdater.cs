using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace YTMusicRush.Core;

public sealed record EngineRelease(string Version, Uri DownloadUrl, string Sha256, long Size);

// Only stable Windows x64 releases from the official repository are accepted.
public sealed class ToolUpdater(HttpClient client, IProcessRunner? runner = null)
{
    private readonly IProcessRunner _runner = runner ?? new ProcessRunner();
    private const long MaximumBinarySize = 80 * 1024 * 1024;
    public static bool IsNewer(string available, string installed) => Version.TryParse(available, out var latest) && (!Version.TryParse(installed, out var current) || latest > current);
    public static bool HasRollback(string executable) => File.Exists(executable + ".previous") && File.Exists(executable + ".previous.sha256");

    private async Task<byte[]> FetchAsync(Uri url, long limit, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd("YTMusicRush/" + ProductVersion.Current); request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(url.Host == "api.github.com" ? "application/vnd.github+json" : "application/octet-stream"));
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        var final = response.RequestMessage?.RequestUri ?? url;
        if (final.Scheme != "https" || final.Host is not ("api.github.com" or "github.com" or "release-assets.githubusercontent.com" or "objects.githubusercontent.com")) throw new IOException("Origem da atualização não reconhecida.");
        if (response.Content.Headers.ContentLength > limit) throw new IOException("O arquivo da atualização excede o limite esperado.");
        await using var stream = await response.Content.ReadAsStreamAsync(token); using var output = new MemoryStream();
        var buffer = new byte[81920]; int count;
        while ((count = await stream.ReadAsync(buffer, token)) > 0) { if (output.Length + count > limit) throw new IOException("O arquivo da atualização excede o limite esperado."); await output.WriteAsync(buffer.AsMemory(0, count), token); }
        return output.ToArray();
    }
    public async Task<EngineRelease> CheckAsync(CancellationToken token = default)
    {
        using var doc = JsonDocument.Parse(await FetchAsync(new("https://api.github.com/repos/yt-dlp/yt-dlp/releases/latest"), 4 * 1024 * 1024, token));
        var root = doc.RootElement; var version = root.GetProperty("tag_name").GetString() ?? "";
        if (!Regex.IsMatch(version, @"^\d{4}\.\d{2}\.\d{2}$") || root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean()) throw new IOException("A resposta não contém uma versão estável reconhecida.");
        var asset = root.GetProperty("assets").EnumerateArray().Single(a => a.GetProperty("name").GetString() == "yt-dlp.exe");
        var url = new Uri($"https://github.com/yt-dlp/yt-dlp/releases/download/{version}/yt-dlp.exe");
        if (asset.GetProperty("browser_download_url").GetString() != url.AbsoluteUri) throw new IOException("Origem da atualização não reconhecida.");
        var sums = Encoding.UTF8.GetString(await FetchAsync(new($"https://github.com/yt-dlp/yt-dlp/releases/download/{version}/SHA2-256SUMS"), 1024 * 1024, token));
        var match = Regex.Match(sums, @"(?m)^([a-fA-F0-9]{64})\s+\*?yt-dlp\.exe\r?$");
        if (!match.Success) throw new IOException("O SHA-256 oficial do yt-dlp não foi encontrado.");
        var hash = match.Groups[1].Value.ToLowerInvariant();
        if (asset.TryGetProperty("digest", out var digest) && digest.ValueKind == JsonValueKind.String && digest.GetString() != "sha256:" + hash) throw new IOException("Os hashes oficiais da atualização não correspondem.");
        var release = new EngineRelease(version, url, hash, asset.GetProperty("size").GetInt64()); Validate(release); return release;
    }
    private static void Validate(EngineRelease release)
    {
        if (!Regex.IsMatch(release.Version, @"^\d{4}\.\d{2}\.\d{2}$") || release.DownloadUrl.AbsoluteUri != $"https://github.com/yt-dlp/yt-dlp/releases/download/{release.Version}/yt-dlp.exe" || !Regex.IsMatch(release.Sha256, @"\A[a-fA-F0-9]{64}\z") || release.Size is <= 0 or > MaximumBinarySize) throw new IOException("A atualização não corresponde ao executável oficial esperado.");
    }
    private async Task<string> VerifyAsync(string path, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token); timeout.CancelAfter(TimeSpan.FromSeconds(15));
        var result = await _runner.RunAsync(path, ["--ignore-config", "--no-plugin-dirs", "--version"], null, timeout.Token);
        var version = result.Output.Trim();
        if (result.ExitCode != 0 || !Regex.IsMatch(version, @"^\d{4}\.\d{2}\.\d{2}$")) throw new IOException("O motor atualizado não passou na verificação de execução.");
        return version;
    }
    public async Task InstallAsync(string executable, EngineRelease release, CancellationToken token = default)
    {
        Validate(release);
        if (!Path.IsPathFullyQualified(executable)) throw new IOException("A pasta local de ferramentas não foi encontrada.");
        var bytes = await FetchAsync(release.DownloadUrl, MaximumBinarySize, token);
        if (bytes.LongLength != release.Size || !Convert.ToHexString(SHA256.HashData(bytes)).Equals(release.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("SHA-256 divergente. O motor atual foi preservado.");
        Directory.CreateDirectory(Path.GetDirectoryName(executable)!);
        var staging = Path.Combine(Path.GetDirectoryName(executable)!, $"yt-dlp-update-{Guid.NewGuid():N}.exe");
        var stagedHash = staging + ".sha256";
        var backup = executable + ".previous"; var hadOriginal = File.Exists(executable); var replaced = false;
        try
        {
            await File.WriteAllBytesAsync(staging, bytes, token);
            if (await VerifyAsync(staging, token) != release.Version) throw new IOException("A versão recebida não corresponde à versão anunciada.");
            token.ThrowIfCancellationRequested();
            if (hadOriginal)
            {
                var originalHash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(executable, token)));
                await File.WriteAllTextAsync(stagedHash, originalHash, token);
                File.Replace(staging, executable, backup, true);
                replaced = true;
                File.Move(stagedHash, backup + ".sha256", true);
            }
            else File.Move(staging, executable);
            replaced = true;
            if (await VerifyAsync(executable, token) != release.Version) throw new IOException("A verificação final do motor falhou.");
        }
        catch
        {
            if (replaced) { if (hadOriginal) File.Move(backup, executable, true); else File.Delete(executable); }
            throw;
        }
        finally { if (File.Exists(staging)) File.Delete(staging); if (File.Exists(stagedHash)) File.Delete(stagedHash); }
    }
    public async Task RollbackAsync(string executable, CancellationToken token = default)
    {
        var backup = executable + ".previous";
        if (!HasRollback(executable)) throw new IOException("Não há uma versão anterior para restaurar.");
        var expected = (await File.ReadAllTextAsync(backup + ".sha256", token)).Trim();
        var actual = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(backup, token)));
        if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase)) throw new IOException("A cópia anterior está alterada. O motor atual foi preservado.");
        await VerifyAsync(backup, token); token.ThrowIfCancellationRequested(); File.Move(backup, executable, true); File.Delete(backup + ".sha256");
    }
}
