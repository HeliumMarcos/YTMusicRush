using System.Diagnostics;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;
using YTMusicRush.App;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

[Collection("Avalonia UI")]
public sealed class QueueViewTests
{
    private static void Render() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private static DownloadJob Job(int i, string destination = "") => new() { Url = "https://www.youtube.com/watch?v=" + i.ToString("D11"), Destination = destination, Title = $"Música {i:D4}", Channel = "Artista", Status = JobStatus.Paused, CreatedAt = i };
    private static void Capture(Window window, string name)
    {
        if (Environment.GetEnvironmentVariable("YTMUSICRUSH_VISUAL_DIR") is not { } directory) return;
        Directory.CreateDirectory(directory); using var image = window.CaptureRenderedFrame(); image!.Save(Path.Combine(directory, name + ".png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
    [AvaloniaFact]
    public async Task FiltersSearchAndSortAreIndependentFromExecutionOrder()
    {
        await using var vm = new MainViewModel();
        foreach (var (status, i) in Enum.GetValues<JobStatus>().Select((s, i) => (s, i))) { var job = Job(i); job.Status = status; vm.Jobs.Add(job); }
        vm.Jobs[4].Title = "Canção de verão"; vm.Search = "cancao"; Assert.Equal(vm.Jobs[4].Id, Assert.Single(vm.VisibleJobs).Id);
        vm.Search = "ARTISTA"; Assert.Equal(9, vm.VisibleJobs.Count); vm.Search = "";
        foreach (var pair in new[] { ("queued", 1), ("downloading", 4), ("paused", 1), ("error", 1), ("completed", 1), ("cancelled", 1), ("active", 6) }) { vm.Filter = pair.Item1; Assert.Equal(pair.Item2, vm.VisibleJobs.Count); }
        var original = vm.Jobs.Select(j => j.Id).ToArray(); vm.Filter = "all"; vm.SelectedSort = vm.SortOptions.Single(o => o.Key == "newest");
        Assert.Equal(new[] { JobStatus.Verifying, JobStatus.Converting, JobStatus.Downloading, JobStatus.Preparing, JobStatus.Queued,
                             JobStatus.Error, JobStatus.Cancelled, JobStatus.Paused, JobStatus.Completed }, vm.VisibleJobs.Select(j => j.Status));
        Assert.False(vm.CanReorder); Assert.Equal(original, vm.Jobs.Select(j => j.Id));
        vm.Search = "inexistente"; Assert.True(vm.IsEmpty); Assert.Contains("encontrada", vm.EmptyTitle); vm.ResetViewCommand.Execute(null); Assert.Equal(9, vm.VisibleJobs.Count);
    }
    [AvaloniaTheory]
    [InlineData(640, false)] [InlineData(1220, true)]
    public async Task QueueStatesAndRowActionsStayDistinctAndAligned(int width, bool light)
    {
        await using var vm = new MainViewModel();
        vm.Jobs.Add(Job(1));
        vm.Jobs[0].Status = JobStatus.Completed;
        var waiting = Job(2); waiting.Status = JobStatus.Queued; vm.Jobs.Add(waiting);
        var downloading = Job(3); downloading.Status = JobStatus.Downloading; downloading.Progress = 46; vm.Jobs.Add(downloading);
        vm.Search = " ";
        var window = new MainWindow(vm, false) { Width = width, Height = 960, RequestedThemeVariant = light ? ThemeVariant.Light : ThemeVariant.Dark };
        window.Show(); Render();
        Assert.Equal(new[] { downloading.Id, waiting.Id, vm.Jobs[0].Id }, vm.VisibleJobs.Select(j => j.Id));
        var badges = window.GetVisualDescendants().OfType<Border>().Where(b => b.Name == "TrackStatusBadge").ToArray();
        Assert.Equal(3, badges.Length);
        Assert.Equal(3, badges.Select(b => Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(b.Background).Color).Distinct().Count());
        var menus = window.GetVisualDescendants().OfType<Button>().Where(b => b.Name == "TrackMenuButton").ToArray();
        Assert.Equal(3, menus.Length);
        Assert.All(menus, button => Assert.Equal(menus[0].TranslatePoint(default, window)!.Value.X, button.TranslatePoint(default, window)!.Value.X, 1));
        var remove = window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "RemoveTrackButton" && b.IsEffectivelyVisible);
        var row = remove.GetVisualAncestors().OfType<Grid>().First();
        var actions = row.Children.OfType<Button>().Where(b => b.IsEffectivelyVisible).ToArray();
        Assert.Equal(3, actions.Length);
        Assert.All(actions, button => Assert.Equal(remove.Bounds.Center.Y, button.Bounds.Center.Y, 1));
        var scroll = window.FindControl<ScrollViewer>("MainScroll")!;
        Assert.True(scroll.Extent.Width <= scroll.Viewport.Width + 1);
        var progress = window.GetVisualDescendants().OfType<ProgressBar>().Single(p => p.Name == "TrackProgress" && p.IsEffectivelyVisible);
        var title = window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == downloading.Title);
        Assert.Equal(title.TranslatePoint(default, window)!.Value.X, progress.TranslatePoint(default, window)!.Value.X, 1);
        Capture(window, $"fila-estados-{width}-{(light ? "claro" : "escuro")}");
        window.Close();
    }
    [AvaloniaTheory]
    [InlineData(640, false)] [InlineData(1220, false)] [InlineData(640, true)] [InlineData(1220, true)]
    public async Task LargeQueueVirtualizesAndKeepsSelectionWhenRecycling(int width, bool light)
    {
        await using var vm = new MainViewModel(); for (var i = 0; i < 1000; i++) vm.Jobs.Add(Job(i)); vm.Search = " "; vm.IsSelecting = true; vm.Jobs[0].IsSelected = true;
        var process = Process.GetCurrentProcess(); process.Refresh(); var memoryBefore = process.PrivateMemorySize64; var cpuBefore = process.TotalProcessorTime;
        var timer = Stopwatch.StartNew();
        var window = new MainWindow(vm, false) { Width = width, Height = 960, RequestedThemeVariant = light ? ThemeVariant.Light : ThemeVariant.Dark }; window.Show(); Render();
        var items = window.FindControl<ItemsControl>("DownloadItems")!; var scroll = window.FindControl<ScrollViewer>("QueueScroll")!;
        var realized = items.GetRealizedContainers().Count(); Assert.InRange(realized, 1, 40);
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height * 5);
        var checkbox = window.GetVisualDescendants().OfType<CheckBox>().First(c => c.Name == "SelectTrack"); Assert.True(checkbox.IsChecked);
        scroll.Offset = new Vector(0, 100000); Render(); Assert.InRange(items.GetRealizedContainers().Count(), 1, 40);
        Assert.True(vm.Jobs[0].IsSelected); scroll.Offset = default; Render();
        Assert.True(window.GetVisualDescendants().OfType<CheckBox>().First(c => c.Name == "SelectTrack").IsChecked);
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 20; i++) { vm.Search = "099"; vm.Search = " "; }
        Render(); timer.Stop(); process.Refresh();
        var result = new { width, light, jobs = vm.Jobs.Count, realized, elapsedMs = timer.Elapsed.TotalMilliseconds, cpuMs = (process.TotalProcessorTime - cpuBefore).TotalMilliseconds, privateMemoryDeltaMB = (process.PrivateMemorySize64 - memoryBefore) / 1048576d, managedFilterAllocMB = (GC.GetAllocatedBytesForCurrentThread() - allocatedBefore) / 1048576d };
        if (Environment.GetEnvironmentVariable("YTMUSICRUSH_VISUAL_DIR") is { } directory) { Directory.CreateDirectory(directory); File.WriteAllText(Path.Combine(directory, $"fila-benchmark-{width}-{light}.json"), JsonSerializer.Serialize(result)); }
        Assert.True(timer.Elapsed < TimeSpan.FromSeconds(12), JsonSerializer.Serialize(result));
        Assert.True(window.FindControl<Border>("DropCard")!.Bounds.Height <= (width < 800 ? 270 : 192));
        vm.Search = ""; Render(); Capture(window, $"fila-gestao-{width}-{(light ? "claro" : "escuro")}");
        window.KeyPress(Key.F, RawInputModifiers.Control, PhysicalKey.None, null); window.KeyRelease(Key.F, RawInputModifiers.Control, PhysicalKey.None, null); Render(); Assert.True(window.FindControl<TextBox>("QueueSearch")!.IsFocused);
        window.Close();
    }
    private sealed class Progress : IProcessRunner
    {
        public Action<string>? Line;
        public async Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> args, Action<string>? line, CancellationToken token) { Line = line; await Task.Delay(Timeout.Infinite, token); return new(0, "", ""); }
    }
    private sealed class CompletingDownload(string url) : IProcessRunner
    {
        public TaskCompletionSource Finish { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> args, Action<string>? line, CancellationToken token)
        {
            if (Path.GetFileNameWithoutExtension(executable) == "ffprobe") return new(0, """{"streams":[{"codec_name":"mp3"}]}""", "");
            if (args[^1] != url) await Task.Delay(Timeout.Infinite, token);
            await Finish.Task.WaitAsync(token);
            var destination = args[args.ToList().IndexOf("--paths") + 1];
            var output = Path.Combine(destination, "faixa.mp3");
            await File.WriteAllBytesAsync(output, [73, 68, 51, 0], token);
            line?.Invoke("__FILE__" + JsonSerializer.Serialize(output));
            return new(0, "", "");
        }
    }
    [AvaloniaFact]
    public async Task CompletionMovesTheRowBelowTheNextDownloadAndPreservesItsIdentity()
    {
        using var temp = new TempDirectory();
        var profile = new LibraryStore(Path.Combine(temp.Path, "profile"));
        var first = Job(1, temp.Path);
        var next = Job(2, temp.Path);
        await profile.SaveAsync(new() { Jobs = [first, next], Settings = new() { MaxConcurrentDownloads = 1 } }, TestContext.Current.CancellationToken);
        var runner = new CompletingDownload(first.Url);
        await using var vm = new MainViewModel();
        await vm.InitializeAsync(Path.Combine(temp.Path, "missing-tools"), profile.DirectoryPath, null, runner);
        var firstRow = vm.Jobs[0]; firstRow.IsSelected = true;
        vm.Control(firstRow); vm.Control(vm.Jobs[1]); Render();
        Assert.Equal(first.Id, vm.VisibleJobs[0].Id);
        runner.Finish.SetResult();
        for (var i = 0; i < 200 && !firstRow.IsCompleted; i++) { await Task.Delay(10, TestContext.Current.CancellationToken); Render(); }
        Assert.True(firstRow.IsCompleted, firstRow.Error);
        Assert.Equal(next.Id, vm.VisibleJobs[0].Id);
        Assert.Same(firstRow, vm.VisibleJobs[1]);
        Assert.True(firstRow.IsSelected);
        Assert.Same(firstRow, vm.Jobs[0]);
    }
    [AvaloniaFact]
    public async Task ProgressPreservesReferencesSelectionAndViewWhileBulkRemovalTargetsOnlyChosenIds()
    {
        using var temp = new TempDirectory(); var profile = Path.Combine(temp.Path, "profile"); var seed = Enumerable.Range(0, 300).Select(i => Job(i, temp.Path)).ToList();
        await new LibraryStore(profile).SaveAsync(new() { Jobs = seed }, TestContext.Current.CancellationToken);
        var runner = new Progress(); await using var vm = new MainViewModel(); await vm.InitializeAsync(Path.Combine(temp.Path, "missing-tools"), profile, null, runner);
        vm.IsSelecting = true; var selected = vm.Jobs[0]; selected.IsSelected = true; vm.Control(selected);
        for (var i = 0; i < 100 && runner.Line is null; i++) { await Task.Delay(10, TestContext.Current.CancellationToken); Render(); }
        runner.Line!("__PROGRESS__{\"status\":\"downloading\",\"downloaded\":20,\"total\":100,\"speed\":2000000}"); Render();
        var collectionChanges = 0; vm.VisibleJobs.CollectionChanged += (_, _) => collectionChanges++;
        for (var i = 21; i < 50; i++) { runner.Line!($"__PROGRESS__{{\"status\":\"downloading\",\"downloaded\":{i},\"total\":100}}"); Render(); }
        Assert.Same(selected, vm.Jobs[0]); Assert.True(selected.IsSelected); Assert.Equal(49, selected.Progress); Assert.Equal(0, collectionChanges);
        vm.Filter = "paused"; Assert.DoesNotContain(selected, vm.VisibleJobs); Assert.Contains("fora do filtro", vm.SelectionText); Assert.Equal(1, vm.SelectedCount);
        vm.RemoveSelectedCommand.Execute(null); Assert.DoesNotContain(vm.Jobs, j => j.Id == selected.Id); Assert.Equal(299, vm.Jobs.Count); Assert.Equal(0, vm.SelectedCount);
        await vm.DisposeAsync(); Assert.Equal(299, (await new LibraryStore(profile).LoadAsync(TestContext.Current.CancellationToken)).Jobs.Count);
    }
    [AvaloniaFact]
    public async Task RemoveButtonClearsOnlyTheFailedRowAndPersistsAfterClosing()
    {
        using var temp = new TempDirectory();
        var profile = new LibraryStore(Path.Combine(temp.Path, "profile"));
        var failed = Job(2, temp.Path); failed.Status = JobStatus.Error; failed.Error = "Falha de teste";
        var paused = Job(1, temp.Path);
        await profile.SaveAsync(new() { Jobs = [failed, paused] }, TestContext.Current.CancellationToken);
        await using var vm = new MainViewModel();
        await vm.InitializeAsync(Path.Combine(temp.Path, "missing-tools"), profile.DirectoryPath, null);
        var window = new MainWindow(vm, false) { Width = 640, Height = 960 }; window.Show(); Render();
        Button RemoveButton() => window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "RemoveTrackButton" && b.IsEffectivelyVisible);

        RemoveButton().RaiseEvent(new(Button.ClickEvent)); Render();
        Assert.Equal(paused.Id, Assert.Single(vm.Jobs).Id);
        Assert.True(vm.CanUndoClear);
        vm.UndoClearCommand.Execute(null); Render();
        Assert.Equal(failed.Id, vm.Jobs[0].Id);
        RemoveButton().RaiseEvent(new(Button.ClickEvent)); Render();
        window.Close(); await vm.DisposeAsync();
        Assert.Equal(paused.Id, Assert.Single((await profile.LoadAsync(TestContext.Current.CancellationToken)).Jobs).Id);
    }

    [AvaloniaFact]
    public async Task UndoRestoresOnlyClearedCompletedAndSelectionSurvivesClear()
    {
        using var temp = new TempDirectory(); var jobs = Enumerable.Range(0, 5).Select(i => Job(i, temp.Path)).ToList(); jobs[1].Status = jobs[3].Status = JobStatus.Completed;
        var profile = Path.Combine(temp.Path, "profile"); await new LibraryStore(profile).SaveAsync(new() { Jobs = jobs }, TestContext.Current.CancellationToken);
        await using var vm = new MainViewModel(); await vm.InitializeAsync(Path.Combine(temp.Path, "missing-tools"), profile, null);
        vm.IsSelecting = true; vm.Jobs[0].IsSelected = true; vm.ClearCommand.Execute(null); Assert.Equal(3, vm.Jobs.Count); Assert.True(vm.CanUndoClear); Assert.Equal(1, vm.SelectedCount);
        vm.UndoClearCommand.Execute(null); Assert.Equal(jobs.Select(j => j.Id), vm.Jobs.Select(j => j.Id)); Assert.False(vm.CanUndoClear); Assert.Equal(1, vm.SelectedCount);
    }
    private sealed class Failure : IProcessRunner
    {
        public Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> args, Action<string>? line, CancellationToken token) => Task.FromResult(new ProcessResult(1, "", "network connection failed"));
    }
    [AvaloniaFact]
    public async Task NewFailuresGenerateOneGroupedNoticeAndOldFailuresDoNotNotifyOnStartup()
    {
        using var temp = new TempDirectory(); var jobs = Enumerable.Range(0, 4).Select(i => Job(i, temp.Path)).ToList(); jobs[3].Status = JobStatus.Error;
        var profile = Path.Combine(temp.Path, "profile"); await new LibraryStore(profile).SaveAsync(new() { Jobs = jobs }, TestContext.Current.CancellationToken);
        await using var vm = new MainViewModel(); await vm.InitializeAsync(Path.Combine(temp.Path, "missing-tools"), profile, null, new Failure());
        var notices = new List<DownloadNotice>(); vm.DownloadsNotified += notices.Add; foreach (var job in vm.Jobs.Take(3)) vm.Control(job);
        for (var i = 0; i < 200 && notices.Count == 0; i++) { await Task.Delay(20, TestContext.Current.CancellationToken); Render(); }
        Assert.Single(notices); Assert.Equal(3, notices[0].Failed); Assert.True(vm.ToastIsError); Assert.Contains("falha", vm.QueueSummary);
    }
}
