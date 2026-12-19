using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;
using Avalonia;
using Avalonia.Styling;
using Avalonia.Threading;
using YTMusicRush.Core;

namespace YTMusicRush.App;

public sealed class RelayCommand(Action execute, Func<bool>? canExecute = null) : ICommand
{
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => canExecute?.Invoke() ?? true;
    public void Execute(object? parameter) => execute();
    public void Refresh() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

public sealed partial class MainViewModel : ObservableObject, IAsyncDisposable
{
    private LibraryStore? _store;
    private LibraryState _state = new();
    private DownloadQueue? _queue;
    private readonly CancellationTokenSource _saveShutdown = new();
    private Task? _progressSave;
    private CancellationTokenSource? _toastDelay;
    private bool _disposed;
    private string _url = "";
    public string Url { get => _url; set { if (Set(ref _url, value)) { CancelEntry(); InputError = ""; if (YouTubeLink.Parse(value) is { IsPlaylist: true, VideoUrl: not null } mixed) Playlist = mixed; DownloadCommand.Refresh(); } } }
    private string _inputError = "";
    public string InputError { get => _inputError; set { if (Set(ref _inputError, value)) Raise(nameof(HasInputError)); } }
    public bool HasInputError => InputError.Length > 0;
    private bool _isSettingsOpen;
    public bool IsSettingsOpen { get => _isSettingsOpen; set { if (Set(ref _isSettingsOpen, value)) { if (!value) ApplyTheme(); Raise(nameof(ShowPlaylistChoice)); Raise(nameof(CanUseMainContent)); } } }
    public bool ShowPlaylistChoice => HasPlaylist && !IsSettingsOpen;
    public bool CanUseMainContent => !HasPlaylist && !IsSettingsOpen;
    private bool _isAdding;
    public bool IsAdding { get => _isAdding; set { if (Set(ref _isAdding, value)) { Raise(nameof(DownloadLabel)); DownloadCommand.Refresh(); } } }
    public string DownloadLabel => IsAnalyzing ? "Analisando link…" : IsAdding ? "Preparando…" : HasEntryReview ? "Baixar seleção" : "Baixar " + Settings.AudioFormat.ToUpperInvariant();
    private bool _isReady;
    public bool IsReady { get => _isReady; private set { if (Set(ref _isReady, value)) { DownloadCommand.Refresh(); PreviewCommand?.Refresh(); RaiseReview(); RefreshSelection(); } } }
    private bool _isCheckingTools = true;
    public bool IsCheckingTools { get => _isCheckingTools; private set { if (Set(ref _isCheckingTools, value)) Raise(nameof(HasToolProblem)); } }
    public bool HasToolProblem => !IsCheckingTools && !IsReady;
    private int _recoveredCount;
    public int RecoveredCount { get => _recoveredCount; private set { if (Set(ref _recoveredCount, value)) { Raise(nameof(HasRecovered)); Raise(nameof(RecoveryText)); } } }
    public bool HasRecovered => RecoveredCount > 0;
    public string RecoveryText => RecoveredCount == 1 ? "1 download pendente recuperado. Retome quando quiser." : $"{RecoveredCount} downloads pendentes recuperados. Retome quando quiser.";
    private string _healthText = "Preparando suas ferramentas…";
    public string HealthText { get => _healthText; private set => Set(ref _healthText, value); }
    public string ToolVersion { get; private set; } = "";
    public AppSettings Settings => _state.Settings;
    private AppSettings _draft = new();
    public string DraftDestination { get => _draft.Destination; set => SetDraftDestination(value); }
    private void SetDraftDestination(string value) { _draft.Destination = value; Raise(nameof(DraftDestination)); }
    public int DraftQuality { get => _draft.Quality; set { _draft.Quality = value; _draft.BestQuality = false; RefreshQuality(); } }
    public bool IsBest { get => _draft.BestQuality; set { if (value) { _draft.BestQuality = true; RefreshQuality(); } } }
    private void RefreshQuality() { foreach (var name in new[] { nameof(IsBest), nameof(Is128), nameof(Is192), nameof(Is256), nameof(Is320) }) Raise(name); }
    public bool Is128 { get => !IsBest && DraftQuality == 128; set { if (value) DraftQuality = 128; } }
    public bool Is192 { get => !IsBest && DraftQuality == 192; set { if (value) DraftQuality = 192; } }
    public bool Is256 { get => !IsBest && DraftQuality == 256; set { if (value) DraftQuality = 256; } }
    public bool Is320 { get => !IsBest && DraftQuality == 320; set { if (value) DraftQuality = 320; } }
    public bool DraftAutoPaste { get => _draft.AutoPaste; set { _draft.AutoPaste = value; Raise(); } }
    public IReadOnlyList<int> ConcurrentOptions { get; } = Enumerable.Range(1, 8).ToArray();
    public int DraftConcurrent { get => _draft.MaxConcurrentDownloads; set { _draft.MaxConcurrentDownloads = value; Raise(); } }
    public string ParallelHint => $"✓  Suas músicas ficam salvas no seu computador. Até {Settings.MaxConcurrentDownloads} download(s) ao mesmo tempo.";
    public bool DraftNotifications { get => _draft.Notifications; set { _draft.Notifications = value; Raise(); } }
    public bool DraftHistory { get => _draft.History; set { _draft.History = value; Raise(); } }
    public bool DraftDark { get => _draft.Theme == "dark"; set { if (value) SetDraftTheme("dark"); } }
    public bool DraftLight { get => _draft.Theme == "light"; set { if (value) SetDraftTheme("light"); } }
    public bool DraftSystem { get => _draft.Theme == "system"; set { if (value) SetDraftTheme("system"); } }
    private void SetDraftTheme(string theme) { _draft.Theme = theme; foreach (var name in new[] { nameof(DraftDark), nameof(DraftLight), nameof(DraftSystem) }) Raise(name); SetTheme(theme); }
    public string QualityLabel => Settings.AudioFormat != "mp3" ? AudioOutput.Label(Settings.AudioFormat) : Settings.BestQuality ? "Melhor disponível · MP3 VBR" : $"{Settings.Quality} kbps";
    public string DestinationLabel => Path.GetFileName(Settings.Destination.TrimEnd(Path.DirectorySeparatorChar));
    private string _toast = "";
    public string Toast { get => _toast; set { if (Set(ref _toast, value)) Raise(nameof(HasToast)); } }
    public bool HasToast => Toast.Length > 0;
    public bool ToastIsError { get; private set; }
    private YouTubeLink? _playlist;
    public YouTubeLink? Playlist { get => _playlist; private set { if (Set(ref _playlist, value)) { Raise(nameof(HasPlaylist)); Raise(nameof(PlaylistHasVideo)); Raise(nameof(ShowPlaylistChoice)); Raise(nameof(CanUseMainContent)); Raise(nameof(PlaylistChoiceHint)); RaiseReview(); } } }
    public string PlaylistChoiceHint => Playlist?.PlaylistId?.StartsWith("RD", StringComparison.Ordinal) == true
        ? "O YouTube gerou um Mix para esta música. Você pode baixar só a faixa atual ou revisar as faixas disponíveis do Mix."
        : "Baixe a faixa atual ou revise a playlist com todas as faixas disponíveis já selecionadas.";
    public bool HasPlaylist => Playlist is not null;
    public bool PlaylistHasVideo => Playlist?.VideoUrl is not null;
    public ObservableCollection<DownloadJob> Jobs { get; } = [];
    public ObservableCollection<DownloadJob> VisibleJobs { get; } = [];
    private string _filter = "all";
    public string Filter { get => _filter; set { if (FilterOptions.Any(o => o.Key == value) && Set(ref _filter, value)) { Raise(nameof(SelectedFilter)); Raise(nameof(AllFilter)); Raise(nameof(ActiveFilter)); Raise(nameof(CompletedFilter)); RefreshVisible(); } } }
    public bool AllFilter => Filter == "all";
    public bool ActiveFilter => Filter == "active";
    public bool CompletedFilter => Filter == "completed";
    public int TotalCount => Jobs.Count;
    public int ActiveCount => Jobs.Count(job => job.IsActive);
    public int CompletedCount => Jobs.Count(job => job.IsCompleted);
    public bool HasFinished => Jobs.Any(job => job.IsCompleted);
    public bool IsEmpty => VisibleJobs.Count == 0;
    public string EmptyTitle => Search.Trim().Length > 0 ? "Nenhuma música encontrada." : Filter == "all" ? "Dê play na sua coleção." : Filter == "active" ? "Tudo em dia por aqui." : "Suas músicas vão aparecer aqui.";
    public string EmptyHint => Search.Trim().Length > 0 ? "Tente outro título ou artista, ou limpe os filtros." : Filter == "all" ? "Cole um link acima. A gente cuida do resto." : "Não há downloads neste estado. Escolha outro filtro.";
    public string FooterText => Jobs.Any(job => job.IsBusy) ? $"{Jobs.Count(job => job.IsBusy)} música(s) a caminho" : "Pronto para a sua próxima descoberta";
    public RelayCommand DownloadCommand { get; }
    public RelayCommand OpenSettingsCommand { get; }
    public RelayCommand CloseSettingsCommand { get; }
    public RelayCommand SaveSettingsCommand { get; }
    public RelayCommand RestoreCommand { get; }
    public RelayCommand ThemeCommand { get; }
    public RelayCommand OpenFolderCommand { get; }
    public RelayCommand ClearCommand { get; }
    public RelayCommand AllCommand { get; }
    public RelayCommand ActiveCommand { get; }
    public RelayCommand CompletedCommand { get; }
    public RelayCommand OnlyTrackCommand { get; }
    public RelayCommand PlaylistCommand { get; }
    public RelayCommand CancelPlaylistCommand { get; }
    public RelayCommand ResumeRecoveredCommand { get; }
    public MainViewModel(HttpClient? releaseClient = null, Func<string, bool>? installerLauncher = null)
    {
        _releaseClient = releaseClient ?? ReleaseTransport.CreateClient(); _installerLauncher = installerLauncher ?? LaunchVerifiedInstaller;
        InitializeQueueCommands();
        InitializeEntryCommands(); InitializeProfileCommands(); InitializeUpdateCommands();
        DownloadCommand = new(() => Run(SubmitAsync), () => !HasPlaylist && !IsAdding && !IsAnalyzing && IsReady && !string.IsNullOrWhiteSpace(Url) && (!HasEntryReview || CanEnqueueReview));
        OpenSettingsCommand = new(OpenSettings); CloseSettingsCommand = new(() => IsSettingsOpen = false);
        SaveSettingsCommand = new(() => Run(SaveSettingsAsync)); RestoreCommand = new(() => { _draft = new() { Destination = Settings.Destination }; RefreshDraft(); SetTheme(_draft.Theme); });
        ThemeCommand = new(() => Run(async () => { Settings.Theme = Settings.Theme switch { "dark" => "light", "light" => "system", _ => "dark" }; ApplyTheme(); await SaveAsync(); }));
        OpenFolderCommand = new(() => OpenFolder());
        ClearCommand = new(ClearFinished);
        AllCommand = new(() => Filter = "all"); ActiveCommand = new(() => Filter = "active"); CompletedCommand = new(() => Filter = "completed");
        OnlyTrackCommand = new(DownloadOnlyTrack, () => CanChooseEntrySource && (PlaylistHasVideo || ReviewHasVideo));
        PlaylistCommand = new(() => Run(() => InspectEntryAsync(true)), () => CanChooseEntrySource && HasPlaylist);
        CancelPlaylistCommand = new(CancelEntry);
        ResumeRecoveredCommand = new(() => { if (!IsReady || _queue is null) return; foreach (var job in _queue.Snapshot.Where(job => job.CanResume)) _queue.Control(job.Id, "resume"); RecoveredCount = 0; });
    }
    public async Task InitializeAsync(string toolDirectory, string dataDirectory, string? legacyDirectory, IProcessRunner? processRunner = null, IProcessRunner? healthRunner = null)
    {
        _store = new(dataDirectory, legacyDirectory);
        _credentials = new GitHubCredentials(dataDirectory);
        _state = await _store.LoadAsync();
        RecoveredCount = _store.RecoveredCount;
        var tools = ToolPaths.Locate(toolDirectory);
        _tools = tools;
        await new MediaToolUpdater(Transport(false)).RecoverAsync(Path.GetDirectoryName(tools.Converter)!, _saveShutdown.Token);
        _healthRunner = healthRunner;
        _queue = new(tools, Settings, _state.Jobs, processRunner, media: _state.Media);
        _queue.Changed += OnQueueChanged;
        _queue.Completed += job => Dispatcher.UIThread.Post(() => QueueNotice(false));
        _queue.Failed += job => Dispatcher.UIThread.Post(() => QueueNotice(true));
        _queue.Diagnostic += (id, error) => { try { File.AppendAllText(Path.Combine(dataDirectory, "download-errors.log"), $"{DateTimeOffset.Now:O} {id}\n{DownloadErrors.Sanitize(error)}\n"); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } };
        SyncJobs(); ApplyTheme(); RefreshQuickPreferences();
        await RefreshToolsCoreAsync();
        var pendingUpdate = Path.Combine(dataDirectory, "update-pending.json");
        if (File.Exists(pendingUpdate))
        {
            try { using var pending = System.Text.Json.JsonDocument.Parse(await File.ReadAllTextAsync(pendingUpdate)); var target = pending.RootElement.GetProperty("version").GetString() ?? ""; ShowToast(Version.TryParse(target, out var expected) && Version.Parse(AppVersion) >= expected ? $"YTMusicRush {AppVersion} instalado." : "A atualização anterior não foi concluída. Confira a versão e tente novamente."); File.Delete(pendingUpdate); }
            catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException or KeyNotFoundException) { }
        }
        Raise(nameof(CredentialStatus)); Raise(nameof(AutoCheckUpdates)); Raise(nameof(UseGitHubCli));
        if (_store.ImportedThisLoad) ShowToast("Sua coleção e suas preferências vieram junto. Bem-vindo ao YTMusicRush.");
    }
    public Task SubmitAsync() => SubmitEntryAsync();
    public async Task<BrowserReply> ReceiveBrowserDownloadAsync(string url, CancellationToken token = default)
    {
        var parsed = YouTubeLink.Parse(url);
        if (parsed?.VideoUrl is not { } video) return new(false, "Abra um vídeo do YouTube para baixar MP3.");
        if (_disposed || !IsReady || _queue is null) return new(false, "O aplicativo ainda não está pronto. Aguarde e tente novamente.");
        try
        {
            token.ThrowIfCancellationRequested();
            if (parsed.IsPlaylist)
            {
                if (IsAdding || IsAnalyzing || !string.IsNullOrWhiteSpace(Url) && !(HasPlaylist && Playlist?.Url == parsed.Url))
                    return new(false, "Conclua ou cancele o link em edição no aplicativo antes de enviar outro.");
                Url = parsed.Url;
                var choiceMessage = "Escolha no aplicativo: só este vídeo ou playlist.";
                ShowToast(choiceMessage); return new(true, choiceMessage, RequiresChoice: true);
            }
            var result = await _queue.EnqueueDetailedAsync(video, token: token);
            Filter = "all"; SyncJobs(); await SaveAsync();
            var message = result.Added > 0 ? "Música adicionada à fila do YTMusicRush." : result.Message;
            ShowToast(message); return new(result.Added > 0 || result.Duplicates > 0 || result.InLibrary > 0, message);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or OperationCanceledException) { return new(false, "Não foi possível confirmar o pedido. Confira a fila do aplicativo."); }
    }
    public async Task PasteAsync(string? text)
    {
        Url = text ?? "";
        var current = Url; if (IsAnalyzing && _analysisTask is not null) await _analysisTask;
        if (current != Url || _disposed) return;
        if (Settings.AutoPaste && (YouTubeLink.Parse(Url) is not null || LinkBatch.Parse(Url).Entries.Count > 0)) await SubmitAsync();
    }
    public void OpenSettings() { _draft = Settings.Copy(); RefreshDraft(); IsSettingsOpen = true; }
    private void RefreshDraft() { foreach (var name in new[] { nameof(DraftFormat), nameof(DraftIsMp3), nameof(DraftCover), nameof(DraftNumberTracks), nameof(DraftNaming), nameof(DraftDestination), nameof(IsBest), nameof(Is128), nameof(Is192), nameof(Is256), nameof(Is320), nameof(DraftAutoPaste), nameof(DraftConcurrent), nameof(DraftNotifications), nameof(DraftHistory), nameof(DraftDark), nameof(DraftLight), nameof(DraftSystem) }) Raise(name); }
    public async Task SaveSettingsAsync()
    {
        _draft.CheckAppUpdates = Settings.CheckAppUpdates; _draft.UseGitHubCli = Settings.UseGitHubCli;
        _draft.Normalize(); Directory.CreateDirectory(_draft.Destination);
        var previous = _state.Settings; _state.Settings = _draft.Copy();
        if (_queue is not null) _queue.Settings = Settings.Copy();
        try { await SaveAsync(); }
        catch { _state.Settings = previous; if (_queue is not null) _queue.Settings = previous.Copy(); throw; }
        ApplyTheme(); IsSettingsOpen = false; RefreshQuickPreferences();
        Raise(nameof(ParallelHint));
        ShowToast("Tudo salvo. Agora está do seu jeito.");
    }
    private void ApplyTheme() => SetTheme(Settings.Theme);
    private static void SetTheme(string theme) { if (Application.Current is { } app) app.RequestedThemeVariant = theme switch { "light" => ThemeVariant.Light, "system" => ThemeVariant.Default, _ => ThemeVariant.Dark }; }
    public void Control(DownloadJob job, string? action = null)
    {
        try { if (job.IsCompleted && action is null) OpenFolder(job); else _queue?.Control(job.Id, action ?? (job.CanPause ? "pause" : job.CanResume ? "resume" : "retry")); }
        catch (Exception ex) { ShowToast(ex.Message, true); }
    }
    public void Reorder(string fromId, string targetId)
    {
        if (_queue is null || fromId == targetId) return;
        if (!CanReorder) { ShowToast("Escolha Ordem da fila para reorganizar as músicas."); return; }
        var snapshot = _queue.Snapshot;
        var ids = snapshot.Select(job => job.Id).ToList(); var from = ids.IndexOf(fromId); var to = ids.IndexOf(targetId);
        if (from < 0 || to < 0 || QueueDisplayGroup(snapshot[from]) != QueueDisplayGroup(snapshot[to])) return;
        ids.RemoveAt(from); ids.Insert(to, fromId);
        try { _queue.Reorder(ids); } catch (ArgumentException ex) { ShowToast(ex.Message, true); }
    }
    public void Move(DownloadJob job, int offset)
    {
        var current = VisibleJobs.IndexOf(job); var next = current + offset;
        if (next >= 0 && next < VisibleJobs.Count) Reorder(job.Id, VisibleJobs[next].Id);
    }
    public void OpenFolder(DownloadJob? job = null)
    {
        try
        {
            var destination = job?.Destination ?? Settings.Destination; Directory.CreateDirectory(destination);
            if (OperatingSystem.IsWindows() && job?.FilePath is { } file && File.Exists(file)) { var info = new ProcessStartInfo("explorer.exe") { UseShellExecute = false }; info.ArgumentList.Add("/select,"); info.ArgumentList.Add(file); Process.Start(info); }
            else Process.Start(new ProcessStartInfo(destination) { UseShellExecute = true });
        }
        catch { ShowToast("Não foi possível abrir a pasta. Confira se o arquivo ainda está no destino.", true); }
    }
    private bool SyncJobs()
    {
        if (_queue is null) return false;
        RefreshToolActions();
        var snapshots = _queue.Snapshot;
        var checkpoint = Jobs.Count != snapshots.Count || snapshots.Where((job, index) => Jobs[index].Id != job.Id || Jobs[index].Status != job.Status).Any();
        var ids = snapshots.Select(j => j.Id).ToHashSet();
        var viewChanged = checkpoint;
        foreach (var existing in Jobs.Where(job => !ids.Contains(job.Id)).ToList()) Jobs.Remove(existing);
        foreach (var snapshot in snapshots)
        {
            if (!_jobsById.TryGetValue(snapshot.Id, out var existing)) Jobs.Add(snapshot);
            else { viewChanged |= existing.Title != snapshot.Title || existing.Channel != snapshot.Channel; existing.Apply(snapshot); }
        }
        if (checkpoint) for (var index = 0; index < snapshots.Count; index++) { if (Jobs[index].Id != snapshots[index].Id) Jobs.Move(Jobs.IndexOf(_jobsById[snapshots[index].Id]), index); }
        RefreshQueueCounts(); if (viewChanged) RefreshVisible();
        if (RecoveredCount > 0) RecoveredCount = Jobs.Count(job => job.CanResume);
        return checkpoint;
    }
    private int _queueSyncPosted;
    private void OnQueueChanged()
    {
        if (Interlocked.Exchange(ref _queueSyncPosted, 1) != 0) return;
        Dispatcher.UIThread.Post(() => { Interlocked.Exchange(ref _queueSyncPosted, 0); if (!_disposed) ScheduleSave(SyncJobs()); }, DispatcherPriority.Background);
    }
    private void ScheduleSave(bool checkpoint)
    {
        if (checkpoint) Run(SaveAsync);
        else if (_progressSave is null || _progressSave.IsCompleted) _progressSave = SaveProgressAsync();
    }
    private async Task SaveProgressAsync()
    {
        try { await Task.Delay(500, _saveShutdown.Token); await SaveAsync(); }
        catch (OperationCanceledException) { }
        catch { if (!_disposed) ShowToast("Não foi possível salvar a fila. Confira o espaço disponível.", true); }
    }
    private Task SaveAsync()
    {
        if (_store is null || _queue is null) return Task.CompletedTask;
        _state.Jobs = _queue.Snapshot.ToList(); _state.Media = _queue.MediaSnapshot.ToList(); return _store.SaveAsync(_state);
    }
    public async void Run(Func<Task> operation) { try { await operation(); } catch (OperationCanceledException) { } catch (Exception ex) { ShowToast(ex.Message, true); } }
    public void ShowToast(string message, bool error = false)
    {
        ToastIsError = error; Raise(nameof(ToastIsError)); Toast = message;
        _toastDelay?.Cancel(); _toastDelay?.Dispose(); _toastDelay = new(); var token = _toastDelay.Token;
        _ = HideAsync(); async Task HideAsync() { try { await Task.Delay(error ? 6500 : 4500, token); Toast = ""; } catch (OperationCanceledException) { } }
    }
    private Task? _disposeTask;
    public ValueTask DisposeAsync() => new(_disposeTask ??= DisposeCoreAsync());
    private async Task DisposeCoreAsync()
    {
        if (_disposed) return;
        _disposed = true; CancelEntry(); await _saveShutdown.CancelAsync(); _toastDelay?.Cancel();
        _updateCancellation?.Cancel(); if (_updateTask is not null) await _updateTask; _updateCancellation?.Dispose(); _releaseClient.Dispose(); AccessToken = "";
        if (_analysisTask is not null) await _analysisTask;
        if (_noticeTask is not null) await _noticeTask;
        await _toolShutdown.CancelAsync(); if (_toolTask is not null) { try { await _toolTask; } catch (OperationCanceledException) { } }
        if (_progressSave is not null) await _progressSave;
        if (_queue is not null) { await _queue.DisposeAsync(); await SaveAsync(); }
        _saveShutdown.Dispose(); _toastDelay?.Dispose();
        _toolShutdown.Dispose(); _toolClient.Dispose();
    }
}
