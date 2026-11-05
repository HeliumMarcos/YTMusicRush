using System.Text.Json;
using Xunit;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

public sealed class AudioOutputTests
{
    [Theory]
    [InlineData("mp3", "mp3")] [InlineData("m4a", "aac")] [InlineData("opus", "opus")]
    public async Task FormatSettingsAreCopiedPersistedAndSelectOnlyMatchingSource(string format, string codec)
    {
        using var temp = new TempDirectory(); var job = new DownloadJob { Url = "https://youtu.be/00000000001", Destination = temp.Path, AudioFormat = format, EmbedCover = true, NumberTracks = true, TrackNumber = 7, PlaylistTitle = "Minha lista: 100% \\ test", NamingPattern = "track-title", OutputVersion = 2, Status = JobStatus.Paused };
        var clone = job.Copy(); var applied = new DownloadJob(); applied.Apply(clone); Assert.Equal(format, applied.AudioFormat); Assert.True(applied.EmbedCover); Assert.Equal(7, applied.TrackNumber);
        await using var queue = new DownloadQueue(new("a", "b", "c", "d"), new()); var args = queue.BuildArguments(job, temp.Path); var list = args.ToList();
        Assert.Equal(format, args[list.IndexOf("--audio-format") + 1]); Assert.Equal(AudioOutput.SourceSelector(format), args[list.IndexOf("--format") + 1]);
        Assert.Equal(format == "mp3", args.Contains("--audio-quality")); Assert.Contains("--embed-thumbnail", args); Assert.Contains("--embed-metadata", args); Assert.Contains("7:%(meta_track)s", args);
        Assert.StartsWith("007 - ", AudioOutput.FileTemplate(job)); Assert.Contains("%(id)s", AudioOutput.FileTemplate(job));
        var store = new LibraryStore(Path.Combine(temp.Path, "profile")); await store.SaveAsync(new() { Settings = new() { AudioFormat = format, EmbedCover = false, NamingPattern = "artist-title" }, Jobs = [job] }, TestContext.Current.CancellationToken);
        var loaded = await store.LoadAsync(TestContext.Current.CancellationToken); Assert.Equal(format, loaded.Settings.AudioFormat); Assert.False(loaded.Settings.EmbedCover); Assert.Equal("artist-title", loaded.Settings.NamingPattern); Assert.Equal(7, loaded.Jobs[0].TrackNumber);
        var probe = JsonSerializer.Serialize(new { streams = new[] { new { codec_name = codec, sample_rate = "48000", tags = new { title = "Song", artist = "Artist", album = "Album", track = "7" } } } });
        var verified = AudioOutput.Verify(probe, job); Assert.Equal(codec, verified.Codec); Assert.Equal("Album", verified.Album); Assert.Equal("7", verified.Track);
        Assert.Throws<IOException>(() => AudioOutput.Verify("{\"streams\":[{\"codec_name\":\"bad\"}]}", job));
    }
    [Theory]
    [InlineData("m4a")] [InlineData("opus")]
    public void OriginalAudioRejectsChangedSampleRateAndVerificationRemainsActive(string format)
    {
        var job = new DownloadJob { AudioFormat = format, SourceSampleRate = 48000, OutputVersion = 2, Status = JobStatus.Verifying };
        Assert.True(job.IsActive); Assert.True(job.CanPause); Assert.True(job.IsProgressIndeterminate); Assert.Empty(job.ProgressText); Assert.Contains("Verificando", job.StatusText);
        Assert.Throws<IOException>(() => AudioOutput.Verify(JsonSerializer.Serialize(new { streams = new[] { new { codec_name = format == "m4a" ? "aac" : "opus", sample_rate = "44100" } } }), job));
    }
    [Fact]
    public async Task OriginalAndMp3DoNotDeduplicateEachOtherAndOldDefaultsAreRetained()
    {
        using var temp = new TempDirectory(); await using var queue = new DownloadQueue(new("missing", "b", "c", "d"), new() { Destination = temp.Path });
        foreach (var format in new[] { "mp3", "m4a", "opus" }) Assert.Equal(1, queue.EnqueueEntries([new("https://youtu.be/00000000001", "Song")], new() { Destination = temp.Path, AudioFormat = format }).Added);
        Assert.Equal(3, queue.Snapshot.Count);
        var legacy = JsonSerializer.Deserialize<DownloadJob>("{}", LibraryStore.JsonOptions)!; Assert.Equal("mp3", legacy.AudioFormat); Assert.False(legacy.EmbedCover); Assert.Equal(0, legacy.OutputVersion);
        var settings = JsonSerializer.Deserialize<AppSettings>("{}", LibraryStore.JsonOptions)!; Assert.Equal("mp3", settings.AudioFormat); Assert.True(settings.BestQuality); Assert.True(settings.EmbedCover);
        foreach (var extension in new[] { "mp3", "m4a", "opus" }) Assert.True(DownloadQueue.IsSafeOutput(temp.Path, Path.Combine(temp.Path, "Song." + extension)));
        Assert.False(DownloadQueue.IsSafeOutput(temp.Path, Path.Combine(temp.Path, "Song.exe")));
    }
}
