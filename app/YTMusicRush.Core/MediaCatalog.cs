using System.Text.Json;

namespace YTMusicRush.Core;

public sealed record MediaEntry(string Url, string Title, string Channel = "YouTube", double Duration = 0, string? Thumbnail = null, bool Available = true, int Index = 1)
{
    public string Description => $"{Index}. {Title}" + (Available ? "" : " — indisponível");
}
public sealed record MediaSelection(string? PlaylistId, string Title, IReadOnlyList<MediaEntry> Entries, int? Total = null)
{
    public bool IsTruncated => Total > Entries.Count || Entries.Count > 100;
}
public sealed record LinkBatch(IReadOnlyList<MediaEntry> Entries, int Invalid, int Playlists, int Overflow)
{
    public static LinkBatch Parse(string input)
    {
        var entries = new List<MediaEntry>(); var invalid = 0; var playlists = 0; var overflow = 0;
        foreach (var line in input.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parsed = YouTubeLink.Parse(line);
            if (parsed is null) { invalid++; continue; }
            if (parsed.IsPlaylist) { playlists++; continue; }
            if (entries.Count >= 100) { overflow++; continue; }
            entries.Add(new(parsed.VideoUrl!, "Encontrando sua música…"));
        }
        return new(entries, invalid, playlists, overflow);
    }
}

public sealed class MediaCatalog(ToolPaths tools, IProcessRunner? processRunner = null)
{
    private readonly IProcessRunner _runner = processRunner ?? new ProcessRunner();
    public async Task<MediaSelection> InspectAsync(YouTubeLink link, bool playlist, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token); timeout.CancelAfter(TimeSpan.FromSeconds(60));
        List<string> args = ["--ignore-config", "--no-plugin-dirs", "--dump-single-json", "--skip-download", "--socket-timeout", "15", "--no-warnings", "--js-runtimes", $"node:{tools.Runtime}"];
        if (playlist) args.AddRange(["--yes-playlist", "--flat-playlist", "--ignore-errors", "--playlist-items", "1:101"]);
        else args.AddRange(["--no-playlist", "--format", "bestaudio/best"]);
        args.Add("--"); args.Add(playlist ? link.Url : link.VideoUrl ?? throw new ArgumentException("Este link é uma playlist. Escolha as faixas para continuar."));
        ProcessResult result;
        try { result = await _runner.RunAsync(tools.Downloader, args, null, timeout.Token).ConfigureAwait(false); }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { throw new IOException("A análise demorou demais. Confira a conexão e tente novamente."); }
        token.ThrowIfCancellationRequested();
        if (result.ExitCode != 0) throw new IOException(DownloadErrors.Friendly(result.Error));
        using var doc = JsonDocument.Parse(result.Output); var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object) throw new IOException("Não foi possível identificar o link. Tente novamente.");
        static MediaEntry Parse(JsonElement entry, int index)
        {
            if (entry.ValueKind != JsonValueKind.Object) return new("", "Vídeo indisponível", Available: false, Index: index);
            var url = YouTubeLink.Parse($"https://www.youtube.com/watch?v={DownloadQueue.Text(entry, "id")}")?.VideoUrl;
            var title = DownloadQueue.Text(entry, "title") ?? "Música do YouTube";
            var availability = DownloadQueue.Text(entry, "availability");
            var available = url is not null && availability is not ("private" or "premium_only" or "subscriber_only" or "needs_auth") && title is not ("[Private video]" or "[Deleted video]");
            var thumbnail = DownloadQueue.Text(entry, "thumbnail");
            if (thumbnail is null && entry.TryGetProperty("thumbnails", out var images) && images.ValueKind == JsonValueKind.Array) thumbnail = images.EnumerateArray().Select(i => DownloadQueue.Text(i, "url")).LastOrDefault();
            if (!Uri.TryCreate(thumbnail, UriKind.Absolute, out var image) || image.Scheme != "https" || image.Host is not ("i.ytimg.com" or "img.youtube.com")) thumbnail = null;
            return new(url ?? "", title, DownloadQueue.Text(entry, "channel") ?? DownloadQueue.Text(entry, "uploader") ?? "YouTube", DownloadQueue.Number(entry, "duration"), thumbnail, available, index);
        }
        if (!playlist) return new(null, DownloadQueue.Text(root, "title") ?? "Prévia", [Parse(root, 1)]);
        if (!root.TryGetProperty("entries", out var values) || values.ValueKind != JsonValueKind.Array) throw new IOException("A playlist está vazia ou não está disponível.");
        var entries = values.EnumerateArray().Take(101).Select((item, i) => Parse(item, i + 1)).ToList();
        var total = DownloadQueue.Number(root, "playlist_count"); if (total <= 0) total = DownloadQueue.Number(root, "n_entries");
        return new(link.PlaylistId, DownloadQueue.Text(root, "title") ?? "Playlist", entries, total > 0 ? (int)Math.Min(total, int.MaxValue) : null);
    }
}
