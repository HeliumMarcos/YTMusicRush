using System.Collections.ObjectModel;
using System.Diagnostics;
using YTMusicRush.Core;

namespace YTMusicRush.App;

public sealed partial class MainViewModel
{
    private ToolPaths? _tools;
    private IProcessRunner? _healthRunner;
    private readonly HttpClient _toolClient = new() { Timeout = TimeSpan.FromMinutes(2) };
    private readonly CancellationTokenSource _toolShutdown = new();
    private Task? _toolTask;
    private EngineRelease? _engineRelease;
    private bool _isToolOperation;
    public bool IsToolOperation { get => _isToolOperation; private set { Set(ref _isToolOperation, value); RefreshToolActions(); } }
    private string _engineMessage = "Verifique se há uma versão estável mais recente do yt-dlp.";
    public string EngineMessage { get => _engineMessage; private set => Set(ref _engineMessage, value); }
    public ObservableCollection<ToolDiagnostic> ToolDiagnostics { get; } = [];
    public bool CanCheckTools => !IsToolOperation && !IsUpdateBusy && _tools is not null;
    public bool CanInstallEngine => CanCheckTools && _engineRelease is not null && ToolUpdater.IsNewer(_engineRelease.Version, ToolVersion) && _queue?.CanMaintain == true;
    public bool CanRollbackEngine => CanCheckTools && _tools is not null && ToolUpdater.HasRollback(_tools.Downloader) && _queue?.CanMaintain == true;
    public string EngineInstallLabel => _engineRelease is null ? "Atualizar yt-dlp" : $"Instalar {_engineRelease.Version}";
    public string InstalledEngineLabel => $"Versão instalada: {(ToolVersion.Length == 0 ? "não encontrada" : ToolVersion)}";
    public string AvailableEngineLabel => $"Versão disponível: {_engineRelease?.Version ?? "ainda não consultada"}";
    public RelayCommand CheckToolsCommand => _checkTools ??= new(() => StartToolAction(CheckToolsAsync), () => CanCheckTools);
    public RelayCommand CheckEngineCommand => _checkEngine ??= new(() => StartToolAction(CheckEngineAsync), () => CanCheckTools);
    public RelayCommand InstallEngineCommand => _installEngine ??= new(() => StartToolAction(InstallEngineAsync), () => CanInstallEngine);
    public RelayCommand RollbackEngineCommand => _rollbackEngine ??= new(() => StartToolAction(RollbackEngineAsync), () => CanRollbackEngine);
    private RelayCommand? _checkTools, _checkEngine, _installEngine, _rollbackEngine;
    private void StartToolAction(Func<Task> action) { if (IsToolOperation) return; var task = action(); _toolTask = task; Run(() => task); }
    private void RefreshToolActions()
    {
        Raise(nameof(CanCheckTools)); Raise(nameof(CanInstallEngine)); Raise(nameof(CanRollbackEngine)); Raise(nameof(EngineInstallLabel)); Raise(nameof(InstalledEngineLabel)); Raise(nameof(AvailableEngineLabel));
        _checkTools?.Refresh(); _checkEngine?.Refresh(); _installEngine?.Refresh(); _rollbackEngine?.Refresh();
        RefreshUpdateActions();
    }
    private async Task RefreshToolsCoreAsync()
    {
        if (_tools is null || _disposed) return;
        var health = await ToolHealthCheck.CheckAsync(_tools, _toolShutdown.Token, _healthRunner);
        ToolDiagnostics.Clear(); foreach (var item in health.Tools) ToolDiagnostics.Add(item);
        ToolVersion = health.Version; IsReady = health.Ready; IsCheckingTools = false;
        HealthText = health.Ready ? "Tudo pronto para o play" : "Confira Configurações → Ferramentas";
        Raise(nameof(ToolVersion)); RefreshToolActions();
    }
    public async Task CheckToolsAsync()
    {
        if (!CanCheckTools) return;
        IsToolOperation = true;
        try { await RefreshToolsCoreAsync(); EngineMessage = IsReady ? "Todas as ferramentas estão prontas." : "Confira os itens abaixo e reinstale o app se houver ferramentas ausentes."; }
        finally { IsToolOperation = false; }
    }
    public async Task CheckEngineAsync()
    {
        if (!CanCheckTools) return;
        IsToolOperation = true; EngineMessage = "Consultando a versão oficial…";
        try
        {
            _engineRelease = await new ToolUpdater(_toolClient).CheckAsync(_toolShutdown.Token);
            EngineMessage = ToolUpdater.IsNewer(_engineRelease.Version, ToolVersion) ? $"Versão {_engineRelease.Version} disponível. Pause os downloads antes de instalar." : $"O yt-dlp {ToolVersion} já está atualizado em relação à versão estável disponível.";
        }
        catch (Exception ex) when (IsToolError(ex)) { _engineRelease = null; EngineMessage = ToolError(ex); }
        finally { IsToolOperation = false; }
    }
    public Task InstallEngineAsync() => ChangeEngineAsync(false);
    public Task RollbackEngineAsync() => ChangeEngineAsync(true);
    private async Task ChangeEngineAsync(bool rollback)
    {
        if (_tools is null || _queue is null || (rollback ? !CanRollbackEngine : !CanInstallEngine)) return;
        IsToolOperation = true; IsReady = false; IsCheckingTools = true; EngineMessage = rollback ? "Restaurando a versão anterior…" : "Baixando e verificando a atualização…"; HealthText = EngineMessage;
        try
        {
            using var lease = _queue.BeginMaintenance(); var updater = new ToolUpdater(_toolClient);
            if (rollback) await updater.RollbackAsync(_tools.Downloader, _toolShutdown.Token);
            else await updater.InstallAsync(_tools.Downloader, _engineRelease!, _toolShutdown.Token);
            EngineMessage = rollback ? "Versão anterior restaurada." : "yt-dlp atualizado e verificado. Você já pode baixar suas músicas.";
        }
        catch (Exception ex) when (IsToolError(ex)) { EngineMessage = ToolError(ex); }
        finally { if (!_disposed) await RefreshToolsCoreAsync(); IsToolOperation = false; }
    }
    private static bool IsToolError(Exception ex) => ex is IOException or HttpRequestException or OperationCanceledException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or System.Text.Json.JsonException or InvalidOperationException or KeyNotFoundException;
    private static string ToolError(Exception ex) => ex switch
    {
        OperationCanceledException => "A operação foi interrompida. Confira sua conexão e tente novamente.",
        HttpRequestException => "Não foi possível consultar ou baixar a atualização. Confira sua internet e tente novamente mais tarde.",
        UnauthorizedAccessException => "Sem permissão para atualizar as ferramentas. Reinstale o aplicativo na pasta do seu usuário.",
        IOException or InvalidOperationException => ex.Message,
        _ => "Não foi possível validar a atualização oficial. O motor existente foi preservado. Tente novamente mais tarde."
    };
    public void OpenSource(DownloadJob job)
    {
        var url = YouTubeLink.Parse(job.Url)?.VideoUrl; if (url is null) return;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { ShowToast("Não foi possível abrir o navegador. Copie o link pelo menu do item.", true); }
    }
    public void Recover(DownloadJob job)
    {
        if (job.FailureKind is DownloadFailureKind.DiskFull or DownloadFailureKind.AccessDenied) OpenSettings();
        else if (job.FailureKind is DownloadFailureKind.MissingTool or DownloadFailureKind.Forbidden or DownloadFailureKind.InvalidOutput) OpenTools();
        else OpenSource(job);
    }
    public void OpenTools() { OpenSettings(); ToolsRequested?.Invoke(); }
    public event Action? ToolsRequested;
    public string CreateDiagnostic(DownloadJob? job = null) => DownloadErrors.Sanitize($"YTMusicRush {typeof(MainViewModel).Assembly.GetName().Version?.ToString(3)}\n{string.Join("\n", ToolDiagnostics.Select(t => t.Summary))}\n{(job is null ? "" : $"Estado: {job.StatusText}\nCategoria: {job.FailureKind}\n{job.Error}\n{job.Diagnostic}")}");
}
