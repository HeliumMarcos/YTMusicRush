using System.Text.Json;
using Xunit;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

public sealed class AudioQualityTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public void NewAndLegacySettingsDefaultToBestQualityButOldJobsKeepTheirMode()
    {
        Assert.True(new AppSettings().BestQuality);
        Assert.True(new AppSettings().AutoPaste);
        var legacy = JsonSerializer.Deserialize<AppSettings>("{\"quality\":192}", LibraryStore.JsonOptions)!;
        Assert.True(legacy.BestQuality);
        Assert.True(legacy.AutoPaste);
        Assert.Equal(2, legacy.MaxConcurrentDownloads);
        Assert.False(new DownloadJob().BestQuality);
    }

    [Theory]
    [InlineData(true, "0")] [InlineData(false, "256K")]
    public async Task BestSourceAndEncodingModeAreIndependent(bool best, string expected)
    {
        using var temp = new TempDirectory();
        await using var queue = new DownloadQueue(new("yt-dlp", "ffmpeg", "ffprobe", "node"), new());
        var args = queue.BuildArguments(new() { Url = "https://www.youtube.com/watch?v=MgY01n03QLU", Destination = temp.Path, BestQuality = best, Quality = 256 }, temp.Path);
        Assert.Equal("bestaudio/best", args[args.ToList().IndexOf("--format") + 1]);
        Assert.Equal(expected, args[args.ToList().IndexOf("--audio-quality") + 1]);
        var output = args[args.ToList().IndexOf("--output") + 1];
        Assert.Equal(best, output.Contains("[VBR]"));
        Assert.DoesNotContain("-ar", args);
    }

    [Fact]
    public async Task ModeAndSourceMetadataSurviveQueueSnapshotAndRestart()
    {
        using var temp = new TempDirectory();
        var original = new DownloadJob { Url = "https://youtu.be/MgY01n03QLU", Destination = temp.Path, BestQuality = true, SourceCodec = "opus", SourceBitrate = 136.4, SourceSampleRate = 48000, Status = JobStatus.Paused };
        var clone = original.Copy(); var target = new DownloadJob(); target.Apply(clone);
        Assert.True(target.BestQuality); Assert.True(target.HasSourceAudio); Assert.Contains("48 kHz", target.SourceAudioText); Assert.Contains("VBR", target.Details);
        var store = new LibraryStore(Path.Combine(temp.Path, "profile"));
        await store.SaveAsync(new() { Settings = new() { BestQuality = false, Quality = 256, AutoPaste = false }, Jobs = [original] }, Token);
        var reopened = await store.LoadAsync(Token);
        Assert.False(reopened.Settings.BestQuality); Assert.Equal(256, reopened.Settings.Quality);
        Assert.False(reopened.Settings.AutoPaste);
        var job = Assert.Single(reopened.Jobs); Assert.True(job.BestQuality); Assert.Equal(136.4, job.SourceBitrate); Assert.Equal(48000, job.SourceSampleRate);
    }
}
