using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace YTMusicRush.Core;

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value; Raise(name); return true;
    }
    protected void Raise([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
}

[JsonConverter(typeof(JsonStringEnumConverter<JobStatus>))]
public enum JobStatus { Queued, Preparing, Downloading, Converting, Paused, Completed, Cancelled, Error, Verifying }

public sealed class AppSettings
{
    public string AudioFormat { get; set; } = "mp3";
    public string NamingPattern { get; set; } = "title";
    public bool EmbedCover { get; set; } = true;
    public bool NumberTracks { get; set; } = true;
    public int Quality { get; set; } = 192;
    public bool BestQuality { get; set; } = true;
    public string Destination { get; set; } = DefaultDestination;
    public bool AutoPaste { get; set; } = true;
    public int MaxConcurrentDownloads { get; set; } = 2;
    public bool Notifications { get; set; } = true;
    public bool History { get; set; } = true;
    public string Theme { get; set; } = "dark";
    public bool CheckAppUpdates { get; set; } = true;
    public bool UseGitHubCli { get; set; } = true;
    public List<DownloadProfile> Profiles { get; set; } = [];
    public static string DefaultDestination => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic) is { Length: > 0 } music ? music : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "YTMusicRush");
    public AppSettings Copy() { var copy = (AppSettings)MemberwiseClone(); copy.Profiles = (Profiles ?? []).Select(p => p.Copy()).ToList(); return copy; }
    public void Normalize()
    {
        AudioFormat = AudioOutput.NormalizeFormat(AudioFormat); NamingPattern = AudioOutput.NormalizeNaming(NamingPattern);
        foreach (var profile in (Profiles ?? []).OfType<DownloadProfile>()) { profile.AudioFormat = AudioOutput.NormalizeFormat(profile.AudioFormat); profile.NamingPattern = AudioOutput.NormalizeNaming(profile.NamingPattern); }
        if (Quality is not (128 or 192 or 256 or 320)) Quality = 192;
        if (MaxConcurrentDownloads is < 1 or > 8) MaxConcurrentDownloads = 2;
        if (string.IsNullOrWhiteSpace(Destination) || !Path.IsPathFullyQualified(Destination)) Destination = DefaultDestination;
        if (Theme is not ("light" or "system")) Theme = "dark";
        Profiles = (Profiles ?? []).Where(p => p is not null && Guid.TryParse(p.Id, out _) && Path.IsPathFullyQualified(p.Destination) && p.Quality is 128 or 192 or 256 or 320).DistinctBy(p => p.Id).TakeLast(6).ToList();
    }
}

