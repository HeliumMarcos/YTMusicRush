using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace YTMusicRush.Core;

public static class ProductVersion { public static string Current => typeof(ProductVersion).Assembly.GetName().Version!.ToString(3); }
public sealed record ReleaseFile(string Version, string Name, Uri AssetUrl, string Sha256, long Size);

// Redirects are handled explicitly: credentials are sent only to api.github.com.
public sealed class ReleaseTransport(HttpClient client, Func<CancellationToken, Task<string?>>? rateLimitCredential = null)
{
    public static HttpClient CreateClient() => new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromMinutes(15) };
    private static bool Allowed(Uri url) => url.Scheme == "https" && url.IsDefaultPort && string.IsNullOrEmpty(url.UserInfo) && url.Host is "api.github.com" or "release-assets.githubusercontent.com" or "objects.githubusercontent.com" or "github.com";
    private async Task<HttpResponseMessage> OpenAsync(Uri initial, bool json, CancellationToken token)
    {
        var url = initial;
        string? access = null;
        for (var hop = 0; hop < 5; hop++)
        {
            if (!Allowed(url)) throw new IOException("Origem de atualização não reconhecida.");
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.UserAgent.ParseAdd("YTMusicRush/" + ProductVersion.Current);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(json ? "application/vnd.github+json" : "application/octet-stream"));
            if (json && url == initial && url.Host == "api.github.com" && access is not null) request.Headers.Authorization = new("Bearer", access);
            var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
            var rateLimited = response.StatusCode == HttpStatusCode.TooManyRequests || response.StatusCode == HttpStatusCode.Forbidden &&
                (response.Headers.Contains("Retry-After") || response.Headers.TryGetValues("X-RateLimit-Remaining", out var remaining) && remaining.Contains("0"));
            if (rateLimited)
            {
                response.Dispose();
                if (json && url == initial && url.Host == "api.github.com" && access is null && rateLimitCredential is not null &&
                    await rateLimitCredential(token) is { Length: > 0 } fallback)
                {
                    access = fallback;
                    continue;
                }
                throw new UnauthorizedAccessException("O GitHub atingiu o limite de consultas. Aguarde e tente novamente.");
            }
            if (response.StatusCode is HttpStatusCode.Moved or HttpStatusCode.Redirect or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect or HttpStatusCode.SeeOther)
            { var location = response.Headers.Location; response.Dispose(); url = location is null ? throw new IOException("Redirecionamento sem destino.") : new Uri(url, location); continue; }
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound) { response.Dispose(); throw new UnauthorizedAccessException("O GitHub recusou o acesso ou a release não está disponível. Confira a página de releases e tente novamente."); }
            try { response.EnsureSuccessStatusCode(); if (!Allowed(response.RequestMessage?.RequestUri ?? url)) throw new IOException("Origem de atualização não reconhecida."); return response; } catch { response.Dispose(); throw; }
        }
        throw new IOException("Redirecionamentos demais na atualização.");
    }
    public async Task<byte[]> ReadAsync(Uri url, bool json, long limit, CancellationToken token)
    {
        using var response = await OpenAsync(url, json, token); if (response.Content.Headers.ContentLength > limit) throw new IOException("Resposta de atualização grande demais.");
        using var output = new MemoryStream(); await using var stream = await response.Content.ReadAsStreamAsync(token); var buffer = new byte[81920]; int read;
        while ((read = await stream.ReadAsync(buffer, token)) > 0) { if (output.Length + read > limit) throw new IOException("Resposta de atualização grande demais."); await output.WriteAsync(buffer.AsMemory(0, read), token); } return output.ToArray();
    }
    public async Task DownloadAsync(ReleaseFile file, string destination, IProgress<double>? progress, CancellationToken token)
    {
        if (file.Size is <= 0 or > 800_000_000 || !Regex.IsMatch(file.Sha256, "^[a-fA-F0-9]{64}$")) throw new IOException("Tamanho ou hash da atualização inválido.");
        var partial = destination + ".partial"; Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        try
        {
            using var response = await OpenAsync(file.AssetUrl, false, token);
            if (response.Content.Headers.ContentLength is { } length && length != file.Size) throw new IOException("Tamanho anunciado divergente.");
            await using var source = await response.Content.ReadAsStreamAsync(token);
            await using (var output = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
            { using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var buffer = new byte[81920]; long size = 0; int read;
                while ((read = await source.ReadAsync(buffer, token)) > 0) { size += read; if (size > file.Size) throw new IOException("Arquivo maior que o esperado."); await output.WriteAsync(buffer.AsMemory(0, read), token); hash.AppendData(buffer, 0, read); progress?.Report(size * 100d / file.Size); }
                if (size != file.Size || !Convert.ToHexString(hash.GetHashAndReset()).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("Arquivo incompleto ou SHA-256 divergente. A atualização não foi instalada.");
            }
            token.ThrowIfCancellationRequested(); File.Move(partial, destination, true);
        }
        finally { if (File.Exists(partial)) File.Delete(partial); }
    }
    public static ReleaseFile Asset(JsonElement root, string repository, string version, string name, bool publicDownload = false)
    {
        var asset = root.GetProperty("assets").EnumerateArray().Single(a => a.GetProperty("name").GetString() == name);
        var id = asset.GetProperty("id").GetInt64(); var api = new Uri($"https://api.github.com/repos/{repository}/releases/assets/{id}");
        var download = new Uri($"https://github.com/{repository}/releases/download/{root.GetProperty("tag_name").GetString()}/{name}");
        if (id <= 0 || asset.GetProperty("url").GetString() != api.AbsoluteUri || asset.GetProperty("browser_download_url").GetString() != download.AbsoluteUri) throw new IOException("O arquivo não pertence à release esperada.");
        var digest = asset.GetProperty("digest").GetString() ?? "";
        if (!Regex.IsMatch(digest, "^sha256:[a-fA-F0-9]{64}$")) throw new IOException("A release não publicou um SHA-256 reconhecido.");
        return new(version, name, publicDownload ? download : api, digest[7..].ToLowerInvariant(), asset.GetProperty("size").GetInt64());
    }
}

public sealed class AppReleaseUpdater(ReleaseTransport transport)
{
    public const string Repository = "HeliumMarcos/YTMusicRush";
    public static FileStream OpenVerifiedInstaller(string path, ReleaseFile release)
    {
        var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        try { if (file.Length != release.Size || file.ReadByte() != 'M' || file.ReadByte() != 'Z') throw new IOException("Instalador inválido."); file.Position = 0; if (!Convert.ToHexString(SHA256.HashData(file)).Equals(release.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("O instalador foi alterado após o download."); file.Position = 0; return file; }
        catch { file.Dispose(); throw; }
    }
    public async Task<ReleaseFile> CheckAsync(CancellationToken token = default)
    {
        using var json = JsonDocument.Parse(await transport.ReadAsync(new($"https://api.github.com/repos/{Repository}/releases/latest"), true, 4_000_000, token)); var root = json.RootElement;
        var tag = root.GetProperty("tag_name").GetString() ?? "";
        if (!Regex.IsMatch(tag, "^v[0-9]+\\.[0-9]+\\.[0-9]+$") || root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean()) throw new IOException("Release estável não reconhecida.");
        var version = tag[1..]; var name = $"YTMusicRush-{version}-win-x64-Setup.exe"; var file = ReleaseTransport.Asset(root, Repository, version, name, publicDownload: true);
        var sumsFile = ReleaseTransport.Asset(root, Repository, version, "SHA256SUMS.txt", publicDownload: true);
        var sums = await transport.ReadAsync(sumsFile.AssetUrl, false, 1_000_000, token);
        if (sums.Length != sumsFile.Size || !Convert.ToHexString(SHA256.HashData(sums)).Equals(sumsFile.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("Checksum da release divergente.");
        var expected = Regex.Match(Encoding.UTF8.GetString(sums), @"(?m)^([a-fA-F0-9]{64})\s+\*?" + Regex.Escape(name) + @"\r?$");
        if (!expected.Success || !expected.Groups[1].Value.Equals(file.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("Hashes da release não correspondem.");
        return file;
    }
    public Task DownloadAsync(ReleaseFile release, string destination, IProgress<double>? progress, CancellationToken token = default)
    {
        if (!Regex.IsMatch(release.Version, "^[0-9]+\\.[0-9]+\\.[0-9]+$") || release.Name != $"YTMusicRush-{release.Version}-win-x64-Setup.exe" ||
            release.AssetUrl.OriginalString != $"https://github.com/{Repository}/releases/download/v{release.Version}/{release.Name}") throw new IOException("Pacote do aplicativo não reconhecido.");
        return transport.DownloadAsync(release, destination, progress, token);
    }
}
