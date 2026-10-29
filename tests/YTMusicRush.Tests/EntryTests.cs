using System.Text.Json;
using Xunit;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

public sealed class EntryTests
{
    private static readonly ToolPaths Tools = new("download", "convert", "probe", "node");
    private static string Url(int i) => "https://www.youtube.com/watch?v=" + i.ToString("D11");
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 10, 30, 2, 59, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
        public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(-3), "test", "test");
    }
    private sealed class Blocking : IProcessRunner
    {
        public async Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> args, Action<string>? line, CancellationToken token) { await Task.Delay(Timeout.Infinite, token); return new(0, "", ""); }
    }
    private sealed class Reply(string json) : IProcessRunner
    {
        public IReadOnlyList<string>? Args;
        public Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> args, Action<string>? line, CancellationToken token) { Args = args; return Task.FromResult(new ProcessResult(0, json, "")); }
    }
    [Fact]
    public async Task DailyDestinationIsFixedForBatchAndSurvivesMidnightSettingsAndRestart()
    {
        using var temp = new TempDirectory(); var clock = new Clock();
        await using var queue = new DownloadQueue(Tools, new() { Destination = temp.Path }, runner: new Blocking(), timeProvider: clock);
        IEnumerable<MediaEntry> AcrossMidnight() { yield return new(Url(1), "One"); clock.Now += TimeSpan.FromMinutes(2); yield return new(Url(2), "Two"); }
        queue.EnqueueEntries(AcrossMidnight()); var destination = Path.Combine(temp.Path, "2026-10-29"); Assert.All(queue.Snapshot, j => Assert.Equal(destination, j.Destination));
        queue.ControlMany(queue.Snapshot.Select(j => j.Id), "pause"); queue.Settings = new() { Destination = Path.Combine(temp.Path, "other") };
        var store = new LibraryStore(Path.Combine(temp.Path, "profile")); await store.SaveAsync(new() { Jobs = queue.Snapshot.ToList() }, TestContext.Current.CancellationToken);
        var restored = await store.LoadAsync(TestContext.Current.CancellationToken); Assert.All(restored.Jobs, j => Assert.Equal(destination, j.Destination));
        Assert.Equal(1, queue.EnqueueEntries([new(Url(3), "Three")]).Added); Assert.Equal(Path.Combine(temp.Path, "other", "2026-10-30"), queue.Snapshot[^1].Destination);
    }
    [Theory]
    [InlineData("../CON: * Test?  ")] [InlineData("...")] [InlineData("NUL")] [InlineData("Música / relaxar 🚀")]
    public void PlaylistFolderIsSafeAndDifferentIdsNeverMix(string name)
    {
        using var temp = new TempDirectory(); var day = new DateTimeOffset(2026, 10, 29, 12, 0, 0, TimeSpan.Zero);
        var first = DownloadOrganization.Destination(temp.Path, day, "PL111111111111", name); var second = DownloadOrganization.Destination(temp.Path, day, "PL222222222222", name);
        Assert.NotEqual(first, second); Assert.Equal(Path.Combine(temp.Path, "2026-10-29"), Path.GetDirectoryName(first)); Assert.DoesNotContain("..\\", first);
        Assert.DoesNotContain(Path.GetFileName(first), c => "<>:\"/\\|?*".Contains(c));
        Assert.Equal(first, DownloadOrganization.Destination(temp.Path, day, "PL111111111111", name));
    }
    [Fact]
    public async Task LegacyJobsKeepOriginalFolderAndOutputNaming()
    {
        using var temp = new TempDirectory(); var old = new DownloadJob { Url = Url(1), Destination = temp.Path, Status = JobStatus.Paused };
        await using var queue = new DownloadQueue(Tools, new(), [old], new Blocking()); Assert.Equal(temp.Path, queue.Snapshot[0].Destination); Assert.Null(queue.Snapshot[0].RootDestination);
        var args = queue.BuildArguments(old, temp.Path); Assert.DoesNotContain("[192k]", args[args.ToList().IndexOf("--output") + 1]);
        var current = old.Copy(); current.OutputVersion = 1; Assert.Contains("[192k]", queue.BuildArguments(current, temp.Path)[args.ToList().IndexOf("--output") + 1]);
    }
    [Fact]
    public void BatchCountsInvalidPlaylistsOverflowAndKeepsDuplicatesForAccurateReporting()
    {
        var lines = Enumerable.Range(0, 101).Select(Url).Concat(["invalid", "https://www.youtube.com/playlist?list=PL111111111111"]);
        var result = LinkBatch.Parse(string.Join("\r\n", lines)); Assert.Equal(100, result.Entries.Count); Assert.Equal(1, result.Overflow); Assert.Equal(1, result.Invalid); Assert.Equal(1, result.Playlists);
        Assert.Equal(2, LinkBatch.Parse(Url(1) + "\n" + Url(1)).Entries.Count);
    }
    [Fact]
    public async Task PlaylistAnalysisKeepsUnavailableTracksAndLimitsMetadataWithoutDownloading()
    {
        var json = JsonSerializer.Serialize(new { title = "Playlist <Teste>", playlist_count = 500, entries = new object?[] { new { id = "00000000001", title = "One", duration = 65 }, null, new { id = "00000000003", title = "[Private video]" } } });
        var runner = new Reply(json); var selection = await new MediaCatalog(Tools, runner).InspectAsync(YouTubeLink.Parse("https://youtube.com/playlist?list=PL111111111111")!, true, TestContext.Current.CancellationToken);
        Assert.Equal(3, selection.Entries.Count); Assert.True(selection.Entries[0].Available); Assert.False(selection.Entries[1].Available); Assert.False(selection.Entries[2].Available); Assert.True(selection.IsTruncated);
        Assert.Contains("--skip-download", runner.Args!); Assert.Contains("--flat-playlist", runner.Args!); Assert.Contains("1:101", runner.Args!);
    }
    [Fact]
    public async Task MixKeepsItsSeedForPlaylistAnalysisAndVideoChoiceUsesOnlyTheCurrentVideo()
    {
        var link = YouTubeLink.Parse("https://www.youtube.com/watch?v=pFspg6nkuRk&list=RDGMEMFDHdtbQF5jLxlUZMleBN_w&index=2")!;
        var runner = new Reply("{\"entries\":[],\"title\":\"Mix\"}");
        await new MediaCatalog(Tools, runner).InspectAsync(link, true, TestContext.Current.CancellationToken);
        Assert.Equal("https://www.youtube.com/watch?v=pFspg6nkuRk&list=RDGMEMFDHdtbQF5jLxlUZMleBN_w", runner.Args![^1]);
        Assert.Contains("--yes-playlist", runner.Args); Assert.Contains("--skip-download", runner.Args); Assert.Contains("1:101", runner.Args);
        var video = new Reply("{\"id\":\"pFspg6nkuRk\",\"title\":\"Vídeo\"}");
        await new MediaCatalog(Tools, video).InspectAsync(link, false, TestContext.Current.CancellationToken);
        Assert.Equal("https://www.youtube.com/watch?v=pFspg6nkuRk", video.Args![^1]); Assert.Contains("--no-playlist", video.Args); Assert.DoesNotContain("--yes-playlist", video.Args);
    }
    [Fact]
    public async Task PreviewRejectsUntrustedThumbnailAndReportsTimeoutCancellation()
    {
        var runner = new Reply("{\"id\":\"00000000001\",\"title\":\"One\",\"thumbnail\":\"https://evil.example/a.png\"}");
        var selection = await new MediaCatalog(Tools, runner).InspectAsync(YouTubeLink.Parse(Url(1))!, false, TestContext.Current.CancellationToken);
        Assert.Null(selection.Entries[0].Thumbnail); Assert.Contains("--no-playlist", runner.Args!);
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new MediaCatalog(Tools, new Blocking()).InspectAsync(YouTubeLink.Parse(Url(1))!, false, cancelled.Token));
    }
    [Fact]
    public async Task LibraryIndexSurvivesHistoryLimitClearAndHistoryOffAndMissingFilesMayBeDownloadedAgain()
    {
        using var temp = new TempDirectory(); var file = Path.Combine(temp.Path, "existing.mp3"); await File.WriteAllTextAsync(file, "audio", TestContext.Current.CancellationToken);
        var media = new LibraryMedia(Url(1), temp.Path, null, true, 192, file); var profile = Path.Combine(temp.Path, "profile"); var store = new LibraryStore(profile);
        await store.SaveAsync(new() { Settings = new() { History = false }, Media = [media] }, TestContext.Current.CancellationToken);
        var loaded = await store.LoadAsync(TestContext.Current.CancellationToken); Assert.Single(loaded.Media); Assert.Empty(loaded.Jobs);
        await using var queue = new DownloadQueue(Tools, new() { Destination = temp.Path }, runner: new Blocking(), media: loaded.Media);
        var duplicate = queue.EnqueueEntries([new(Url(1), "One"), new(Url(2), "Two"), new(Url(2), "Two again"), new("", "Private", Available: false), new("invalid", "Invalid")]);
        Assert.Equal(new EnqueueResult(1, 1, 0, 1, 1, 1), duplicate); Assert.Single(queue.Snapshot);
        File.Move(file, Path.Combine(temp.Path, "moved.mp3")); Assert.Equal(1, queue.EnqueueEntries([new(Url(1), "One")]).Added);
    }
    [Fact]
    public async Task LibraryAllowsIndependentPlaylistCopiesAndDifferentQualityWithoutOverwriting()
    {
        using var temp = new TempDirectory(); var file = Path.Combine(temp.Path, "existing.mp3"); await File.WriteAllTextAsync(file, "audio", TestContext.Current.CancellationToken);
        var media = new LibraryMedia(Url(1), temp.Path, "PL111111111111", true, 192, file);
        await using var queue = new DownloadQueue(Tools, new() { Destination = temp.Path }, runner: new Blocking(), media: [media]);
        Assert.Equal(1, queue.EnqueueEntries([new(Url(1), "One")], playlistId: "PL222222222222", playlistTitle: "Mesma lista").Added);
        queue.Remove(queue.Snapshot.Select(j => j.Id));
        Assert.Equal(1, queue.EnqueueEntries([new(Url(1), "One")], new() { Destination = temp.Path, BestQuality = false, Quality = 256 }, "PL111111111111", "Mesma lista").Added);
        Assert.Equal("audio", await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken));
    }
    [Fact]
    public async Task OverlappingPlaylistsHaveSeparateDestinationsEvenWhileBothArePending()
    {
        using var temp = new TempDirectory(); await using var queue = new DownloadQueue(Tools, new() { Destination = temp.Path }, runner: new Blocking());
        Assert.Equal(1, queue.EnqueueEntries([new(Url(1), "One")], playlistId: "PL111111111111", playlistTitle: "Lista").Added);
        Assert.Equal(1, queue.EnqueueEntries([new(Url(1), "One")], playlistId: "PL222222222222", playlistTitle: "Lista").Added);
        Assert.NotEqual(queue.Snapshot[0].Destination, queue.Snapshot[1].Destination);
    }
    [Fact]
    public void SettingsCopiesProfilesDeeplyAndDropsInvalidRoots()
    {
        var settings = new AppSettings { Profiles = [new() { Destination = AppSettings.DefaultDestination, Name = "A" }, new() { Destination = "relative", Name = "Bad" }] }; settings.Normalize(); Assert.Single(settings.Profiles);
        var copy = settings.Copy(); copy.Profiles[0].Name = "B"; Assert.Equal("A", settings.Profiles[0].Name);
    }
}