public sealed class DownloadJob : ObservableObject
{
    private bool _isSelected, _showSelection;
    [JsonIgnore] public bool IsSelected { get => _isSelected; set => Set(ref _isSelected, value); }
    [JsonIgnore] public bool ShowSelection { get => _showSelection; set => Set(ref _showSelection, value); }
    [JsonIgnore] public string SelectionAccessibleName => $"Selecionar: {Title}";
    public string Id { get; set; } = Guid.NewGuid().ToString("D");
    public string Url { get; set; } = "";
    private string _title = "Encontrando sua música…";
    public string Title { get => _title; set { if (Set(ref _title, value)) { Raise(nameof(ActionAccessibleName)); Raise(nameof(MenuAccessibleName)); Raise(nameof(RemoveAccessibleName)); Raise(nameof(CancelAccessibleName)); Raise(nameof(ReorderAccessibleName)); Raise(nameof(SelectionAccessibleName)); Raise(nameof(RecoveryAccessibleName)); Raise(nameof(ProgressAccessibleName)); Raise(nameof(StatusAccessibleName)); } } }
    private string _channel = "YouTube";
    public string Channel { get => _channel; set => Set(ref _channel, value); }
    private string? _thumbnail;
    public string? Thumbnail { get => _thumbnail; set => Set(ref _thumbnail, value); }
    public double Duration { get; set; }
    private JobStatus _status;
    public JobStatus Status { get => _status; set { if (Set(ref _status, value)) { Raise(nameof(StatusText)); Raise(nameof(StatusIcon)); Raise(nameof(IsQueued)); Raise(nameof(TransferText)); Raise(nameof(IsProgressIndeterminate)); Raise(nameof(ProgressText)); Raise(nameof(IsActive)); Raise(nameof(IsBusy)); Raise(nameof(CanPause)); Raise(nameof(CanResume)); Raise(nameof(CanRetry)); Raise(nameof(IsCompleted)); Raise(nameof(HasError)); Raise(nameof(ActionLabel)); Raise(nameof(ActionIcon)); Raise(nameof(ActionAccessibleName)); Raise(nameof(StatusAccessibleName)); } } }
    private double _progress;
    public double Progress { get => _progress; set { if (Set(ref _progress, value)) Raise(nameof(ProgressText)); } }
    private double _speed;
    public double Speed { get => _speed; set { if (Set(ref _speed, value)) Raise(nameof(TransferText)); } }
    private double _eta;
    public double Eta { get => _eta; set { if (Set(ref _eta, value)) Raise(nameof(TransferText)); } }
    public string AudioFormat { get; set; } = "mp3";
    public string NamingPattern { get; set; } = "title";
    public bool EmbedCover { get; set; }
    public bool NumberTracks { get; set; }
    public int Quality { get; set; } = 192;
    public bool BestQuality { get; set; }
    public string? SourceCodec { get; set; }
    public double SourceBitrate { get; set; }
    public double SourceSampleRate { get; set; }
    public string Destination { get; set; } = "";
    public string? RootDestination { get; set; }
    public string? PlaylistId { get; set; }
    public string? PlaylistTitle { get; set; }
    public int TrackNumber { get; set; }
    public string? MetadataSummary { get; set; }
    public int OutputVersion { get; set; }
    public long CreatedAt { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    public string? FilePath { get; set; }
    private string? _error;
    public string? Error { get => _error; set { if (Set(ref _error, value)) Raise(nameof(HasError)); } }
    public DownloadFailureKind FailureKind { get; set; }
    public string? Diagnostic { get; set; }
    [JsonIgnore] public string RecoveryLabel => FailureKind is DownloadFailureKind.DiskFull or DownloadFailureKind.AccessDenied ? "Ver pasta" : FailureKind is DownloadFailureKind.MissingTool or DownloadFailureKind.Forbidden or DownloadFailureKind.InvalidOutput ? "Ver ferramentas" : "Abrir no YouTube";
    [JsonIgnore] public bool IsActive => Status is JobStatus.Queued or JobStatus.Preparing or JobStatus.Downloading or JobStatus.Converting or JobStatus.Verifying or JobStatus.Paused;
    [JsonIgnore] public bool IsBusy => Status is JobStatus.Preparing or JobStatus.Downloading or JobStatus.Converting or JobStatus.Verifying;
    [JsonIgnore] public bool IsQueued => Status == JobStatus.Queued;
    [JsonIgnore] public bool CanPause => IsBusy || Status == JobStatus.Queued;
    [JsonIgnore] public bool CanResume => Status == JobStatus.Paused;
    [JsonIgnore] public bool CanRetry => Status is JobStatus.Error or JobStatus.Cancelled;
    [JsonIgnore] public bool IsCompleted => Status == JobStatus.Completed;
    [JsonIgnore] public bool HasError => Status == JobStatus.Error && !string.IsNullOrEmpty(Error);
    [JsonIgnore] public bool IsProgressIndeterminate => Status is JobStatus.Queued or JobStatus.Preparing or JobStatus.Converting or JobStatus.Verifying;
    [JsonIgnore] public string ProgressText => IsProgressIndeterminate ? "" : $"{Math.Round(Progress)}%";
    [JsonIgnore] public string Details => $"{Channel}  ·  {AudioOutput.Label(AudioFormat)}  ·  {(AudioFormat != "mp3" ? "sem recodificar" : BestQuality ? "VBR · melhor disponível" : $"{Quality} kbps")}{(Duration > 0 ? $"  ·  {FormatDuration(Duration)}" : "")}";
    [JsonIgnore] public bool HasSourceAudio => !string.IsNullOrWhiteSpace(SourceCodec) && SourceCodec != "none";
    [JsonIgnore] public string SourceAudioText => !HasSourceAudio ? "" : $"Fonte: {(SourceCodec == "opus" ? "Opus" : SourceCodec!.StartsWith("mp4a", StringComparison.Ordinal) ? "AAC" : SourceCodec)}{(SourceBitrate > 0 ? $" · ≈ {SourceBitrate:F1} kbps" : "")}{(SourceSampleRate > 0 ? $" · {SourceSampleRate / 1000:0.#} kHz" : "")}";
    private static string FormatDuration(double seconds)
    {
        var duration = TimeSpan.FromSeconds(seconds);
        return duration.TotalHours >= 1 ? $"{(int)duration.TotalHours}:{duration.Minutes:00}:{duration.Seconds:00}" : $"{duration.Minutes}:{duration.Seconds:00}";
    }
    [JsonIgnore] public string StatusText => Status switch { JobStatus.Queued => "Na fila", JobStatus.Preparing => "Encontrando a música…", JobStatus.Downloading => "Baixando", JobStatus.Converting => AudioFormat == "mp3" ? "Convertendo e gravando tags…" : "Preparando áudio original…", JobStatus.Verifying => "Verificando o arquivo…", JobStatus.Paused => "Pausado", JobStatus.Completed => "Concluído", JobStatus.Cancelled => "Cancelado", _ => "Não foi possível baixar" };
    [JsonIgnore] public string StatusIcon => Status switch
    {
        JobStatus.Completed => "Check",
        JobStatus.Queued => "Clock",
        JobStatus.Paused => "Pause",
        JobStatus.Cancelled => "Close",
        JobStatus.Error => "Alert",
        _ => "Download"
    };
    [JsonIgnore] public string RemoveAccessibleName => $"Remover da lista: {Title}";
    [JsonIgnore] public string TransferText => Status == JobStatus.Downloading ? $"{(Speed >= 1_000_000 ? $"{Speed / 1_000_000:F1} MB/s" : $"{Speed / 1000:F0} KB/s")}  ·  {(Eta > 0 ? $"cerca de {Eta:F0}s restantes" : "Calculando tempo…")}" : StatusText;
    [JsonIgnore] public string ActionLabel => CanPause ? "Pausar" : CanResume ? "Retomar" : CanRetry ? "Tentar novamente" : "Abrir pasta";
    [JsonIgnore] public string ActionIcon => CanPause ? "Pause" : CanResume ? "Play" : CanRetry ? "Retry" : "Folder";
    [JsonIgnore] public string ActionAccessibleName => $"{ActionLabel}: {Title}";
    [JsonIgnore] public string MenuAccessibleName => $"Mais ações: {Title}";
    [JsonIgnore] public string CancelAccessibleName => $"Cancelar download: {Title}";
    [JsonIgnore] public string ReorderAccessibleName => $"Reordenar: {Title}";
    [JsonIgnore] public string ProgressAccessibleName => $"Download: {Title}";
    [JsonIgnore] public string RecoveryAccessibleName => $"{RecoveryLabel}: {Title}";
    [JsonIgnore] public string StatusAccessibleName => $"{Title}: {StatusText}";
    public void RefreshMetadata() { Raise(nameof(Details)); Raise(nameof(MetadataSummary)); Raise(nameof(TransferText)); Raise(nameof(HasSourceAudio)); Raise(nameof(SourceAudioText)); Raise(nameof(RecoveryLabel)); Raise(nameof(RecoveryAccessibleName)); Raise(nameof(ActionIcon)); Raise(nameof(ActionAccessibleName)); Raise(nameof(MenuAccessibleName)); Raise(nameof(RemoveAccessibleName)); Raise(nameof(CancelAccessibleName)); Raise(nameof(ReorderAccessibleName)); Raise(nameof(ProgressAccessibleName)); Raise(nameof(StatusAccessibleName)); }
    public DownloadJob Copy() => new() { Id = Id, Url = Url, Title = Title, Channel = Channel, Thumbnail = Thumbnail, Duration = Duration, Status = Status, Progress = Progress, Speed = Speed, Eta = Eta, AudioFormat = AudioFormat, EmbedCover = EmbedCover, NumberTracks = NumberTracks, NamingPattern = NamingPattern, TrackNumber = TrackNumber, MetadataSummary = MetadataSummary, Quality = Quality, BestQuality = BestQuality, SourceCodec = SourceCodec, SourceBitrate = SourceBitrate, SourceSampleRate = SourceSampleRate, Destination = Destination, RootDestination = RootDestination, PlaylistId = PlaylistId, PlaylistTitle = PlaylistTitle, OutputVersion = OutputVersion, CreatedAt = CreatedAt, FilePath = FilePath, Error = Error, FailureKind = FailureKind, Diagnostic = Diagnostic };
    public void Apply(DownloadJob source)
    {
        var metadataChanged = AudioFormat != source.AudioFormat || MetadataSummary != source.MetadataSummary || Title != source.Title || Channel != source.Channel || Duration != source.Duration || Quality != source.Quality || BestQuality != source.BestQuality || SourceCodec != source.SourceCodec || SourceBitrate != source.SourceBitrate || SourceSampleRate != source.SourceSampleRate || FailureKind != source.FailureKind;
        Title = source.Title; Channel = source.Channel; Thumbnail = source.Thumbnail; Duration = source.Duration;
        Status = source.Status; Progress = source.Progress; Speed = source.Speed; Eta = source.Eta;
        AudioFormat = source.AudioFormat; EmbedCover = source.EmbedCover; NumberTracks = source.NumberTracks; NamingPattern = source.NamingPattern; TrackNumber = source.TrackNumber; MetadataSummary = source.MetadataSummary;
        Quality = source.Quality; Destination = source.Destination; FilePath = source.FilePath; Error = source.Error;
        RootDestination = source.RootDestination; PlaylistId = source.PlaylistId; PlaylistTitle = source.PlaylistTitle; OutputVersion = source.OutputVersion;
        FailureKind = source.FailureKind; Diagnostic = source.Diagnostic;
        BestQuality = source.BestQuality; SourceCodec = source.SourceCodec; SourceBitrate = source.SourceBitrate; SourceSampleRate = source.SourceSampleRate;
        if (metadataChanged) RefreshMetadata();
    }
}

public sealed class LibraryState
{
    public int Version { get; set; } = 3;
    public AppSettings Settings { get; set; } = new();
    public List<DownloadJob> Jobs { get; set; } = [];
    public List<LibraryMedia> Media { get; set; } = [];
    public bool ImportedLegacy { get; set; }
}

public sealed record ToolPaths(string Downloader, string Converter, string Probe, string Runtime)
{
    public static ToolPaths Locate(string directory)
    {
        string Locate(string name) => Path.GetFullPath(Path.Combine(directory, name + (OperatingSystem.IsWindows() ? ".exe" : "")));
        return new(Locate("yt-dlp"), Locate("ffmpeg"), Locate("ffprobe"), Locate("node"));
    }
}
public sealed record ToolDiagnostic(string Name, bool Ready, string Version, string Message)
{
    public string Summary => $"{Name} · {(Ready ? Version : Message)}";
}
public sealed record ToolHealth(IReadOnlyList<ToolDiagnostic> Tools)
{
    public bool Downloader => Tools.Any(t => t.Name == "yt-dlp" && t.Ready);
    public bool Converter => Tools.Any(t => t.Name == "FFmpeg" && t.Ready);
    public bool Probe => Tools.Any(t => t.Name == "ffprobe" && t.Ready);
    public bool Runtime => Tools.Any(t => t.Name == "Node.js" && t.Ready);
    public string Version => Tools.FirstOrDefault(t => t.Name == "yt-dlp")?.Version ?? "";
    public bool Ready => Downloader && Converter && Probe && Runtime;
}
