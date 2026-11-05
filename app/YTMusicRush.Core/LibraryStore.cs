using System.Text.Json;
using System.Text.Json.Serialization;

namespace YTMusicRush.Core;

public sealed class LibraryStore(string directory, string? legacyDirectory = null)
{
    public static JsonSerializerOptions JsonOptions { get; } = new()
    {
        PropertyNameCaseInsensitive = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    public string DirectoryPath { get; } = directory;
    public bool ImportedThisLoad { get; private set; }
    public int RecoveredCount { get; private set; }
    public string FilePath => Path.Combine(DirectoryPath, "library.json");
    public async Task<LibraryState> LoadAsync(CancellationToken token = default)
    {
        Directory.CreateDirectory(DirectoryPath);
        var import = !File.Exists(FilePath) && legacyDirectory is not null && File.Exists(Path.Combine(legacyDirectory, "library.json"));
        var path = import ? Path.Combine(legacyDirectory!, "library.json") : FilePath;
        StoredLibrary stored;
        try { stored = JsonSerializer.Deserialize<StoredLibrary>(await File.ReadAllTextAsync(path, token), JsonOptions) ?? new(); }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            if (File.Exists(path) && !import) File.Copy(path, path + $".corrupt-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}", true);
            stored = new();
        }
        var state = new LibraryState { Settings = stored.Settings ?? new(), ImportedLegacy = stored.ImportedLegacy };
        state.Settings.Normalize();
        var all = (stored.Jobs ?? []).Concat(stored.PendingJobs ?? []).Concat(stored.HistoryJobs ?? [])
            .Where(j => Guid.TryParse(j.Id, out _) && YouTubeLink.Parse(j.Url) is not null && Path.IsPathFullyQualified(j.Destination))
            .DistinctBy(j => j.Id).ToList();
        var order = (stored.JobOrder ?? []).Distinct().Select((id, index) => (id, index)).ToDictionary(pair => pair.id, pair => pair.index);
        var history = state.Settings.History ? all.Where(j => !IsPending(j)).TakeLast(100).Select(j => j.Id).ToHashSet() : [];
        state.Jobs = all.Where(j => IsPending(j) || history.Contains(j.Id)).OrderBy(j => order.GetValueOrDefault(j.Id, int.MaxValue)).ToList();
        state.Media = (stored.Media ?? []).Concat(all.Select(LibraryMedia.FromJob).OfType<LibraryMedia>()).Where(m => Path.IsPathFullyQualified(m.Root) && YouTubeLink.Parse(m.Url)?.VideoUrl is not null && DownloadQueue.IsSafeOutput(m.Root, m.FilePath)).DistinctBy(m => m.FilePath, StringComparer.OrdinalIgnoreCase).ToList();
        RecoveredCount = state.Jobs.Count(j => j.IsActive);
        foreach (var job in state.Jobs) { if (job.IsBusy || job.Status == JobStatus.Queued) job.Status = JobStatus.Paused; job.Speed = 0; job.Eta = 0; }
        if (import) { ImportedThisLoad = true; state.ImportedLegacy = true; await SaveAsync(state, token); }
        return state;
    }
    public async Task SaveAsync(LibraryState state, CancellationToken token = default)
    {
        // Capture an immutable snapshot before awaiting another write.
        var jobs = state.Jobs.Select(job => job.Copy()).ToList();
        var pending = jobs.Where(IsPending).ToList();
        var history = state.Settings.History ? jobs.Where(j => !IsPending(j)).TakeLast(100).ToList() : [];
        var retained = pending.Concat(history).Select(job => job.Id).ToHashSet();
        var content = JsonSerializer.Serialize(new StoredLibrary { Version = 3, Settings = state.Settings.Copy(), ImportedLegacy = state.ImportedLegacy,
            PendingJobs = pending, HistoryJobs = history, Media = state.Media.Concat(jobs.Select(LibraryMedia.FromJob).OfType<LibraryMedia>()).DistinctBy(m => m.FilePath, StringComparer.OrdinalIgnoreCase).ToList(), JobOrder = jobs.Where(job => retained.Contains(job.Id)).Select(job => job.Id).ToList() }, JsonOptions);
        await _writeLock.WaitAsync(token);
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            await File.WriteAllTextAsync(FilePath + ".tmp", content, token);
            File.Move(FilePath + ".tmp", FilePath, true);
        }
        finally { _writeLock.Release(); }
    }
    // Failures remain actionable tasks; only completed/cancelled items belong to history.
    private static bool IsPending(DownloadJob job) => job.Status is not (JobStatus.Completed or JobStatus.Cancelled);
    private sealed class StoredLibrary
    {
        public int Version { get; set; }
        public AppSettings? Settings { get; set; }
        public bool ImportedLegacy { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<DownloadJob>? Jobs { get; set; }
        public List<DownloadJob>? PendingJobs { get; set; }
        public List<DownloadJob>? HistoryJobs { get; set; }
        public List<string>? JobOrder { get; set; }
        public List<LibraryMedia>? Media { get; set; }
    }
}
