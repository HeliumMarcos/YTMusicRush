using YTMusicRush.Core;

namespace YTMusicRush.App;

public sealed partial class MainViewModel
{
    public IReadOnlyList<QueueChoice> AudioFormatOptions { get; } = new[] { new QueueChoice("mp3", "MP3 (padrão)"), new("m4a", "M4A / AAC original"), new("opus", "Opus original") };
    public IReadOnlyList<QueueChoice> NamingOptions { get; } = new[] { new QueueChoice("title", "Título"), new("artist-title", "Artista - título"), new("track-title", "Número - título (playlist)") };
    public QueueChoice DraftFormat { get => AudioFormatOptions.First(o => o.Key == _draft.AudioFormat); set { if (value is null) return; _draft.AudioFormat = value.Key; Raise(nameof(DraftFormat)); Raise(nameof(DraftIsMp3)); } }
    public bool DraftIsMp3 => _draft.AudioFormat == "mp3";
    public bool DraftCover { get => _draft.EmbedCover; set { _draft.EmbedCover = value; Raise(); } }
    public bool DraftNumberTracks { get => _draft.NumberTracks; set { _draft.NumberTracks = value; Raise(); } }
    public QueueChoice DraftNaming { get => NamingOptions.First(o => o.Key == _draft.NamingPattern); set { if (value is null) return; _draft.NamingPattern = value.Key; Raise(); } }
    public QueueChoice QuickFormat { get => AudioFormatOptions.First(o => o.Key == Settings.AudioFormat); set { if (!_refreshingQuick && value is not null && value != QuickFormat) Run(() => ChangeQuickPreferencesAsync(s => s.AudioFormat = value.Key)); } }
    public bool QuickIsMp3 => Settings.AudioFormat == "mp3";
}
