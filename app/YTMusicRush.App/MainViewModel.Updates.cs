using System.Diagnostics;
using YTMusicRush.Core;

namespace YTMusicRush.App;

public sealed partial class MainViewModel
{
    private readonly HttpClient _releaseClient;
    private readonly Func<string, bool> _installerLauncher;
    private static bool LaunchVerifiedInstaller(string path) { using var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = false, Arguments = "/S /RESTART" }); return process is not null; }
    private GitHubCredentials? _credentials;
    private ReleaseFile? _appRelease, _mediaRelease;
    private CancellationTokenSource? _updateCancellation;
    private Task? _updateTask;
    private bool _isUpdateBusy, _hasAppUpdate;
    private bool _isAppUpdateOperation, _isUpdateIndeterminate;
    private int _updateRevision;
    public string AppVersion => ProductVersion.Current;
    public string AppFooter => "Menos cliques. Mais música.     v" + AppVersion;
    public bool IsUpdateBusy { get => _isUpdateBusy; private set { if (Set(ref _isUpdateBusy, value)) { Raise(nameof(IsAppUpdateBusy)); RefreshUpdateActions(); } } }
    public bool IsAppUpdateBusy => IsUpdateBusy && _isAppUpdateOperation;
    public bool IsUpdateIndeterminate { get => _isUpdateIndeterminate; private set { if (Set(ref _isUpdateIndeterminate, value)) Raise(nameof(UpdateProgressText)); } }
    public bool HasAppUpdate { get => _hasAppUpdate; private set => Set(ref _hasAppUpdate, value); }
    private string _appUpdateMessage = "Verifique novas releases do YTMusicRush.";
    public string AppUpdateMessage { get => _appUpdateMessage; private set => Set(ref _appUpdateMessage, value); }
    private string _mediaUpdateMessage = "Consulte a versão estável do conjunto FFmpeg/ffprobe.";
    public string MediaUpdateMessage { get => _mediaUpdateMessage; private set => Set(ref _mediaUpdateMessage, value); }
    private double _updateProgress;
    public double UpdateProgress { get => _updateProgress; private set { if (Set(ref _updateProgress, value)) Raise(nameof(UpdateProgressText)); } }
    public string UpdateProgressText => IsUpdateIndeterminate ? "Aguarde…" : $"{UpdateProgress:0}%";
    public string AppUpdateLabel => _appRelease is { } r ? $"Baixar e atualizar para {r.Version}" : "Baixar e atualizar";
    public bool CanInstallApp => !IsUpdateBusy && !IsToolOperation && _appRelease is not null && ToolUpdater.IsNewer(_appRelease.Version, AppVersion);
    public bool CanInstallMedia => !IsUpdateBusy && !IsToolOperation && _queue?.CanMaintain == true && _mediaRelease is not null && (MediaToolUpdater.IsNewer(_mediaRelease.Version, MediaVersion("FFmpeg")) || MediaToolUpdater.IsNewer(_mediaRelease.Version, MediaVersion("ffprobe")));
    public bool CanRollbackMedia => !IsUpdateBusy && !IsToolOperation && _queue?.CanMaintain == true && _tools is not null && MediaToolUpdater.HasRollback(Path.GetDirectoryName(_tools.Converter)!);
    public string MediaVersions => $"Instalados: FFmpeg {MediaVersion("FFmpeg")} · ffprobe {MediaVersion("ffprobe")}\nDisponível: {_mediaRelease?.Version ?? "não consultada"}";
    private string MediaVersion(string name) => ToolDiagnostics.FirstOrDefault(t => t.Name == name && t.Ready)?.Version ?? "não encontrado";
    private string _accessToken = "";
    public string AccessToken { get => _accessToken; set => Set(ref _accessToken, value); }
    public string CredentialStatus => _credentials?.HasStoredToken == true ? "Token protegido pelo Windows neste perfil." : Settings.UseGitHubCli ? "Usar sessão local do GitHub CLI quando disponível." : "Informe um token com leitura de conteúdo do repositório privado.";
    public bool UseGitHubCli { get => Settings.UseGitHubCli; set { Settings.UseGitHubCli = value; Raise(); Raise(nameof(CredentialStatus)); Run(SaveAsync); } }
    public bool AutoCheckUpdates { get => Settings.CheckAppUpdates; set { Settings.CheckAppUpdates = value; Raise(); Run(SaveAsync); } }
    public RelayCommand CheckAppUpdateCommand { get; private set; } = null!;
    public RelayCommand InstallAppUpdateCommand { get; private set; } = null!;
    public RelayCommand LaterUpdateCommand { get; private set; } = null!;
    public RelayCommand CheckMediaUpdateCommand { get; private set; } = null!;
    public RelayCommand InstallMediaUpdateCommand { get; private set; } = null!;
    public RelayCommand RollbackMediaCommand { get; private set; } = null!;
    public RelayCommand CancelUpdateCommand { get; private set; } = null!;
    public RelayCommand SaveAccessCommand { get; private set; } = null!;
    public RelayCommand ClearAccessCommand { get; private set; } = null!;
    public event Action? InstallerStarted;
    private void InitializeUpdateCommands()
    {
        CheckAppUpdateCommand = new(() => StartUpdate(CheckAppUpdateAsync, true), () => !IsUpdateBusy);
        InstallAppUpdateCommand = new(() => StartUpdate(InstallAppUpdateAsync, true), () => CanInstallApp);
        LaterUpdateCommand = new(() => HasAppUpdate = false, () => !IsAppUpdateBusy);
        CheckMediaUpdateCommand = new(() => StartUpdate(CheckMediaUpdateAsync), () => !IsUpdateBusy);
        InstallMediaUpdateCommand = new(() => StartUpdate(token => ChangeMediaAsync(false, token)), () => CanInstallMedia);
        RollbackMediaCommand = new(() => StartUpdate(token => ChangeMediaAsync(true, token)), () => CanRollbackMedia);
        CancelUpdateCommand = new(() => _updateCancellation?.Cancel());
        SaveAccessCommand = new(() => Run(async () => { if (_credentials is null) return; try { await _credentials.StoreAsync(AccessToken); AccessToken = ""; Raise(nameof(CredentialStatus)); ShowToast("Acesso salvo com proteção do Windows."); } catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { AccessToken = ""; ShowToast("Não foi possível salvar a credencial. Confira o token e tente novamente.", true); } }));
        ClearAccessCommand = new(() => { try { _credentials?.Clear(); AccessToken = ""; Raise(nameof(CredentialStatus)); ShowToast("Credencial removida deste perfil."); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { ShowToast("Não foi possível remover a credencial. Confira a permissão da pasta do perfil.", true); } });
    }
    private void RefreshUpdateActions() { foreach (var name in new[] { nameof(CanInstallApp), nameof(CanInstallMedia), nameof(CanRollbackMedia), nameof(MediaVersions), nameof(AppUpdateLabel) }) Raise(name); CheckAppUpdateCommand?.Refresh(); InstallAppUpdateCommand?.Refresh(); LaterUpdateCommand?.Refresh(); CheckMediaUpdateCommand?.Refresh(); InstallMediaUpdateCommand?.Refresh(); RollbackMediaCommand?.Refresh(); _checkTools?.Refresh(); _checkEngine?.Refresh(); _installEngine?.Refresh(); _rollbackEngine?.Refresh(); }
    private ReleaseTransport Transport(bool authenticated) => new(_releaseClient, authenticated ? token => _credentials?.GetAsync(Settings.UseGitHubCli, token) ?? Task.FromResult<string?>(null) : null);
    private void StartUpdate(Func<CancellationToken, Task> operation, bool appOperation = false)
    {
        if (IsUpdateBusy || _disposed) return; _updateCancellation?.Dispose(); _updateCancellation = CancellationTokenSource.CreateLinkedTokenSource(_saveShutdown.Token); _updateRevision++; _isAppUpdateOperation = appOperation; UpdateProgress = 0; IsUpdateIndeterminate = true; IsUpdateBusy = true;
        async Task Execute() { try { await operation(_updateCancellation.Token); } catch (OperationCanceledException) { AppUpdateMessage = "Operação cancelada. Nenhuma instalação foi confirmada."; MediaUpdateMessage = "Operação cancelada; confira as versões instaladas."; } catch (Exception ex) when (ex is IOException or HttpRequestException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidOperationException or KeyNotFoundException or System.ComponentModel.Win32Exception) { var message = ex is UnauthorizedAccessException ? ex.Message : "Não foi possível verificar ou instalar a atualização. Confira a rede, o espaço livre e tente novamente."; AppUpdateMessage = message; MediaUpdateMessage = message; } finally { IsUpdateBusy = false; } }
        _updateTask = Execute();
    }
    private IProgress<double> CreateUpdateProgress(CancellationToken token)
    {
        var revision = _updateRevision;
        return new Progress<double>(p => { if (!_disposed && !token.IsCancellationRequested && revision == _updateRevision) { UpdateProgress = Math.Clamp(p, 0, 100); IsUpdateIndeterminate = false; } });
    }
    public async Task CheckAppUpdateAsync(CancellationToken token)
    {
        AppUpdateMessage = "Consultando releases privadas…"; _appRelease = null;
        var release = await new AppReleaseUpdater(Transport(true)).CheckAsync(token); _appRelease = release;
        HasAppUpdate = ToolUpdater.IsNewer(release.Version, AppVersion); AppUpdateMessage = HasAppUpdate ? $"YTMusicRush {release.Version} disponível. A atualização pausa a fila, fecha o app e reabre após instalar." : $"A versão {AppVersion} está atualizada em relação à release disponível ({release.Version})."; RefreshUpdateActions();
    }
    public async Task InstallAppUpdateAsync(CancellationToken token)
    {
        if (_credentials is null || _queue is null || _appRelease is not { } release || !ToolUpdater.IsNewer(release.Version, AppVersion)) return;
        var path = Path.Combine(_store!.DirectoryPath, "updates", release.Name); AppUpdateMessage = "Baixando o instalador e verificando SHA-256…";
        await new AppReleaseUpdater(Transport(true)).DownloadAsync(release, path, CreateUpdateProgress(token), token);
        token.ThrowIfCancellationRequested();
        // Block new work before persisting the paused queue. Reversible until installer launch succeeds.
        try
        {
            IsReady = false; CancelEntry(); if (_analysisTask is not null) await _analysisTask;
            _queue.ControlMany(_queue.Snapshot.Where(j => j.CanPause).Select(j => j.Id).ToArray(), "pause");
            while (_queue.RunningCount > 0) await Task.Delay(50, token); SyncJobs(); await SaveAsync();
            using var maintenance = _queue.BeginMaintenance();
            await File.WriteAllTextAsync(Path.Combine(_store.DirectoryPath, "update-pending.json"), System.Text.Json.JsonSerializer.Serialize(new { version = release.Version }), token);
            using var verified = AppReleaseUpdater.OpenVerifiedInstaller(path, release);
            if (!_installerLauncher(path)) throw new IOException("Não foi possível iniciar o instalador.");
            AppUpdateMessage = "Instalador verificado iniciado. Fechando o aplicativo…"; InstallerStarted?.Invoke();
        }
        catch { if (!_disposed) await RefreshToolsCoreAsync(); throw; }
    }
    public async Task CheckMediaUpdateAsync(CancellationToken token) { _mediaRelease = await new MediaToolUpdater(Transport(false)).CheckAsync(token); MediaUpdateMessage = $"Conjunto estável {_mediaRelease.Version} consultado. Instalação e restauração exigem fila pausada."; RefreshUpdateActions(); }
    private async Task ChangeMediaAsync(bool rollback, CancellationToken token)
    {
        if (_queue is null || _tools is null || (rollback ? !CanRollbackMedia && !IsUpdateBusy : _mediaRelease is null)) return;
        IsReady = false; var directory = Path.GetDirectoryName(_tools.Converter)!; MediaUpdateMessage = rollback ? "Restaurando os dois executáveis…" : "Baixando e verificando FFmpeg/ffprobe…";
        try { using var lease = _queue.BeginMaintenance(); var updater = new MediaToolUpdater(Transport(false)); if (rollback) await updater.RollbackAsync(directory, token); else await updater.InstallAsync(directory, _mediaRelease!, CreateUpdateProgress(token), token); MediaUpdateMessage = rollback ? "Conjunto anterior restaurado." : "FFmpeg e ffprobe atualizados e verificados."; }
        finally { if (!_disposed) await RefreshToolsCoreAsync(); RefreshUpdateActions(); }
    }
    public void CheckUpdatesOnStartup() { if (Settings.CheckAppUpdates) StartUpdate(CheckAppUpdateAsync, true); }
}
