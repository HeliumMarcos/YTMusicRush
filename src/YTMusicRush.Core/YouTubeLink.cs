using System.Text.RegularExpressions;

namespace YTMusicRush.Core;

public sealed partial record YouTubeLink(string Url, string? VideoUrl, string? PlaylistId)
{
    public bool IsPlaylist => PlaylistId is not null;
    private static readonly HashSet<string> Hosts = ["youtube.com", "www.youtube.com", "m.youtube.com", "music.youtube.com", "youtu.be", "www.youtu.be"];
    [GeneratedRegex("^[A-Za-z0-9_-]{11}$")] private static partial Regex VideoPattern();
    [GeneratedRegex("^[A-Za-z0-9_-]{10,160}$")] private static partial Regex PlaylistPattern();
    public static YouTubeLink? Parse(string? input)
    {
        if (!Uri.TryCreate(input?.Trim(), UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http") || !uri.IsDefaultPort || !string.IsNullOrEmpty(uri.UserInfo) || !Hosts.Contains(uri.Host.ToLowerInvariant())) return null;
        var query = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var pieces = pair.Split('=', 2);
            if (pieces.Length == 2) query.TryAdd(Uri.UnescapeDataString(pieces[0]), Uri.UnescapeDataString(pieces[1]));
        }
        var parts = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        string? id = uri.Host.EndsWith("youtu.be", StringComparison.OrdinalIgnoreCase) ? parts.FirstOrDefault() : parts.Length > 1 && parts[0] is "shorts" or "live" or "embed" ? parts[1] : uri.AbsolutePath == "/watch" ? query.GetValueOrDefault("v") : null;
        if (id is null || !VideoPattern().IsMatch(id)) id = null;
        var list = query.GetValueOrDefault("list");
        if (list is null || !PlaylistPattern().IsMatch(list)) list = null;
        if (id is null && list is null) return null;
        var video = id is not null ? $"https://www.youtube.com/watch?v={id}" : null;
        // YouTube Mixes need the current video as the seed; a playlist-only URL may be unviewable.
        return new(list is not null ? video is not null ? $"{video}&list={list}" : $"https://www.youtube.com/playlist?list={list}" : video!, video, list);
    }
}
