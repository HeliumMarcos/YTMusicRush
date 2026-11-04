using System.Collections.Concurrent;
using YTMusicRush.Core;
using Xunit;

namespace YTMusicRush.Tests;

public sealed class QueueTests
{
    private static readonly ToolPaths Tools = new("yt-dlp", "ffmpeg", "ffprobe", "node");
    private static readonly string[] Urls = ["https://youtu.be/BaW_jenozKc", "https://youtu.be/YE7VzlLtp-4", "https://youtu.be/jNQXAC9IVRw"];
    private static async Task Until(Func<bool> predicate) { for (var i = 0; i < 300; i++) { if (predicate()) return; await Task.Delay(10); } Assert.True(predicate(), "Timed out waiting for the queue."); }
    [Fact]
    public async Task RunsAtMostTwoAndAdvancesAfterCancellation()
    {
        using var temp = new TempDirectory(); var runner = new BlockingRunner();
        await using var queue = new DownloadQueue(Tools, new() { Destination = temp.Path }, runner: runner);
        foreach (var url in Urls) await queue.EnqueueAsync(url, token: TestContext.Current.CancellationToken);
        await Until(() => runner.Calls.Count == 2); Assert.Equal(2, queue.RunningCount);
        Assert.Equal(JobStatus.Queued, queue.Snapshot[2].Status);
        queue.Control(queue.Snapshot[0].Id, "cancel");
        await Until(() => runner.Calls.Count == 3); Assert.Equal(JobStatus.Cancelled, queue.Snapshot[0].Status); Assert.Equal(2, queue.RunningCount);
    }
    [Fact]
    public async Task PausesResumesAndDeduplicates()
    {
        using var temp = new TempDirectory(); var runner = new BlockingRunner();
        await using var queue = new DownloadQueue(Tools, new() { Destination = temp.Path }, runner: runner);
        Assert.Equal(1, await queue.EnqueueAsync(Urls[0], token: TestContext.Current.CancellationToken)); await Until(() => runner.Calls.Count == 1);
        Assert.Equal(0, await queue.EnqueueAsync(Urls[0], token: TestContext.Current.CancellationToken)); var id = queue.Snapshot[0].Id;
        queue.Control(id, "pause"); await Until(() => queue.RunningCount == 0);
        Assert.Equal(JobStatus.Paused, queue.Snapshot[0].Status);
        queue.Control(id, "resume"); await Until(() => runner.Calls.Count == 2);
    }
    [Fact]
    public async Task ParsesProgressAndVerifiesMp3BeforeCompleting()
    {
        using var temp = new TempDirectory();
        var runner = new CallbackRunner((executable, arguments, line) =>
        {
            if (executable == "ffprobe") return new(0, "{\"streams\":[{\"codec_name\":\"mp3\"}]}", "");
            var destination = arguments[arguments.ToList().IndexOf("--paths") + 1]; Directory.CreateDirectory(destination); var mp3 = Path.Combine(destination, "test.mp3"); File.WriteAllBytes(mp3, [73, 68, 51, 0]);
            line?.Invoke("__META__{\"title\":\"Faixa\",\"channel\":\"Canal\",\"duration\":null,\"thumbnail\":\"https://evil.example/a.png\",\"sourceCodec\":\"opus\",\"sourceBitrate\":136.4,\"sourceSampleRate\":48000}");
            line?.Invoke("__PROGRESS__{\"downloaded\":500,\"total\":1000,\"speed\":null,\"eta\":null,\"status\":\"downloading\"}");
            line?.Invoke("__CONVERT__"); line?.Invoke("__FILE__" + System.Text.Json.JsonSerializer.Serialize(mp3));
            Assert.Contains("--ignore-config", arguments); Assert.Equal(Urls[0].Replace("youtu.be/", "www.youtube.com/watch?v="), arguments[^1]);
            return new(0, "", "");
        });
        await using var queue = new DownloadQueue(Tools, new() { Destination = temp.Path }, runner: runner);
        await queue.EnqueueAsync(Urls[0], token: TestContext.Current.CancellationToken); await Until(() => queue.Snapshot[0].Status == JobStatus.Completed);
        Assert.Equal(100, queue.Snapshot[0].Progress); Assert.Null(queue.Snapshot[0].Thumbnail);
        Assert.True(queue.Snapshot[0].BestQuality);
        Assert.Equal("opus", queue.Snapshot[0].SourceCodec); Assert.Equal(136.4, queue.Snapshot[0].SourceBitrate); Assert.Equal(48000, queue.Snapshot[0].SourceSampleRate);
    }
    [Fact]
    public async Task SuccessWithoutOutputIsAnError()
    {
        using var temp = new TempDirectory();
        await using var queue = new DownloadQueue(Tools, new() { Destination = temp.Path }, runner: new CallbackRunner((_, _, _) => new(0, "", "")));
        await queue.EnqueueAsync(Urls[0], token: TestContext.Current.CancellationToken); await Until(() => queue.Snapshot[0].Status == JobStatus.Error);
    }
    [Fact]
    public async Task RefreshesExpiredMediaUrlOnceButDoesNotLoop()
    {
        using var temp = new TempDirectory(); var calls = 0;
        await using var queue = new DownloadQueue(Tools, new() { Destination = temp.Path }, runner: new CallbackRunner((_, _, _) => { Interlocked.Increment(ref calls); return new(1, "", "HTTP Error 403: Forbidden"); }));
        await queue.EnqueueAsync(Urls[0], token: TestContext.Current.CancellationToken); await Until(() => queue.Snapshot[0].Status == JobStatus.Error);
        Assert.Equal(2, calls);
    }
    [Fact]
    public async Task ReordersAndRejectsIncompleteLists()
    {
        using var temp = new TempDirectory(); await using var queue = new DownloadQueue(Tools, new() { Destination = temp.Path }, runner: new BlockingRunner());
        foreach (var url in Urls) await queue.EnqueueAsync(url, token: TestContext.Current.CancellationToken);
        var ids = queue.Snapshot.Select(j => j.Id).Reverse().ToList(); queue.Reorder(ids);
        Assert.Equal(ids, queue.Snapshot.Select(j => j.Id)); Assert.Throws<ArgumentException>(() => queue.Reorder(ids.Take(1).ToList()));
    }
    [Fact]
    public async Task ExpandsPlaylistAndDeduplicatesEntries()
    {
        using var temp = new TempDirectory();
        var runner = new PlaylistRunner(); await using var queue = new DownloadQueue(Tools, new() { Destination = temp.Path }, runner: runner);
        Assert.Equal(2, await queue.EnqueueAsync("https://youtube.com/playlist?list=PL1234567890abc", true, TestContext.Current.CancellationToken));
        Assert.Equal(2, queue.Snapshot.Count);
    }
    private sealed class BlockingRunner : IProcessRunner
    {
        public ConcurrentBag<string> Calls { get; } = [];
        public async Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> arguments, Action<string>? onLine, CancellationToken token) { Calls.Add(arguments[^1]); await Task.Delay(Timeout.Infinite, token); return new(0, "", ""); }
    }
    private sealed class CallbackRunner(Func<string, IReadOnlyList<string>, Action<string>?, ProcessResult> callback) : IProcessRunner
    {
        public Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> arguments, Action<string>? onLine, CancellationToken token) => Task.FromResult(callback(executable, arguments, onLine));
    }
    private sealed class PlaylistRunner : IProcessRunner
    {
        public async Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> arguments, Action<string>? onLine, CancellationToken token)
        {
            if (arguments.Contains("--flat-playlist")) return new(0, "{\"entries\":[{\"id\":\"BaW_jenozKc\",\"title\":\"One\"},{\"id\":\"BaW_jenozKc\"},{\"id\":\"YE7VzlLtp-4\",\"title\":\"Two\"}]}", "");
            await Task.Delay(Timeout.Infinite, token); return new(0, "", "");
        }
    }
}
