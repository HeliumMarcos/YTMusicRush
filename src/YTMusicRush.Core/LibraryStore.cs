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
    public string FilePath => Path.Combine(DirectoryPath, "library.json");
    public async Task<LibraryState> LoadAsync(CancellationToken token = default)
    {
        Directory.CreateDirectory(DirectoryPath);
        var import = !File.Exists(FilePath) && legacyDirectory is not null && File.Exists(Path.Combine(legacyDirectory, "library.json"));
        var path = import ? Path.Combine(legacyDirectory!, "library.json") : FilePath;
        LibraryState state;
        try { state = JsonSerializer.Deserialize<LibraryState>(await File.ReadAllTextAsync(path, token), JsonOptions) ?? new(); }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            if (File.Exists(path) && !import) File.Copy(path, path + $".corrupt-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}", true);
            state = new();
        }
        state.Settings ??= new(); state.Settings.Normalize(); state.Jobs ??= [];
        state.Jobs = state.Settings.History ? state.Jobs.Where(j => Guid.TryParse(j.Id, out _) && YouTubeLink.Parse(j.Url) is not null && Path.IsPathFullyQualified(j.Destination)).TakeLast(100).ToList() : [];
        foreach (var job in state.Jobs) { if (job.IsBusy || job.Status == JobStatus.Queued) job.Status = JobStatus.Paused; job.Speed = 0; job.Eta = 0; }
        state.Version = 2;
        if (import) { ImportedThisLoad = true; state.ImportedLegacy = true; await SaveAsync(state, token); }
        return state;
    }
    public async Task SaveAsync(LibraryState state, CancellationToken token = default)
    {
        // Capture an immutable snapshot before awaiting another write.
        var content = JsonSerializer.Serialize(new LibraryState { Settings = state.Settings.Copy(), ImportedLegacy = state.ImportedLegacy, Jobs = state.Settings.History ? state.Jobs.TakeLast(100).ToList() : [] }, JsonOptions);
        await _writeLock.WaitAsync(token);
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            await File.WriteAllTextAsync(FilePath + ".tmp", content, token);
            File.Move(FilePath + ".tmp", FilePath, true);
        }
        finally { _writeLock.Release(); }
    }
}
