using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using YTMusicRush.Core;

namespace YTMusicRush.App;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private bool _canClose;
    private bool _closing;
    private bool _pasteRequested;
    private PointerPressedEventArgs? _gripPress;
    private Point _gripPoint;
    private string? _gripId;
    private BrowserBridgeServer? _browserBridge;
    private DesktopControl? _desktopControl;
    private Control? _settingsReturnFocus;
    private Control? _lastMainFocus;
    private TextBox UrlInput => this.FindControl<TextBox>("UrlBox")!;
    private Border DragLayer => this.FindControl<Border>("DragOverlay")!;
    public MainWindow() : this(new MainViewModel(), true, Program.Arguments.Contains("--background")) { }
    public MainWindow(MainViewModel viewModel, bool initialize, bool startInBackground = false)
    {
        InitializeComponent(); _vm = viewModel; DataContext = viewModel;
        UrlInput.AddHandler(KeyDownEvent, OnUrlKeyDown, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        if (startInBackground) { ShowActivated = false; ShowInTaskbar = false; }
        AddHandler(KeyDownEvent, OnWindowKeyDown, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        AddHandler(GotFocusEvent, (_, args) => { if (!_vm.IsSettingsOpen && args.Source is Control control) _lastMainFocus = control; });
        SizeChanged += (_, _) => ApplyAdaptiveLayout();
        PropertyChanged += (_, args) => { if (args.Property == WindowStateProperty) UpdateCaption(); };
        var firstOpen = true;
        Opened += (_, _) => { ApplyAdaptiveLayout(); UpdateCaption(); UrlInput.Focus(); if (firstOpen) { firstOpen = false; if (startInBackground) Hide(); } };
        _vm.ToolsRequested += () => Dispatcher.UIThread.Post(() => this.FindControl<StackPanel>("ToolsSection")?.BringIntoView());
        _vm.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.InputError) && _vm.HasInputError)
                Dispatcher.UIThread.Post(() => { if (_vm.CanUseMainContent && _vm.HasInputError) { var error = this.FindControl<TextBlock>("InputErrorText")!; error.BringIntoView(); error.Focus(); } }, DispatcherPriority.Loaded);
            if (args.PropertyName == nameof(MainViewModel.ShowPlaylistChoice))
            {
                if (_vm.ShowPlaylistChoice) FocusPlaylistChoice();
                else if (!_vm.IsSettingsOpen) Dispatcher.UIThread.Post(() => { if (_vm.CanUseMainContent && !_vm.HasInputError) UrlInput.Focus(); }, DispatcherPriority.Loaded);
            }
            if (args.PropertyName is nameof(MainViewModel.HasRecovered) or nameof(MainViewModel.IsSelecting)) ApplyAdaptiveLayout();
            if (args.PropertyName == nameof(MainViewModel.IsSettingsOpen))
            {
                if (_vm.IsSettingsOpen) _settingsReturnFocus = _lastMainFocus ?? FocusManager?.GetFocusedElement() as Control;
                Dispatcher.UIThread.Post(() => { if (_vm.IsSettingsOpen) this.FindControl<Button>("CloseSettingsButton")?.Focus(); else if (_vm.ShowPlaylistChoice) FocusPlaylistChoice(); else if (_settingsReturnFocus?.IsEffectivelyVisible == true && _settingsReturnFocus.IsEffectivelyEnabled) _settingsReturnFocus.Focus(); else this.FindControl<Button>("SettingsButton")?.Focus(); }, DispatcherPriority.Loaded);
            }
        };
        _vm.DownloadsNotified += notice =>
        {
            WindowsNotifications.Show(this, notice.Title, notice.Message, notice.HasFailures);
        };
        _vm.InstallerStarted += () => Close();
        var initializationStarted = false;
        if (initialize) Opened += async (_, _) =>
        {
            if (initializationStarted) return; initializationStarted = true;
            var args = Program.Arguments;
            string? Argument(string name) { var at = Array.IndexOf(args, name); return at >= 0 && at + 1 < args.Length ? args[at + 1] : null; }
            var customData = Argument("--data-dir");
            var data = customData ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YTMusicRush");
            var legacy = customData is null ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ytmusic-downloader") : Argument("--import-legacy-from");
            try
            {
                await _vm.InitializeAsync(AppPaths.ToolsDirectory, data, legacy);
                _desktopControl = new DesktopControl(action => { Dispatcher.UIThread.Post(() => { if (action == "shutdown") Close(); else ShowQueue(); }); return Task.CompletedTask; }); _desktopControl.Start();
                // Isolated UI test profiles never receive the user's browser requests.
                if (customData is null)
                {
                    _browserBridge = new BrowserBridgeServer(async (request, token) => await Dispatcher.UIThread.InvokeAsync(() => ReceiveBrowserRequestAsync(request, token)));
                    _browserBridge.Start();
                    _vm.CheckUpdatesOnStartup();
                }
            }
            catch (Exception ex) { _vm.ShowToast("Não foi possível abrir as preferências. " + ex.Message, true); }
        };
    }
    private void UpdateCaption()
    {
        var maximized = WindowState == WindowState.Maximized;
        this.FindControl<Controls.SymbolIcon>("MaximizeIcon")!.Kind = maximized ? "Restore" : "Maximize";
        var button = this.FindControl<Button>("MaximizeButton")!; var text = maximized ? "Restaurar janela" : "Maximizar janela";
        Avalonia.Automation.AutomationProperties.SetName(button, text); ToolTip.SetTip(button, text);
    }
    private void ApplyAdaptiveLayout()
    {
        var compact = ClientSize.Width < 800; var spacing = compact ? 16 : ClientSize.Width < 1000 ? 24 : 40;
        this.FindControl<StackPanel>("MainContent")!.Margin = new(compact ? 16 : 48, 0, compact ? 16 : 48, 15);
        this.FindControl<Border>("Header")!.Margin = new(spacing, 0);
        this.FindControl<Border>("Footer")!.Margin = new(spacing, 0);
        this.FindControl<Border>("DropCard")!.Padding = compact ? new(16, 16, 16, 0) : new(25, 24, 25, 0);
        this.FindControl<TextBlock>("IntroAside")!.IsVisible = ClientSize.Width >= 1000;
        this.FindControl<TextBlock>("BrandSubtitle")!.IsVisible = !compact;
        var entry = this.FindControl<Grid>("EntryGrid")!; entry.ColumnDefinitions = new(compact ? "*" : "*,180");
        var download = this.FindControl<Button>("DownloadButton")!; Grid.SetColumn(download, compact ? 0 : 1); Grid.SetRow(download, compact ? 1 : 0);
        download.Margin = compact ? new(0, 8, 0, 0) : new(0);
        var filters = this.FindControl<Grid>("FiltersGrid")!; filters.ColumnDefinitions = new(compact ? "200,*" : "200,*,150,Auto");
        var sort = this.FindControl<ComboBox>("QueueSort")!; Grid.SetColumn(sort, compact ? 0 : 2); Grid.SetRow(sort, compact ? 1 : 0);
        var select = this.FindControl<Button>("SelectModeButton")!; Grid.SetColumn(select, compact ? 1 : 3); Grid.SetRow(select, compact ? 1 : 0);
        var heading = this.FindControl<Grid>("CollectionHeading")!; heading.ColumnDefinitions = new(compact ? "*" : "*,Auto");
        var actions = this.FindControl<StackPanel>("CollectionActions")!; Grid.SetColumn(actions, compact ? 0 : 1); Grid.SetRow(actions, compact ? 1 : 0);
        actions.Margin = compact ? new(0, 7, 0, 0) : new(0);
        this.FindControl<ScrollViewer>("QueueScroll")!.MaxHeight = Math.Max(180, ClientSize.Height - 550 - (compact ? 95 : 0) - (_vm.HasRecovered ? 66 : 0) - (_vm.IsSelecting ? 60 : 0));
        this.FindControl<Border>("SettingsPanel")!.Width = Math.Min(414, Math.Max(0, ClientSize.Width - 24));
        this.FindControl<TextBlock>("HealthStatus")!.IsVisible = ClientSize.Width >= 1000;
        var quick = this.FindControl<Grid>("QuickInfo")!; quick.ColumnDefinitions = new(compact ? "*" : "*,Auto");
        var preferences = this.FindControl<StackPanel>("QualityActions")!; Grid.SetColumn(preferences, compact ? 0 : 1); Grid.SetRow(preferences, compact ? 1 : 0);
    }
    private void OnMinimize(object? sender, Avalonia.Interactivity.RoutedEventArgs args) => WindowState = WindowState.Minimized;
    private void OnMaximize(object? sender, Avalonia.Interactivity.RoutedEventArgs args) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void OnClose(object? sender, Avalonia.Interactivity.RoutedEventArgs args) => Close();
    protected override async void OnClosing(WindowClosingEventArgs args)
    {
        base.OnClosing(args);
        if (_canClose) return;
        args.Cancel = true;
        if (_closing) return; _closing = true;
        try { if (_desktopControl is not null) await _desktopControl.DisposeAsync(); if (_browserBridge is not null) await _browserBridge.DisposeAsync(); await _vm.DisposeAsync(); }
        catch (Exception ex) { System.Diagnostics.Trace.WriteLine(ex); }
        finally { _canClose = true; Close(); }
    }
    private void OnWindowKeyDown(object? sender, KeyEventArgs args)
    {
        // Let the selector dismiss its popup before handling Escape for the surrounding panel.
        if (args.Key == Key.Escape && this.GetVisualDescendants().OfType<ComboBox>().Any(c => c.IsDropDownOpen)) return;
        if (args.Key == Key.Escape && _vm.IsSettingsOpen) { _vm.IsSettingsOpen = false; args.Handled = true; return; }
        if (args.Key == Key.Escape && _vm.HasPlaylist) { _vm.CancelPlaylistCommand.Execute(null); UrlInput.Focus(); args.Handled = true; return; }
        if (_vm.ShowPlaylistChoice) return;
        if (args.KeyModifiers.HasFlag(KeyModifiers.Control) && args.Key == Key.OemComma) { if (!_vm.IsSettingsOpen) _vm.OpenSettings(); args.Handled = true; }
        if (!_vm.IsSettingsOpen && args.KeyModifiers.HasFlag(KeyModifiers.Control) && args.Key == Key.L) { UrlInput.Focus(); UrlInput.SelectAll(); UrlInput.BringIntoView(); args.Handled = true; }
        if (!_vm.IsSettingsOpen && args.KeyModifiers.HasFlag(KeyModifiers.Control) && args.Key == Key.F) { var search = this.FindControl<TextBox>("QueueSearch")!; search.Focus(); search.SelectAll(); search.BringIntoView(); args.Handled = true; }
        if (!_vm.IsSettingsOpen && args.Key == Key.Escape && _vm.IsSelecting) { _vm.IsSelecting = false; args.Handled = true; }
    }
    private void OnUrlKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Key == Key.Enter && !args.KeyModifiers.HasFlag(KeyModifiers.Shift)) { _vm.Run(_vm.SubmitAsync); args.Handled = true; }
        if (args.Key == Key.V && args.KeyModifiers.HasFlag(KeyModifiers.Control)) _pasteRequested = true;
    }
    private void OnUrlTextChanged(object? sender, TextChangedEventArgs args)
    {
        if (!_pasteRequested) return; _pasteRequested = false;
        Dispatcher.UIThread.Post(() => _vm.Run(() => _vm.PasteAsync(UrlInput.Text)));
    }
    private async void OnPaste(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        try { var clipboard = GetTopLevel(this)?.Clipboard; if (clipboard is not null) await _vm.PasteAsync(await clipboard.TryGetTextAsync()); UrlInput.Focus(); }
        catch { _vm.ShowToast("Use Ctrl+V para colar o link no campo.", true); }
    }
    private void OnFocusInput(object? sender, Avalonia.Interactivity.RoutedEventArgs args) { UrlInput.Focus(); UrlInput.BringIntoView(); }
    private DownloadJob? Track(object? sender) => (sender as Control)?.Tag is string id ? _vm.Jobs.FirstOrDefault(j => j.Id == id) : null;
    private void OnTrackMenu(object? sender, Avalonia.Interactivity.RoutedEventArgs args) { if (sender is Button button && button.ContextMenu is { } menu) { menu.PlacementTarget = button; menu.Open(button); } }
    private void OnOpenTrackSource(object? sender, Avalonia.Interactivity.RoutedEventArgs args) { if (Track(sender) is { } job) _vm.OpenSource(job); }
    private void OnOpenTrackFile(object? sender, Avalonia.Interactivity.RoutedEventArgs args) { if (Track(sender) is { } job) _vm.OpenFile(job); }
    private void OnRecoverTrack(object? sender, Avalonia.Interactivity.RoutedEventArgs args) { if (Track(sender) is { } job) _vm.Recover(job); }
    private async Task CopyTextAsync(string text)
    {
        try { if (GetTopLevel(this)?.Clipboard is { } clipboard) { await clipboard.SetTextAsync(text); _vm.ShowToast("Copiado para a área de transferência."); } }
        catch { _vm.ShowToast("Não foi possível copiar. Tente novamente.", true); }
    }
    private async void OnCopyTrackLink(object? sender, Avalonia.Interactivity.RoutedEventArgs args) { if (Track(sender) is { } job && YouTubeLink.Parse(job.Url)?.VideoUrl is { } url) await CopyTextAsync(url); }
    private async void OnCopyTrackDiagnostic(object? sender, Avalonia.Interactivity.RoutedEventArgs args) { if (Track(sender) is { } job) await CopyTextAsync(_vm.CreateDiagnostic(job)); }
    private async void OnCopyToolDiagnostic(object? sender, Avalonia.Interactivity.RoutedEventArgs args) => await CopyTextAsync(_vm.CreateDiagnostic());
    private void OnCloseBackdrop(object? sender, PointerPressedEventArgs args) => _vm.IsSettingsOpen = false;
    private async Task<BrowserReply> ReceiveBrowserRequestAsync(BrowserRequest request, CancellationToken token)
    {
        if (_closing) return new(false, "O aplicativo está fechando. Abra-o novamente.");
        if (request.Action == "ping") return new(true, "YTMusicRush conectado.");
        if (request.Action == "show") { ShowQueue(); return new(true, "Fila aberta no YTMusicRush."); }
        var reply = await _vm.ReceiveBrowserDownloadAsync(request.Url!, token);
        if (reply.Ok && reply.RequiresChoice) { _vm.IsSettingsOpen = false; ShowQueue(); FocusPlaylistChoice(); }
        return reply;
    }
    private void ShowQueue() { Show(); ShowInTaskbar = true; if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal; Activate(); }
    private void FocusPlaylistChoice() => Dispatcher.UIThread.Post(() => { if (_vm.ShowPlaylistChoice) this.FindControl<TextBlock>("PlaylistChoiceTitle")?.Focus(); }, DispatcherPriority.Loaded);
    private void OnOpenChromeExtension(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "ChromeExtension");
        try { if (Directory.Exists(directory)) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(directory) { UseShellExecute = true }); else _vm.ShowToast("Instale a versão atual do YTMusicRush para incluir a extensão.", true); }
        catch { _vm.ShowToast("Não foi possível abrir a pasta da extensão.", true); }
    }
    private void OnRepairChromeExtension(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        if (!OperatingSystem.IsWindows()) return;
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "YTMusicRush");
        var manifest = Path.Combine(directory, BrowserIntegration.HostName + ".json");
        if (!Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory).Equals(directory, StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(manifest) || !File.Exists(Path.Combine(directory, "YTMusicRush.Bridge.exe")))
        {
            _vm.ShowToast("Abra o YTMusicRush pelo menu Iniciar. Se o conector estiver ausente, execute o instalador atual.", true);
            return;
        }
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Google\Chrome\NativeMessagingHosts\" + BrowserIntegration.HostName);
            key.SetValue("", manifest, Microsoft.Win32.RegistryValueKind.String);
            _vm.ShowToast("Conexão registrada neste usuário. Clique em Verificar conexão na extensão do Chrome.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            _vm.ShowToast("O Windows recusou o registro da conexão neste usuário. Confira as permissões e tente novamente.", true);
        }
    }
    private async void OnChooseFolder(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        try
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new() { Title = "Onde suas músicas vão morar?", AllowMultiple = false });
            if (folders.Count > 0 && folders[0].TryGetLocalPath() is { } path) _vm.DraftDestination = path;
        }
        catch { _vm.ShowToast("Não foi possível abrir o seletor de pastas.", true); }
    }
    private async void OnChooseQuickFolder(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        try { var folders = await StorageProvider.OpenFolderPickerAsync(new() { Title = "Pasta para os próximos downloads", AllowMultiple = false }); if (folders.Count > 0 && folders[0].TryGetLocalPath() is { } path) await _vm.ChangeQuickPreferencesAsync(s => s.Destination = path); }
        catch { _vm.ShowToast("Não foi possível alterar a pasta. Confira o acesso ao destino.", true); }
    }
    private DownloadJob? FindJob(object? sender) => (sender as Control)?.DataContext as DownloadJob;
    private void OnTrackAction(object? sender, Avalonia.Interactivity.RoutedEventArgs args) { if (FindJob(sender) is { } job) _vm.Control(job); }
    private void OnTrackCancel(object? sender, Avalonia.Interactivity.RoutedEventArgs args) { if (FindJob(sender) is { } job) _vm.Control(job, "cancel"); }
    private void OnRemoveTrack(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        if (FindJob(sender) is not { } job) return;
        _vm.RemoveRecord(job.Id);
        this.FindControl<Button>("UndoClearButton")?.Focus();
    }
    private void OnGripKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.KeyModifiers.HasFlag(KeyModifiers.Alt) && args.Key is Key.Up or Key.Down && FindJob(sender) is { } job) { _vm.Move(job, args.Key == Key.Up ? -1 : 1); args.Handled = true; }
    }
    private void OnGripPressed(object? sender, PointerPressedEventArgs args)
    {
        if (args.GetCurrentPoint(this).Properties.IsLeftButtonPressed && FindJob(sender) is { } job) { _gripPress = args; _gripPoint = args.GetPosition(this); _gripId = job.Id; }
    }
    private async void OnGripMoved(object? sender, PointerEventArgs args)
    {
        var position = args.GetPosition(this);
        if (_gripPress is null || _gripId is null || !args.GetCurrentPoint(this).Properties.IsLeftButtonPressed || Math.Abs(position.X - _gripPoint.X) + Math.Abs(position.Y - _gripPoint.Y) < 7) return;
        var press = _gripPress; var id = _gripId; _gripPress = null; _gripId = null;
        var transfer = new DataTransfer(); transfer.Add(DataTransferItem.CreateText("YTMusicRush:job:" + id));
        await DragDrop.DoDragDropAsync(press, transfer, DragDropEffects.Move);
    }
    private void OnDragOver(object? sender, DragEventArgs args)
    {
        if (!_vm.CanUseMainContent) { args.DragEffects = DragDropEffects.None; return; }
        var text = args.DataTransfer.TryGetText();
        if (text?.StartsWith("YTMusicRush:job:", StringComparison.Ordinal) == true) { args.DragEffects = DragDropEffects.Move; return; }
        if (string.IsNullOrWhiteSpace(text)) { args.DragEffects = DragDropEffects.None; return; }
        args.DragEffects = DragDropEffects.Copy; DragLayer.IsVisible = true; args.Handled = true;
    }
    private void OnDragLeave(object? sender, DragEventArgs args) => DragLayer.IsVisible = false;
    private void OnDrop(object? sender, DragEventArgs args)
    {
        DragLayer.IsVisible = false;
        if (!_vm.CanUseMainContent) return;
        var text = args.DataTransfer.TryGetText();
        if (text is null || text.StartsWith("YTMusicRush:job:", StringComparison.Ordinal)) return;
        _vm.Url = text.Trim(); _vm.Run(_vm.SubmitAsync); args.Handled = true;
    }
    private void OnCardDrop(object? sender, DragEventArgs args)
    {
        var text = args.DataTransfer.TryGetText();
        if (text?.StartsWith("YTMusicRush:job:", StringComparison.Ordinal) == true && (sender as Border)?.Tag is string target) { _vm.Reorder(text[16..], target); args.Handled = true; }
    }
}

internal static class AppPaths
{
    public static string ToolsDirectory
    {
        get
        {
            var tools = Path.Combine(AppContext.BaseDirectory, "tools");
            if (Directory.Exists(tools)) return tools;
            for (DirectoryInfo? current = new(AppContext.BaseDirectory); current is not null; current = current.Parent)
            {
                var candidate = Path.Combine(current.FullName, "bin");
                if (File.Exists(Path.Combine(candidate, OperatingSystem.IsWindows() ? "yt-dlp.exe" : "yt-dlp"))) return candidate;
            }
            return tools;
        }
    }
}
