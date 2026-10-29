using System.Security.Cryptography;
using System.Text;

namespace YTMusicRush.Core;

internal sealed record DownloadKey(string Url, string Root, string? PlaylistId, int Quality)
{
    public static DownloadKey For(string url, string root, string? playlist, bool best, int quality) => new(YouTubeLink.Parse(url)?.VideoUrl ?? url, Path.IsPathFullyQualified(root) ? Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar).ToUpperInvariant() : root, playlist, best ? 0 : quality);
    public static DownloadKey For(DownloadJob job) => For(job.Url, job.RootDestination ?? job.Destination, job.PlaylistId, job.BestQuality, job.Quality);
}

public static class DownloadOrganization
{
    public static string Destination(string root, DateTimeOffset localDay, string? playlistId = null, string? title = null)
    {
        var day = Path.Combine(Path.GetFullPath(root), localDay.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        if (playlistId is null) return day;
        var suffix = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(playlistId)))[..12].ToLowerInvariant();
        var clean = new string((title ?? "Playlist").Normalize(NormalizationForm.FormC).Select(c => char.IsControl(c) || "<>:\"/\\|?*".Contains(c) ? '_' : c).ToArray()).Trim().TrimEnd('.', ' ');
        if (clean.Length == 0) clean = "Playlist";
        // Do not split surrogate pairs; leave room for the date and yt-dlp's output file name.
        if (clean.Length > 70) clean = clean[..(char.IsHighSurrogate(clean[69]) ? 69 : 70)].TrimEnd('.', ' ');
        return Path.Combine(day, $"{clean} [{suffix}]");
    }
}

public sealed record LibraryMedia(string Url, string Root, string? PlaylistId, bool BestQuality, int Quality, string FilePath)
{
    public static LibraryMedia? FromJob(DownloadJob job) => job.IsCompleted && job.FilePath is { } file && Path.IsPathFullyQualified(file) ? new(YouTubeLink.Parse(job.Url)?.VideoUrl ?? job.Url, job.RootDestination ?? job.Destination, job.PlaylistId, job.BestQuality, job.Quality, file) : null;
    public bool Matches(string url, AppSettings settings, string? playlistId) => Url == url && PlaylistId == playlistId && BestQuality == settings.BestQuality && (BestQuality || Quality == settings.Quality) && string.Equals(Path.GetFullPath(Root).TrimEnd(Path.DirectorySeparatorChar), Path.GetFullPath(settings.Destination).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase) && File.Exists(FilePath);
}

public sealed class DownloadProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "Perfil";
    public string Destination { get; set; } = "";
    public bool BestQuality { get; set; } = true;
    public int Quality { get; set; } = 192;
    public DownloadProfile Copy() => (DownloadProfile)MemberwiseClone();
}
