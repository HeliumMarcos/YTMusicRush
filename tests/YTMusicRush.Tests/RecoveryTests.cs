using System.Text.Json;
using Xunit;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

public sealed class RecoveryTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private static DownloadJob Job(string directory, JobStatus status) => new() { Url = "https://youtu.be/jNQXAC9IVRw", Destination = directory, Status = status };

    [Theory]
    [InlineData(true)] [InlineData(false)]
    public async Task RetentionNeverDropsPendingTasksOrFailures(bool history)
    {
        using var temp = new TempDirectory();
        var pending = Job(temp.Path, JobStatus.Paused); var failed = Job(temp.Path, JobStatus.Error);
        var jobs = new List<DownloadJob> { pending, failed };
        jobs.AddRange(Enumerable.Range(0, 150).Select(_ => Job(temp.Path, JobStatus.Completed)));
        var store = new LibraryStore(temp.Path);
        await store.SaveAsync(new() { Settings = new() { History = history }, Jobs = jobs }, Token);
        var reopened = await store.LoadAsync(Token);
        Assert.Contains(reopened.Jobs, job => job.Id == pending.Id);
        Assert.Contains(reopened.Jobs, job => job.Id == failed.Id);
        Assert.Equal(history ? 100 : 0, reopened.Jobs.Count(job => job.IsCompleted));
        using var json = JsonDocument.Parse(await File.ReadAllTextAsync(store.FilePath, Token));
        Assert.Equal(3, json.RootElement.GetProperty("version").GetInt32());
        Assert.Equal(2, json.RootElement.GetProperty("pendingJobs").GetArrayLength());
        Assert.False(json.RootElement.TryGetProperty("jobs", out _));
    }

    [Fact]
    public async Task ReadsOldProfileWithHistoryOffAndRestoresInterruptedQueuePaused()
    {
        using var temp = new TempDirectory();
        var jobs = new[] { Job(temp.Path, JobStatus.Downloading), Job(temp.Path, JobStatus.Error), Job(temp.Path, JobStatus.Completed) };
        jobs[0].Progress = 42;
        var original = JsonSerializer.Serialize(new { version = 2, settings = new AppSettings { History = false }, jobs }, LibraryStore.JsonOptions);
        await File.WriteAllTextAsync(Path.Combine(temp.Path, "library.json"), original, Token);
        var store = new LibraryStore(temp.Path); var state = await store.LoadAsync(Token);
        Assert.Equal(2, state.Jobs.Count); Assert.Equal(JobStatus.Paused, state.Jobs[0].Status);
        Assert.Equal(42, state.Jobs[0].Progress); Assert.Equal(1, store.RecoveredCount);
        await store.SaveAsync(state, Token);
        Assert.Equal(state.Jobs.Select(job => job.Id), (await store.LoadAsync(Token)).Jobs.Select(job => job.Id));
    }

    [Fact]
    public async Task SeparateCollectionsPreserveVisualOrderAndTerminalRetention()
    {
        using var temp = new TempDirectory(); var store = new LibraryStore(temp.Path);
        var jobs = new[] { Job(temp.Path, JobStatus.Error), Job(temp.Path, JobStatus.Completed), Job(temp.Path, JobStatus.Paused), Job(temp.Path, JobStatus.Cancelled) };
        await store.SaveAsync(new() { Jobs = jobs.ToList() }, Token);
        var reopened = await store.LoadAsync(Token);
        Assert.Equal(jobs.Select(job => job.Id), reopened.Jobs.Select(job => job.Id));
        reopened.Settings.History = false; await store.SaveAsync(reopened, Token);
        Assert.Equal(new[] { jobs[0].Id, jobs[2].Id }, (await store.LoadAsync(Token)).Jobs.Select(job => job.Id));
    }

    [Fact]
    public void ThumbnailChangeNotifiesBindingOnce()
    {
        var job = new DownloadJob(); var notifications = new List<string?>();
        job.PropertyChanged += (_, args) => notifications.Add(args.PropertyName);
        var update = new DownloadJob { Thumbnail = "https://i.ytimg.com/vi/jNQXAC9IVRw/hqdefault.jpg" };
        job.Apply(update); job.Apply(update);
        Assert.Single(notifications, name => name == nameof(DownloadJob.Thumbnail));
    }

    [Theory]
    [InlineData(59, "0:59")] [InlineData(3900, "1:05:00")] [InlineData(90061, "25:01:01")]
    public void DurationIncludesTotalHours(double seconds, string expected) => Assert.EndsWith(expected, new DownloadJob { Duration = seconds }.Details);

    [Fact]
    public void AgeRestrictionTakesPrecedenceOverSignIn() => Assert.Contains("confirmação de idade", DownloadErrors.Friendly("Sign in to confirm your age. This video may be inappropriate for some users."));

    [Fact]
    public async Task ClearingCompletedPreservesFailuresAndPending()
    {
        using var temp = new TempDirectory();
        var jobs = new[] { Job(temp.Path, JobStatus.Paused), Job(temp.Path, JobStatus.Error), Job(temp.Path, JobStatus.Completed), Job(temp.Path, JobStatus.Cancelled) };
        await using var queue = new DownloadQueue(new("unused", "unused", "unused", "unused"), new(), jobs);
        queue.ClearFinished();
        Assert.DoesNotContain(queue.Snapshot, job => job.IsCompleted);
        Assert.Equal(new[] { jobs[0].Id, jobs[1].Id, jobs[3].Id }, queue.Snapshot.Select(job => job.Id));
    }
}
