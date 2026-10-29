using YTMusicRush.Core;

namespace YTMusicRush.App;

public sealed partial class MainViewModel
{
    public IReadOnlyList<QueueChoice> QuickQualityOptions { get; } = new[] { new QueueChoice("best", "Melhor disponível → MP3"), new("128", "128 kbps"), new("192", "192 kbps"), new("256", "256 kbps"), new("320", "320 kbps") };
    private bool _refreshingQuick;
    public QueueChoice QuickQuality { get => QuickQualityOptions.First(q => q.Key == (Settings.BestQuality ? "best" : Settings.Quality.ToString())); set { if (!_refreshingQuick && value is not null && value != QuickQuality) Run(() => ChangeQuickPreferencesAsync(s => { s.BestQuality = value.Key == "best"; if (!s.BestQuality) s.Quality = int.Parse(value.Key); })); } }
    public IReadOnlyList<DownloadProfile> QuickProfiles => Settings.Profiles;
    private DownloadProfile? _quickProfile;
    public DownloadProfile? QuickProfile { get => _quickProfile; set { if (_refreshingQuick || !Set(ref _quickProfile, value)) return; DeleteProfileCommand.Refresh(); if (value is not null) Run(() => ChangeQuickPreferencesAsync(s => { s.AudioFormat = value.AudioFormat; s.EmbedCover = value.EmbedCover; s.NumberTracks = value.NumberTracks; s.NamingPattern = value.NamingPattern; s.Destination = value.Destination; s.BestQuality = value.BestQuality; s.Quality = value.Quality; })); } }
    public string PlannedDestination => DownloadOrganization.Destination(Settings.Destination, DateTimeOffset.Now);
    public RelayCommand SaveProfileCommand { get; private set; } = null!;
    public RelayCommand DeleteProfileCommand { get; private set; } = null!;
    private void InitializeProfileCommands()
    {
        SaveProfileCommand = new(() => Run(() => ChangeQuickPreferencesAsync(s => { if (s.Profiles.Any(p => p.AudioFormat == s.AudioFormat && p.EmbedCover == s.EmbedCover && p.NamingPattern == s.NamingPattern && p.NumberTracks == s.NumberTracks && p.Destination == s.Destination && p.BestQuality == s.BestQuality && (s.BestQuality || p.Quality == s.Quality))) return; s.Profiles.Add(new() { Name = $"{(s.AudioFormat != "mp3" ? s.AudioFormat.ToUpperInvariant() : s.BestQuality ? "MP3 VBR" : s.Quality + "k")} · {Path.GetFileName(s.Destination.TrimEnd(Path.DirectorySeparatorChar))}", AudioFormat = s.AudioFormat, EmbedCover = s.EmbedCover, NumberTracks = s.NumberTracks, NamingPattern = s.NamingPattern, Destination = s.Destination, BestQuality = s.BestQuality, Quality = s.Quality }); })));
        DeleteProfileCommand = new(() => Run(() => ChangeQuickPreferencesAsync(s => s.Profiles.RemoveAll(p => p.Id == QuickProfile?.Id))), () => QuickProfile is not null);
    }
    public async Task ChangeQuickPreferencesAsync(Action<AppSettings> change)
    {
        var previous = Settings.Copy(); var next = Settings.Copy(); change(next); next.Normalize(); Directory.CreateDirectory(next.Destination);
        _state.Settings = next; if (_queue is not null) _queue.Settings = next;
        try { await SaveAsync(); }
        catch { _state.Settings = previous; if (_queue is not null) _queue.Settings = previous; RefreshQuickPreferences(); throw; }
        RefreshQuickPreferences(); ShowToast("Preferências rápidas salvas para os próximos downloads.");
    }
    private void RefreshQuickPreferences()
    {
        _refreshingQuick = true;
        try { _quickProfile = Settings.Profiles.FirstOrDefault(p => p.Id == _quickProfile?.Id); foreach (var name in new[] { nameof(QuickFormat), nameof(QuickIsMp3), nameof(DownloadLabel), nameof(Settings), nameof(QualityLabel), nameof(DestinationLabel), nameof(QuickQuality), nameof(QuickProfiles), nameof(QuickProfile), nameof(PlannedDestination) }) Raise(name); DeleteProfileCommand?.Refresh(); }
        finally { _refreshingQuick = false; }
    }
}
