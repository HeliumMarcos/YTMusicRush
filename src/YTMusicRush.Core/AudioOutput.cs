using System.Text.Json;

namespace YTMusicRush.Core;

public static class AudioOutput
{
    public static string NormalizeFormat(string? format) => format is "m4a" or "opus" ? format : "mp3";
    public static string NormalizeNaming(string? naming) => naming is "artist-title" or "track-title" ? naming : "title";
    public static string Label(string format) => NormalizeFormat(format) switch { "m4a" => "M4A · original AAC", "opus" => "Opus · original", _ => "MP3" };
    public static string SourceSelector(string format) => NormalizeFormat(format) switch { "m4a" => "bestaudio[ext=m4a][acodec^=mp4a]/bestaudio[ext=m4a][acodec=aac]", "opus" => "bestaudio[acodec=opus]", _ => "bestaudio/best" };
    public static string FileTemplate(DownloadJob job)
    {
        if (job.OutputVersion < 2) return job.BestQuality ? "%(title).160B [%(id)s] [VBR].%(ext)s" : job.OutputVersion > 0 ? $"%(title).160B [%(id)s] [{job.Quality}k].%(ext)s" : "%(title).160B [%(id)s].%(ext)s";
        var title = NormalizeNaming(job.NamingPattern) switch { "artist-title" => "%(artist,creator,channel,uploader|YouTube).60B - %(track,title).100B", "track-title" when job.TrackNumber > 0 => $"{job.TrackNumber:000} - %(track,title).140B", _ => "%(track,title).140B" };
        var mode = job.AudioFormat == "mp3" ? job.BestQuality ? "VBR" : $"{job.Quality}k" : "original";
        return $"{title} [%(id)s] [{mode}].%(ext)s";
    }
    public static void AddMetadataArguments(List<string> args, DownloadJob job, string temporary)
    {
        args.AddRange(["--embed-metadata", "--parse-metadata", "%(track,title)s:%(meta_title)s", "--parse-metadata", "%(artist,creator,channel,uploader|YouTube)s:%(meta_artist)s"]);
        if (!string.IsNullOrWhiteSpace(job.PlaylistTitle)) args.AddRange(["--parse-metadata", "%(album|__YTMR_ALBUM__)s:%(meta_album)s", "--replace-in-metadata", "meta_album", "^__YTMR_ALBUM__$", job.PlaylistTitle.Replace("\\", "\\\\")]);
        if (job.NumberTracks && job.TrackNumber > 0) args.AddRange(["--parse-metadata", $"{job.TrackNumber}:%(meta_track)s"]);
        if (job.EmbedCover) args.AddRange(["--embed-thumbnail", "--convert-thumbnails", "jpg", "--paths", $"thumbnail:{temporary}"]);
    }
    public static AudioVerification Verify(string json, DownloadJob job)
    {
        using var doc = JsonDocument.Parse(json); var root = doc.RootElement;
        if (!root.TryGetProperty("streams", out var streams) || streams.ValueKind != JsonValueKind.Array) throw new IOException("A verificação não encontrou áudio válido.");
        var expected = job.AudioFormat switch { "m4a" => "aac", "opus" => "opus", _ => "mp3" };
        var audio = streams.EnumerateArray().FirstOrDefault(s => DownloadQueue.Text(s, "codec_name") == expected);
        if (audio.ValueKind == JsonValueKind.Undefined) throw new IOException($"O arquivo gerado não é um {job.AudioFormat.ToUpperInvariant()} válido.");
        var sampleRate = audio.TryGetProperty("sample_rate", out var rate) && double.TryParse(rate.ToString(), System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : 0;
        if (job.OutputVersion >= 2 && job.AudioFormat != "mp3" && job.SourceSampleRate > 0 && sampleRate != job.SourceSampleRate) throw new IOException("A verificação detectou alteração na frequência do áudio original.");
        var tags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        void ReadTags(JsonElement item) { if (item.TryGetProperty("tags", out var t) && t.ValueKind == JsonValueKind.Object) foreach (var p in t.EnumerateObject()) tags[p.Name] = p.Value.ToString(); }
        ReadTags(audio); if (root.TryGetProperty("format", out var format)) ReadTags(format);
        var cover = streams.EnumerateArray().Any(s => s.TryGetProperty("disposition", out var d) && DownloadQueue.Number(d, "attached_pic") == 1) || tags.ContainsKey("METADATA_BLOCK_PICTURE");
        return new(expected, sampleRate, tags.GetValueOrDefault("title"), tags.GetValueOrDefault("artist"), tags.GetValueOrDefault("album"), tags.GetValueOrDefault("track") ?? tags.GetValueOrDefault("TRACKNUMBER"), cover);
    }
}
public sealed record AudioVerification(string Codec, double SampleRate, string? Title, string? Artist, string? Album, string? Track, bool Cover);
