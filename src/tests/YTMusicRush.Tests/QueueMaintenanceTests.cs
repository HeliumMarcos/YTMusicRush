using Xunit;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

public sealed class QueueMaintenanceTests
{
    private sealed class Failing(string error) : IProcessRunner
    {
        public Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> arguments, Action<string>? onLine, CancellationToken token) => Task.FromResult(new ProcessResult(1, "", error));
    }
    [Theory]
    [InlineData("Network timed out", DownloadFailureKind.Network)]
    [InlineData("No space left on device", DownloadFailureKind.DiskFull)]
    [InlineData("Sign in to confirm you're not a bot", DownloadFailureKind.Authentication)]
    [InlineData("Sign in to confirm your age", DownloadFailureKind.AgeRestricted)]
    public async Task FailedJobsKeepActionableCategoryAndRedactedDiagnosticAfterRestart(string error, DownloadFailureKind kind)
    {
        using var temp = new TempDirectory(); await using var queue = new DownloadQueue(new("a", "b", "c", "d"), new() { Destination = temp.Path }, runner: new Failing(error + " https://example.com/media?secret=1"));
        await queue.EnqueueAsync(Url(1), token: TestContext.Current.CancellationToken); await Until(() => queue.Snapshot[0].Status == JobStatus.Error);
        var job = Assert.Single(queue.Snapshot); Assert.Equal(kind, job.FailureKind); Assert.DoesNotContain("secret", job.Diagnostic!);
        var store = new LibraryStore(Path.Combine(temp.Path, "profile")); await store.SaveAsync(new() { Jobs = [job] }, TestContext.Current.CancellationToken);
        var saved = Assert.Single((await store.LoadAsync(TestContext.Current.CancellationToken)).Jobs); Assert.Equal(kind, saved.FailureKind); Assert.Equal(job.Diagnostic, saved.Diagnostic);
    }
    private sealed class Blocking : IProcessRunner
    {
        public async Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> arguments, Action<string>? onLine, CancellationToken token) { await Task.Delay(Timeout.Infinite, token); return new(0, "", ""); }
    }
    private static async Task Until(Func<bool> condition) { for (var i = 0; i < 200 && !condition(); i++) await Task.Delay(10, TestContext.Current.CancellationToken); Assert.True(condition()); }
    private static string Url(int index) => "https://youtu.be/" + index.ToString("D11");
    [Fact]
    public async Task IncreasingLimitStartsWaitingJobsAndDecreasingDoesNotInterruptActiveJobs()
    {
        using var temp = new TempDirectory(); await using var queue = new DownloadQueue(new("a", "b", "c", "d"), new() { Destination = temp.Path, MaxConcurrentDownloads = 1 }, runner: new Blocking());
        for (var i = 0; i < 4; i++) await queue.EnqueueAsync(Url(i), token: TestContext.Current.CancellationToken);
        Assert.Equal(1, queue.RunningCount);
        queue.Settings = new() { Destination = temp.Path, MaxConcurrentDownloads = 3 }; Assert.Equal(3, queue.RunningCount);
        queue.Settings = new() { Destination = temp.Path, MaxConcurrentDownloads = 1 }; Assert.Equal(3, queue.RunningCount);
        var ids = queue.Snapshot.Select(j => j.Id).ToArray();
        queue.Control(ids[0], "cancel"); await Until(() => queue.RunningCount == 2); Assert.Equal(JobStatus.Queued, queue.Snapshot[3].Status);
        queue.Control(ids[1], "cancel"); await Until(() => queue.RunningCount == 1); Assert.Equal(JobStatus.Queued, queue.Snapshot[3].Status);
        queue.Control(ids[2], "cancel"); await Until(() => queue.Snapshot[3].Status == JobStatus.Preparing); Assert.Equal(1, queue.RunningCount);
    }
    [Fact]
    public async Task MaintenanceExcludesRunningJobsNewRequestsAndResuming()
    {
        using var temp = new TempDirectory(); await using var queue = new DownloadQueue(new("a", "b", "c", "d"), new() { Destination = temp.Path }, runner: new Blocking());
        await queue.EnqueueAsync(Url(1), token: TestContext.Current.CancellationToken); Assert.Throws<InvalidOperationException>(() => queue.BeginMaintenance());
        queue.Control(queue.Snapshot[0].Id, "pause"); await Until(() => queue.RunningCount == 0);
        using (queue.BeginMaintenance())
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => queue.EnqueueAsync(Url(2), token: TestContext.Current.CancellationToken));
            Assert.Throws<InvalidOperationException>(() => queue.Control(queue.Snapshot[0].Id, "resume"));
        }
        queue.Control(queue.Snapshot[0].Id, "resume"); Assert.Equal(1, queue.RunningCount);
    }
    [Fact]
    public async Task FullQueueIsDistinguishedFromDuplicateEvenWhenAtCapacity()
    {
        using var temp = new TempDirectory(); var jobs = Enumerable.Range(0, 100).Select(i => new DownloadJob { Url = "https://www.youtube.com/watch?v=" + i.ToString("D11"), Destination = temp.Path, Status = JobStatus.Paused });
        await using var queue = new DownloadQueue(new("a", "b", "c", "d"), new() { Destination = temp.Path, BestQuality = false }, jobs, new Blocking());
        var full = await queue.EnqueueDetailedAsync(Url(100), token: TestContext.Current.CancellationToken); Assert.Equal(1, full.Full); Assert.Equal(0, full.Duplicates); Assert.Contains("cheia", full.Message);
        var duplicate = await queue.EnqueueDetailedAsync(Url(1), token: TestContext.Current.CancellationToken); Assert.Equal(1, duplicate.Duplicates); Assert.Equal(0, duplicate.Full); Assert.Contains("já está", duplicate.Message);
    }
}
