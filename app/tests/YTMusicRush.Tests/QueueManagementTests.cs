using Xunit;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

public sealed class QueueManagementTests
{
    private static readonly ToolPaths Tools = new("download", "convert", "probe", "runtime");
    private static DownloadJob Job(string destination, JobStatus status, int i) => new() { Url = "https://www.youtube.com/watch?v=" + i.ToString("D11"), Destination = destination, Status = status, Title = "Música " + i };
    private sealed class Blocking : IProcessRunner
    {
        public async Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> arguments, Action<string>? line, CancellationToken token) { await Task.Delay(Timeout.Infinite, token); return new(0, "", ""); }
    }
    private static async Task Until(Func<bool> condition) { for (var i = 0; i < 200 && !condition(); i++) await Task.Delay(10, TestContext.Current.CancellationToken); Assert.True(condition()); }
    [Fact]
    public async Task BulkPauseAndResumeTouchOnlySelectedEligibleIdsAndKeepOrder()
    {
        using var temp = new TempDirectory(); var jobs = Enumerable.Range(0, 5).Select(i => Job(temp.Path, JobStatus.Paused, i)).ToArray();
        await using var queue = new DownloadQueue(Tools, new() { MaxConcurrentDownloads = 1 }, jobs, new Blocking());
        var selected = new[] { jobs[0].Id, jobs[2].Id, jobs[2].Id };
        Assert.Equal(new QueueActionResult(2, 0), queue.ControlMany(selected, "resume"));
        Assert.Equal(JobStatus.Queued, queue.Snapshot[2].Status); Assert.Equal(JobStatus.Paused, queue.Snapshot[1].Status);
        Assert.Equal(new QueueActionResult(2, 0), queue.ControlMany(selected, "pause"));
        await Until(() => queue.RunningCount == 0);
        Assert.All(queue.Snapshot, j => Assert.Equal(JobStatus.Paused, j.Status));
        Assert.Equal(jobs.Select(j => j.Id), queue.Snapshot.Select(j => j.Id));
    }
    [Fact]
    public async Task RetrySkipsDuplicateSourceAndHonorsPendingCapacity()
    {
        using var temp = new TempDirectory(); var jobs = Enumerable.Range(0, 100).Select(i => Job(temp.Path, JobStatus.Paused, i)).ToList();
        var failed = Job(temp.Path, JobStatus.Error, 200); jobs.Add(failed);
        await using var queue = new DownloadQueue(Tools, new(), jobs, new Blocking());
        Assert.Equal(new QueueActionResult(0, 1), queue.ControlMany([failed.Id], "retry"));
        queue.Remove([jobs[0].Id]); Assert.Equal(new QueueActionResult(1, 0), queue.ControlMany([failed.Id], "retry"));
        await using var duplicates = new DownloadQueue(Tools, new(), [Job(temp.Path, JobStatus.Error, 1), Job(temp.Path, JobStatus.Error, 1)], new Blocking());
        var result = duplicates.ControlMany(duplicates.Snapshot.Select(j => j.Id), "retry"); Assert.Equal(new QueueActionResult(1, 1), result);
    }
    [Fact]
    public async Task ClearCanBeUndoneWithoutDeletingFilesOrLosingNewJobs()
    {
        using var temp = new TempDirectory(); var jobs = new[] { Job(temp.Path, JobStatus.Paused, 1), Job(temp.Path, JobStatus.Completed, 2), Job(temp.Path, JobStatus.Error, 3), Job(temp.Path, JobStatus.Completed, 4) };
        var mp3 = Path.Combine(temp.Path, "preservado.mp3"); await File.WriteAllTextAsync(mp3, "user file", TestContext.Current.CancellationToken); jobs[1].FilePath = mp3;
        await using var queue = new DownloadQueue(Tools, new() { Destination = temp.Path }, jobs, new Blocking());
        var removed = queue.ClearFinished(); Assert.Equal(2, removed.Count); Assert.Equal(new[] { jobs[0].Id, jobs[2].Id }, queue.Snapshot.Select(j => j.Id));
        await queue.EnqueueAsync("https://youtu.be/00000000005", token: TestContext.Current.CancellationToken);
        Assert.Equal(2, queue.RestoreFinished(removed)); Assert.Equal(0, queue.RestoreFinished(removed));
        Assert.Equal(jobs.Select(j => j.Id), queue.Snapshot.Take(4).Select(j => j.Id)); Assert.Equal(5, queue.Snapshot.Count);
        Assert.Equal("user file", await File.ReadAllTextAsync(mp3, TestContext.Current.CancellationToken));
        var store = new LibraryStore(Path.Combine(temp.Path, "profile")); await store.SaveAsync(new() { Jobs = queue.Snapshot.ToList() }, TestContext.Current.CancellationToken);
        Assert.Equal(5, (await store.LoadAsync(TestContext.Current.CancellationToken)).Jobs.Count);
    }
    [Fact]
    public async Task RemovingAnIndividualRecordPreservesFilesAndCanBeUndoneInPlace()
    {
        using var temp = new TempDirectory();
        var jobs = new[] { Job(temp.Path, JobStatus.Completed, 1), Job(temp.Path, JobStatus.Error, 2), Job(temp.Path, JobStatus.Cancelled, 3), Job(temp.Path, JobStatus.Paused, 4) };
        jobs[0].FilePath = Path.Combine(temp.Path, "música.mp3");
        await File.WriteAllTextAsync(jobs[0].FilePath!, "audio", TestContext.Current.CancellationToken);
        await using var queue = new DownloadQueue(Tools, new(), jobs, new Blocking());
        Assert.Empty(queue.RemoveRecord(jobs[3].Id));
        foreach (var job in jobs.Take(3))
        {
            var removed = queue.RemoveRecord(job.Id);
            Assert.Equal(job.Id, Assert.Single(removed).Job.Id);
            Assert.Equal(jobs.Where(j => j.Id != job.Id).Select(j => j.Id), queue.Snapshot.Select(j => j.Id));
            Assert.Equal(1, queue.RestoreFinished(removed));
            Assert.Equal(jobs.Select(j => j.Id), queue.Snapshot.Select(j => j.Id));
        }
        Assert.True(File.Exists(jobs[0].FilePath));
    }

    [Fact]
    public async Task RemovingRunningJobPreservesPartialAndSuppressesLateCallbacks()
    {
        using var temp = new TempDirectory(); var job = Job(temp.Path, JobStatus.Paused, 1); var runner = new LateCallback();
        var partial = Path.Combine(temp.Path, ".ytmusicrush", job.Id, "source.part"); Directory.CreateDirectory(Path.GetDirectoryName(partial)!); await File.WriteAllTextAsync(partial, "partial", TestContext.Current.CancellationToken);
        await using var queue = new DownloadQueue(Tools, new(), [job], runner); var notices = 0; queue.Completed += _ => notices++; queue.Failed += _ => notices++;
        queue.Control(job.Id, "resume"); await Until(() => runner.Started);
        Assert.Equal(1, queue.Remove([job.Id])); await Until(() => queue.RunningCount == 0);
        Assert.Empty(queue.Snapshot); Assert.True(File.Exists(partial)); Assert.Equal(0, notices);
    }
    private sealed class LateCallback : IProcessRunner
    {
        public volatile bool Started;
        public async Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> arguments, Action<string>? line, CancellationToken token)
        {
            Started = true;
            try { await Task.Delay(Timeout.Infinite, token); }
            catch (OperationCanceledException) { line?.Invoke("__PROGRESS__{\"status\":\"downloading\",\"downloaded\":50,\"total\":100}"); }
            return new(1, "", "network failed after cancellation");
        }
    }
    [Fact]
    public void ResultNotificationsAggregateAndResetIndependently()
    {
        var batch = new DownloadNoticeBatch(); Assert.Null(batch.Take()); batch.Add(false); batch.Add(false); batch.Add(true);
        var notice = batch.Take()!; Assert.Equal(2, notice.Completed); Assert.Equal(1, notice.Failed); Assert.True(notice.HasFailures); Assert.Contains("tentar novamente", notice.Message);
        Assert.Null(batch.Take()); batch.Add(false); Assert.False(batch.Take()!.HasFailures);
    }
}
