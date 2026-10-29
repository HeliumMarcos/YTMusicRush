using System.Text.Json;
using YTMusicRush.Core;
using Xunit;

namespace YTMusicRush.Tests;

public sealed class CoreTests
{
    [Theory]
    [InlineData("https://youtube.com/watch?v=BaW_jenozKc&t=42")]
    [InlineData("https://m.youtube.com/watch?v=BaW_jenozKc")]
    [InlineData("https://youtu.be/BaW_jenozKc?si=abc")]
    [InlineData("https://youtube.com/shorts/BaW_jenozKc")]
    [InlineData("https://youtube.com/live/BaW_jenozKc")]
    [InlineData("https://youtube.com/embed/BaW_jenozKc")]
    [InlineData("https://music.youtube.com/watch?v=BaW_jenozKc")]
    public void NormalizesVideoLinks(string url) => Assert.Equal("https://www.youtube.com/watch?v=BaW_jenozKc", YouTubeLink.Parse(url)?.VideoUrl);
    [Theory]
    [InlineData("https://youtube.com.evil.com/watch?v=BaW_jenozKc")]
    [InlineData("file:///watch?v=BaW_jenozKc")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://evil@youtube.com/watch?v=BaW_jenozKc")]
    [InlineData("https://youtube.com:8888/watch?v=BaW_jenozKc")]
    [InlineData("--exec cmd")]
    [InlineData("https://youtu.be/abc")]
    public void RejectsUnsafeLinks(string url) => Assert.Null(YouTubeLink.Parse(url));
    [Theory]
    [InlineData("PL1234567890abc")]
    [InlineData("RDGMEMFDHdtbQF5jLxlUZMleBN_w")]
    public void PlaylistPreservesCurrentTrack(string list)
    {
        var parsed = YouTubeLink.Parse($"https://youtube.com/watch?v=BaW_jenozKc&list={list}&index=2&t=10")!;
        Assert.True(parsed.IsPlaylist); Assert.NotNull(parsed.VideoUrl);
        Assert.Equal($"https://www.youtube.com/watch?v=BaW_jenozKc&list={list}", parsed.Url);
        Assert.Equal(parsed, YouTubeLink.Parse(parsed.Url));
        Assert.Null(YouTubeLink.Parse("https://youtube.com/playlist?list=PL1234567890abc")!.VideoUrl);
    }
    [Fact]
    public void SettingsNormalizeInvalidValues()
    {
        var settings = new AppSettings { Quality = 999, Destination = "relative/path", Theme = "wrong" }; settings.Normalize();
        Assert.Equal(192, settings.Quality); Assert.Equal("dark", settings.Theme); Assert.True(Path.IsPathFullyQualified(settings.Destination));
        settings.MaxConcurrentDownloads = 99; settings.Normalize(); Assert.Equal(2, settings.MaxConcurrentDownloads);
        settings.MaxConcurrentDownloads = 8; settings.Normalize(); Assert.Equal(8, settings.MaxConcurrentDownloads);
    }
    [Fact]
    public async Task LegacyHistoryImportsOnceAndKeepsOriginalUntouched()
    {
        using var temp = new TempDirectory();
        var legacy = Path.Combine(temp.Path, "legacy"); Directory.CreateDirectory(legacy);
        var id = Guid.NewGuid().ToString();
        var original = JsonSerializer.Serialize(new { version = 1, settings = new { quality = 256, destination = temp.Path, autoPaste = true, notifications = true, history = true, theme = "light" }, jobs = new[] { new { id, url = "https://youtu.be/BaW_jenozKc", destination = temp.Path, status = "downloading", progress = 42, title = "Música existente" } } });
        await File.WriteAllTextAsync(Path.Combine(legacy, "library.json"), original, TestContext.Current.CancellationToken);
        var store = new LibraryStore(Path.Combine(temp.Path, "new"), legacy); var state = await store.LoadAsync(TestContext.Current.CancellationToken);
        Assert.True(store.ImportedThisLoad); Assert.Equal(256, state.Settings.Quality); Assert.True(state.Settings.AutoPaste);
        Assert.Equal(JobStatus.Paused, Assert.Single(state.Jobs).Status); Assert.Equal(42, state.Jobs[0].Progress);
        Assert.Equal(original, await File.ReadAllTextAsync(Path.Combine(legacy, "library.json"), TestContext.Current.CancellationToken));
        var reopened = new LibraryStore(Path.Combine(temp.Path, "new"), legacy); await reopened.LoadAsync(TestContext.Current.CancellationToken); Assert.False(reopened.ImportedThisLoad);
    }
    [Fact]
    public async Task TurningOffHistoryRemovesOnlyStoredRecords()
    {
        using var temp = new TempDirectory(); var music = Path.Combine(temp.Path, "music.mp3"); await File.WriteAllTextAsync(music, "keep", TestContext.Current.CancellationToken);
        var state = new LibraryState { Settings = new() { History = false }, Jobs = [new() { Id = Guid.NewGuid().ToString(), Url = "https://youtu.be/BaW_jenozKc", Destination = temp.Path, Status = JobStatus.Completed, FilePath = music }] };
        var store = new LibraryStore(Path.Combine(temp.Path, "profile")); await store.SaveAsync(state, TestContext.Current.CancellationToken);
        Assert.Empty((await store.LoadAsync(TestContext.Current.CancellationToken)).Jobs); Assert.True(File.Exists(music));
    }
    [Fact]
    public void OutputMustStayInDestinationAndBeMp3()
    {
        using var temp = new TempDirectory();
        Assert.True(DownloadQueue.IsSafeOutput(temp.Path, Path.Combine(temp.Path, "music.mp3")));
        Assert.False(DownloadQueue.IsSafeOutput(temp.Path, Path.GetFullPath(Path.Combine(temp.Path, "..", "elsewhere.mp3"))));
        Assert.False(DownloadQueue.IsSafeOutput(temp.Path, Path.Combine(temp.Path, "music.exe")));
    }
    [Theory]
    [InlineData("HTTP Error 403: Forbidden", "recusou a conexão")]
    [InlineData("HTTP Error 429: Too Many Requests", "limitou as tentativas")]
    [InlineData("Sign in to confirm you're not a bot", "confirmação no navegador")]
    [InlineData("Video unavailable", "indisponível")]
    public void DistinguishesErrors(string error, string expected) => Assert.Contains(expected, DownloadErrors.Friendly(error));
}

internal sealed class TempDirectory : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "YTMusicRush-tests", Guid.NewGuid().ToString("N"));
    public TempDirectory() => Directory.CreateDirectory(Path);
    public void Dispose() { if (Directory.Exists(Path)) Directory.Delete(Path, true); }
}
