using System.Text.Json;

namespace YTMusicRush.Core;

public sealed record EnqueueResult(int Added, int Duplicates, int Full, int InLibrary = 0, int Unavailable = 0, int Invalid = 0)
{
    public string Message => $"{Added} música(s) adicionada(s)." + (Duplicates > 0 ? $" {Duplicates} já está(ão) na fila." : "") + (InLibrary > 0 ? $" {InLibrary} já está(ão) na biblioteca." : "") + (Full > 0 ? $" {Full} ignorada(s): fila cheia (100 pendentes)." : "") + (Unavailable > 0 ? $" {Unavailable} indisponível(is)." : "") + (Invalid > 0 ? $" {Invalid} link(s) inválido(s)." : "");
}
public sealed partial class DownloadQueue : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly List<DownloadJob> _jobs;
    private readonly Dictionary<string, RunSlot> _running = [];
    private readonly IProcessRunner _runner;
    private readonly ToolPaths _tools;
    private readonly CancellationTokenSource _shutdown = new();
    private bool _closed;
    private bool _readingPlaylist;
    private bool _maintenance;
    private AppSettings _settings;
    public AppSettings Settings
    {
        get { lock (_gate) return _settings.Copy(); }
        set { lock (_gate) { _settings = value.Copy(); _settings.Normalize(); } Pump(); }
    }
    public event Action? Changed;
    public event Action<DownloadJob>? Completed;
    public event Action<DownloadJob>? Failed;
    public event Action<string, string>? Diagnostic;
    private sealed class RunSlot { public CancellationTokenSource Cancellation { get; } = new(); public Task Task { get; set; } = Task.CompletedTask; }
    public DownloadQueue(ToolPaths tools, AppSettings settings, IEnumerable<DownloadJob>? jobs = null, IProcessRunner? runner = null, TimeProvider? timeProvider = null, IEnumerable<LibraryMedia>? media = null)
    {
        _tools = tools; _settings = settings.Copy(); _settings.Normalize(); _runner = runner ?? new ProcessRunner(); _jobs = jobs?.Select(j => j.Copy()).ToList() ?? [];
        foreach (var job in _jobs) if (job.IsBusy || job.Status == JobStatus.Queued) job.Status = JobStatus.Paused;
        _clock = timeProvider ?? TimeProvider.System; _media = (media ?? []).Concat(_jobs.Select(LibraryMedia.FromJob).OfType<LibraryMedia>()).DistinctBy(m => m.FilePath, StringComparer.OrdinalIgnoreCase).ToList();
    }
    public IReadOnlyList<DownloadJob> Snapshot { get { lock (_gate) return _jobs.Select(j => j.Copy()).ToList(); } }
    public int RunningCount { get { lock (_gate) return _running.Count; } }
    private void Notify() => Changed?.Invoke();
    private bool Update(DownloadJob job, Action update, CancellationToken token)
    {
        lock (_gate) { if (token.IsCancellationRequested || !_jobs.Contains(job)) return false; update(); }
        Notify(); return true;
    }

    public bool CanMaintain { get { lock (_gate) return !_closed && !_maintenance && !_readingPlaylist && _running.Count == 0 && !_jobs.Any(j => j.Status == JobStatus.Queued); } }
    public IDisposable BeginMaintenance()
    {
        lock (_gate) { if (!CanMaintain) throw new InvalidOperationException("Pause os downloads e aguarde a preparação terminar antes de alterar o motor."); _maintenance = true; }
        Notify(); return new MaintenanceLease(this);
    }
    private sealed class MaintenanceLease(DownloadQueue queue) : IDisposable
    {
        private int _disposed;
        public void Dispose() { if (Interlocked.Exchange(ref _disposed, 1) != 0) return; lock (queue._gate) queue._maintenance = false; queue.Pump(); }
    }
    public async Task<int> EnqueueAsync(string input, bool entirePlaylist = false, CancellationToken token = default) => (await EnqueueDetailedAsync(input, entirePlaylist, token)).Added;
    private void Pump()
    {
        lock (_gate)
        {
            if (_closed || _maintenance) return;
            while (_running.Count < _settings.MaxConcurrentDownloads)
            {
                var job = _jobs.FirstOrDefault(j => j.Status == JobStatus.Queued && !_running.ContainsKey(j.Id));
                if (job is null) break;
                var slot = new RunSlot(); _running[job.Id] = slot; job.Status = JobStatus.Preparing;
                slot.Task = Task.Run(() => RunAsync(job, slot));
            }
        }
        Notify();
    }

    private async Task RunAsync(DownloadJob job, RunSlot slot)
    {
        var token = slot.Cancellation.Token;
        var temporary = Path.Combine(job.Destination, ".ytmusicrush", job.Id);
        try
        {
            Directory.CreateDirectory(temporary);
            for (var attempt = 0; attempt < 2; attempt++)
            {
                token.ThrowIfCancellationRequested();
                var result = await _runner.RunAsync(_tools.Downloader, BuildArguments(job, temporary), line => ParseLine(job, line, token), token).ConfigureAwait(false);
                if (result.ExitCode == 0) break;
                if (attempt == 0 && DownloadErrors.CanRefresh(result.Error))
                {
                    Update(job, () => { job.Status = JobStatus.Preparing; job.Progress = 0; job.Speed = 0; }, token);
                    await Task.Delay(1500, token).ConfigureAwait(false); continue;
                }
                throw new IOException(result.Error);
            }
            token.ThrowIfCancellationRequested();
            var output = job.FilePath;
            if (string.IsNullOrEmpty(output) || !IsSafeOutput(job.Destination, output) || !string.Equals(Path.GetExtension(output), "." + AudioOutput.NormalizeFormat(job.AudioFormat), StringComparison.OrdinalIgnoreCase) || !File.Exists(output) || new FileInfo(output).Length == 0) throw new IOException("O arquivo de áudio não foi encontrado após a finalização.");
            Update(job, () => { job.Status = JobStatus.Verifying; job.Speed = 0; job.Eta = 0; }, token);
            var probe = await _runner.RunAsync(_tools.Probe, ["-v", "error", "-show_streams", "-show_format", "-of", "json", output], null, token).ConfigureAwait(false);
            if (probe.ExitCode != 0) throw new IOException("A verificação do arquivo de áudio falhou.");
            var verified = AudioOutput.Verify(probe.Output, job);
            Update(job, () => { job.MetadataSummary = $"Tags: {(verified.Title is null ? "título não informado" : "título")}, {(verified.Artist is null ? "artista não informado" : "artista")}" + (verified.Album is null ? "" : ", álbum") + (verified.Track is null ? "" : ", faixa") + (job.EmbedCover ? verified.Cover ? " · Capa incluída" : " · Capa indisponível" : ""); job.RefreshMetadata(); }, token);
            token.ThrowIfCancellationRequested();
            if (Update(job, () => { job.Status = JobStatus.Completed; job.Progress = 100; job.Speed = 0; job.Eta = 0; job.Error = null; RememberMedia(job); }, token)) Completed?.Invoke(job.Copy());
        }
        catch (OperationCanceledException) { /* Explicit pause/cancel/close already set the state. */ }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested)
            {
                var failure = DownloadErrors.FromException(ex);
                var detail = DownloadErrors.Sanitize(ex.Message); Diagnostic?.Invoke(job.Id, detail);
                if (Update(job, () => { job.FailureKind = failure.Kind; job.Diagnostic = detail; job.Status = JobStatus.Error; job.Error = failure.Message; job.Speed = 0; job.RefreshMetadata(); }, token)) Failed?.Invoke(job.Copy());
            }
        }
        finally
        {
            if (job.Status is JobStatus.Completed or JobStatus.Cancelled) { try { if (Directory.Exists(temporary)) Directory.Delete(temporary, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
            lock (_gate) _running.Remove(job.Id);
            slot.Cancellation.Dispose(); Notify(); Pump();
        }
    }

    public IReadOnlyList<string> BuildArguments(DownloadJob job, string temporary)
    {
        List<string> args = ["--ignore-config", "--no-plugin-dirs", "--no-playlist", "--no-simulate", "--no-colors", "--newline", "--progress", "--progress-delta", "0.3", "--socket-timeout", "20", "--retries", "3", "--continue", "--no-overwrites", "--format", AudioOutput.SourceSelector(job.AudioFormat), "--extract-audio", "--audio-format", AudioOutput.NormalizeFormat(job.AudioFormat), "--paths", job.Destination, "--paths", $"temp:{temporary}", "--output", AudioOutput.FileTemplate(job), "--print", "before_dl:__META__{\"title\":%(title)j,\"channel\":%(channel,uploader|YouTube)j,\"thumbnail\":%(thumbnail)j,\"duration\":%(duration)j,\"sourceCodec\":%(acodec)j,\"sourceBitrate\":%(abr)j,\"sourceSampleRate\":%(asr)j}", "--print", "after_move:__FILE__%(filepath)j", "--progress-template", "download:__PROGRESS__{\"downloaded\":%(progress.downloaded_bytes|0)j,\"total\":%(progress.total_bytes,progress.total_bytes_estimate|0)j,\"speed\":%(progress.speed|0)j,\"eta\":%(progress.eta|0)j,\"status\":%(progress.status)j}", "--progress-template", "postprocess:__CONVERT__", "--js-runtimes", $"node:{_tools.Runtime}"];
        if (job.AudioFormat == "mp3") args.AddRange(["--audio-quality", job.BestQuality ? "0" : $"{job.Quality}K"]);
        if (job.OutputVersion >= 2) AudioOutput.AddMetadataArguments(args, job, temporary); else args.Add("--embed-metadata");
        if (Path.IsPathFullyQualified(_tools.Converter)) { args.Add("--ffmpeg-location"); args.Add(Path.GetDirectoryName(_tools.Converter)!); }
        args.Add("--"); args.Add(job.Url); return args;
    }
    private void ParseLine(DownloadJob job, string line, CancellationToken token)
    {
        if (token.IsCancellationRequested) return;
        try
        {
            if (line.StartsWith("__META__", StringComparison.Ordinal))
            {
                using var doc = JsonDocument.Parse(line[8..]); var info = doc.RootElement;
                Update(job, () => { job.SourceCodec = Text(info, "sourceCodec"); job.SourceBitrate = Number(info, "sourceBitrate"); job.SourceSampleRate = Number(info, "sourceSampleRate"); job.Title = Text(info, "title") ?? "Música do YouTube"; job.Channel = Text(info, "channel") ?? "YouTube"; job.Duration = Number(info, "duration"); var thumbnail = Text(info, "thumbnail"); if (Uri.TryCreate(thumbnail, UriKind.Absolute, out var image) && image.Scheme == "https" && image.Host is "i.ytimg.com" or "img.youtube.com") job.Thumbnail = thumbnail; job.RefreshMetadata(); }, token);
            }
            else if (line.StartsWith("__PROGRESS__", StringComparison.Ordinal))
            {
                using var doc = JsonDocument.Parse(line[12..]); var p = doc.RootElement;
                Update(job, () => { job.Status = Text(p, "status") == "finished" ? JobStatus.Converting : JobStatus.Downloading; var total = Number(p, "total"); job.Progress = total > 0 ? Math.Clamp(Number(p, "downloaded") / total * 100, 0, 99) : 0; job.Speed = Number(p, "speed"); job.Eta = Number(p, "eta"); }, token);
            }
            else if (line.StartsWith("__CONVERT__", StringComparison.Ordinal)) Update(job, () => { job.Status = JobStatus.Converting; job.Progress = 99; }, token);
            else if (line.StartsWith("__FILE__", StringComparison.Ordinal))
            {
                var path = JsonSerializer.Deserialize<string>(line[8..]);
                if (path is not null && IsSafeOutput(job.Destination, path)) Update(job, () => job.FilePath = Path.GetFullPath(path), token);
            }
        }
        catch (JsonException) { /* Ignore partial or non-protocol output. */ }
    }
    internal static string? Text(JsonElement item, string name) => item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    internal static double Number(JsonElement item, string name) => item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var result) && double.IsFinite(result) ? result : 0;
    public static bool IsSafeOutput(string destination, string path)
    {
        if (!Path.IsPathFullyQualified(path) || Path.GetExtension(path).ToLowerInvariant() is not (".mp3" or ".m4a" or ".opus")) return false;
        var relative = Path.GetRelativePath(Path.GetFullPath(destination), Path.GetFullPath(path));
        return !Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }
    public void Control(string id, string action)
    {
        ControlMany([id], action);
    }
    public QueueActionResult ControlMany(IEnumerable<string> ids, string action)
    {
        if (action is not ("pause" or "resume" or "retry" or "cancel")) throw new ArgumentException("Ação de fila inválida.");
        var requested = ids.ToHashSet(); var applied = 0;
        lock (_gate)
        {
            if (_closed) throw new InvalidOperationException("O aplicativo está sendo fechado.");
            if (_maintenance && action is "resume" or "retry") throw new InvalidOperationException("Aguarde a atualização das ferramentas terminar.");
            foreach (var job in _jobs.Where(j => requested.Contains(j.Id)))
            {
                if (action == "pause" && job.CanPause) { job.Status = JobStatus.Paused; job.Speed = 0; if (_running.TryGetValue(job.Id, out var slot)) slot.Cancellation.Cancel(); }
                else if (action == "cancel" && job.Status is not (JobStatus.Completed or JobStatus.Cancelled)) { job.Status = JobStatus.Cancelled; job.Speed = 0; if (_running.TryGetValue(job.Id, out var slot)) slot.Cancellation.Cancel(); }
                else if (action == "resume" && job.CanResume || action == "retry" && job.CanRetry)
                {
                    if (_jobs.Any(j => j.Id != job.Id && j.IsActive && DownloadKey.For(j) == DownloadKey.For(job)) || (!job.IsActive && _jobs.Count(j => j.IsActive) >= 100)) continue;
                    job.Status = JobStatus.Queued; job.Error = null; job.Diagnostic = null; job.FailureKind = DownloadFailureKind.Unknown; job.FilePath = null;
                }
                else continue;
                applied++;
            }
        }
        Notify(); Pump(); return new(applied, requested.Count - applied);
    }
    public void Reorder(IReadOnlyList<string> ids)
    {
        lock (_gate)
        {
            if (ids.Count != _jobs.Count || ids.Distinct().Count() != ids.Count || ids.Any(id => _jobs.All(job => job.Id != id))) throw new ArgumentException("A fila mudou. Tente reorganizar novamente.");
            var map = _jobs.ToDictionary(j => j.Id); _jobs.Clear(); _jobs.AddRange(ids.Select(id => map[id]));
        }
        Notify();
    }
    public IReadOnlyList<RemovedQueueItem> ClearFinished() => RemoveRecords(job => job.IsCompleted);

    public IReadOnlyList<RemovedQueueItem> RemoveRecord(string id) => RemoveRecords(job => job.Id == id && !job.IsActive);

    private IReadOnlyList<RemovedQueueItem> RemoveRecords(Predicate<DownloadJob> matches)
    {
        List<RemovedQueueItem> removed;
        lock (_gate)
        {
            if (_closed) return [];
            removed = _jobs.Select((job, index) => (Job: job, Index: index))
                .Where(item => matches(item.Job)).Select(item => new RemovedQueueItem(item.Job.Copy(), item.Index)).ToList();
            if (removed.Count > 0) _jobs.RemoveAll(matches);
        }
        Notify(); return removed;
    }
    public int RestoreFinished(IReadOnlyList<RemovedQueueItem> removed)
    {
        var restored = 0;
        lock (_gate)
        {
            if (_closed) return 0;
            var existing = _jobs.Select(j => j.Id).ToHashSet();
            foreach (var item in removed.OrderBy(i => i.Index)) if (!item.Job.IsActive && existing.Add(item.Job.Id)) { _jobs.Insert(Math.Clamp(item.Index, 0, _jobs.Count), item.Job.Copy()); restored++; }
        }
        Notify(); return restored;
    }
    // Removing a record never deletes a user's MP3 or resumable partial files.
    public int Remove(IEnumerable<string> ids)
    {
        var requested = ids.ToHashSet(); int removed;
        lock (_gate)
        {
            if (_closed) return 0;
            foreach (var job in _jobs.Where(j => requested.Contains(j.Id))) if (_running.TryGetValue(job.Id, out var slot)) { job.Status = JobStatus.Paused; slot.Cancellation.Cancel(); }
            removed = _jobs.RemoveAll(j => requested.Contains(j.Id));
        }
        Notify(); Pump(); return removed;
    }
    public async ValueTask DisposeAsync()
    {
        List<Task> tasks;
        lock (_gate)
        {
            if (_closed) return;
            _closed = true; _shutdown.Cancel();
            foreach (var job in _jobs.Where(j => j.IsBusy || j.Status == JobStatus.Queued)) job.Status = JobStatus.Paused;
            foreach (var slot in _running.Values) slot.Cancellation.Cancel();
            tasks = _running.Values.Select(r => r.Task).ToList();
        }
        await Task.WhenAll(tasks).ConfigureAwait(false); _shutdown.Dispose();
    }
}
