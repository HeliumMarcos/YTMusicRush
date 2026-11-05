namespace YTMusicRush.Core;

public sealed partial class DownloadQueue
{
    private readonly TimeProvider _clock;
    private readonly List<LibraryMedia> _media;
    public IReadOnlyList<LibraryMedia> MediaSnapshot { get { lock (_gate) return _media.ToList(); } }
    public async Task<MediaSelection> InspectAsync(YouTubeLink link, bool playlist, CancellationToken token = default)
    {
        lock (_gate) { if (_closed || _maintenance) throw new InvalidOperationException("Aguarde a manutenção terminar antes de analisar o link."); if (_readingPlaylist) throw new InvalidOperationException("Aguarde a análise atual terminar."); _readingPlaylist = true; }
        Notify();
        try { using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, _shutdown.Token); return await new MediaCatalog(_tools, _runner).InspectAsync(link, playlist, linked.Token).ConfigureAwait(false); }
        finally { lock (_gate) _readingPlaylist = false; Notify(); }
    }
    public async Task<EnqueueResult> EnqueueDetailedAsync(string input, bool entirePlaylist = false, CancellationToken token = default)
    {
        var parsed = YouTubeLink.Parse(input) ?? throw new ArgumentException("Link não reconhecido. Cole um link do YouTube.");
        var settings = Settings;
        if (entirePlaylist)
        {
            if (!parsed.IsPlaylist) throw new ArgumentException("Este link não contém uma playlist.");
            var selection = await InspectAsync(parsed, true, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            return EnqueueEntries(selection.Entries.Take(100), settings, selection.PlaylistId, selection.Title);
        }
        token.ThrowIfCancellationRequested();
        return EnqueueEntries([new(parsed.VideoUrl ?? throw new ArgumentException("Escolha as faixas da playlist para continuar."), "Encontrando sua música…")], settings);
    }
    public EnqueueResult EnqueueEntries(IEnumerable<MediaEntry> entries, AppSettings? preferences = null, string? playlistId = null, string? playlistTitle = null)
    {
        var added = 0; var duplicates = 0; var full = 0; var inLibrary = 0; var unavailable = 0; var invalid = 0;
        var settings = (preferences ?? Settings).Copy(); settings.Normalize(); var day = _clock.GetLocalNow();
        var destination = DownloadOrganization.Destination(settings.Destination, day, playlistId, playlistTitle);
        lock (_gate)
        {
            if (_closed) throw new InvalidOperationException("O aplicativo está sendo fechado.");
            if (_maintenance) throw new InvalidOperationException("Aguarde a atualização das ferramentas terminar.");
            var active = _jobs.Where(j => j.IsActive).Select(DownloadKey.For).ToHashSet(); var pendingCount = _jobs.Count(j => j.IsActive);
            foreach (var entry in entries)
            {
                if (!entry.Available) { unavailable++; continue; }
                var url = YouTubeLink.Parse(entry.Url)?.VideoUrl;
                if (url is null) { invalid++; continue; }
                var key = DownloadKey.For(url, settings.Destination, playlistId, settings.BestQuality, settings.Quality, settings.AudioFormat);
                if (active.Contains(key)) { duplicates++; continue; }
                if (_media.Any(m => m.Matches(url, settings, playlistId))) { inLibrary++; continue; }
                if (pendingCount >= 100) { full++; continue; }
                active.Add(key); pendingCount++;
                _jobs.Add(new() { Url = url, Title = entry.Title, Channel = entry.Channel, Thumbnail = entry.Thumbnail, Duration = entry.Duration, AudioFormat = settings.AudioFormat, EmbedCover = settings.EmbedCover, NumberTracks = settings.NumberTracks, NamingPattern = settings.NamingPattern, TrackNumber = playlistId is null ? 0 : entry.Index, Quality = settings.Quality, BestQuality = settings.BestQuality, RootDestination = settings.Destination, Destination = destination, PlaylistId = playlistId, PlaylistTitle = playlistTitle, OutputVersion = 2, CreatedAt = day.ToUnixTimeMilliseconds(), Status = JobStatus.Queued }); added++;
            }
        }
        Notify(); Pump(); return new(added, duplicates, full, inLibrary, unavailable, invalid);
    }
    private void RememberMedia(DownloadJob job)
    {
        lock (_gate) if (LibraryMedia.FromJob(job) is { } media) { _media.RemoveAll(m => string.Equals(m.FilePath, media.FilePath, StringComparison.OrdinalIgnoreCase)); _media.Add(media); }
    }
}
