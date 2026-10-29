using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Xunit;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

public sealed class MediaToolUpdateTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private static readonly byte[] Old = Encoding.UTF8.GetBytes("8.1.0"), New = Encoding.UTF8.GetBytes("9.1.0");
    private sealed class Handler(byte[] bytes) : HttpMessageHandler { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) }); }
    private sealed class Runner(string failure = "") : IProcessRunner
    {
        public int Calls;
        public Task<ProcessResult> RunAsync(string path, IReadOnlyList<string> args, Action<string>? line, CancellationToken token)
        {
            token.ThrowIfCancellationRequested(); Calls++; var name = Path.GetFileNameWithoutExtension(path); var stage = path.Contains("media-stage-"); var version = Encoding.UTF8.GetString(File.ReadAllBytes(path));
            return Task.FromResult(new ProcessResult(failure == "stage" && stage && name == "ffprobe" || failure == "post" && !stage && name == "ffprobe" ? 1 : 0, $"{name} version {version} Copyright", ""));
        }
    }
    private static byte[] Archive(bool mismatch = false)
    {
        using var memory = new MemoryStream(); using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true)) foreach (var name in new[] { "ffmpeg.exe", "ffprobe.exe" }) { var entry = zip.CreateEntry((mismatch && name == "ffprobe.exe" ? "different" : "build") + "/bin/" + name); using var output = entry.Open(); output.Write(New); } return memory.ToArray();
    }
    private static ReleaseFile Release(byte[] archive) => new("9.1.0", "ffmpeg-9.1.0-full_build.zip", new("https://api.github.com/repos/GyanD/codexffmpeg/releases/assets/1"), Convert.ToHexString(SHA256.HashData(archive)), archive.Length);
    private static async Task Seed(string directory) { foreach (var name in new[] { "ffmpeg.exe", "ffprobe.exe" }) await File.WriteAllBytesAsync(Path.Combine(directory, name), Old, Token); }
    [Theory]
    [InlineData("stage")] [InlineData("post")] [InlineData("hash")] [InlineData("mixedFolders")]
    public async Task FailedPairUpdateRestoresBothWorkingExecutables(string failure)
    {
        using var temp = new TempDirectory(); await Seed(temp.Path); var archive = Archive(failure == "mixedFolders"); using var client = new HttpClient(new Handler(failure == "hash" ? [0, 1, 2] : archive)); var updater = new MediaToolUpdater(new(client), new Runner(failure));
        await Assert.ThrowsAsync<IOException>(() => updater.InstallAsync(temp.Path, Release(archive), null, Token));
        foreach (var name in new[] { "ffmpeg.exe", "ffprobe.exe" }) Assert.Equal(Old, await File.ReadAllBytesAsync(Path.Combine(temp.Path, name), Token));
        Assert.Empty(Directory.GetDirectories(temp.Path, "media-stage-*")); Assert.False(File.Exists(Path.Combine(temp.Path, "media-tools.transaction.json")));
    }
    [Fact]
    public async Task VerifiedPairCanBeRolledBackAndInterruptedTransactionRecoversBoth()
    {
        using var temp = new TempDirectory(); await Seed(temp.Path); var archive = Archive(); using var client = new HttpClient(new Handler(archive)); var updater = new MediaToolUpdater(new(client), new Runner());
        await updater.InstallAsync(temp.Path, Release(archive), null, Token); Assert.True(MediaToolUpdater.HasRollback(temp.Path));
        await updater.RollbackAsync(temp.Path, Token); foreach (var name in new[] { "ffmpeg.exe", "ffprobe.exe" }) Assert.Equal(Old, await File.ReadAllBytesAsync(Path.Combine(temp.Path, name), Token));
        await updater.InstallAsync(temp.Path, Release(archive), null, Token);
        File.Copy(Path.Combine(temp.Path, "media-tools.previous.json"), Path.Combine(temp.Path, "media-tools.transaction.json")); File.Copy(Path.Combine(temp.Path, "media-tools.previous", "ffmpeg.exe"), Path.Combine(temp.Path, "ffmpeg.exe"), true);
        await updater.RecoverAsync(temp.Path, Token); foreach (var name in new[] { "ffmpeg.exe", "ffprobe.exe" }) Assert.Equal(Old, await File.ReadAllBytesAsync(Path.Combine(temp.Path, name), Token));
    }
    [Fact]
    public async Task AlteredBackupIsRejectedBeforeExecutingIt()
    {
        using var temp = new TempDirectory(); await Seed(temp.Path); var archive = Archive(); using var client = new HttpClient(new Handler(archive)); var runner = new Runner(); var updater = new MediaToolUpdater(new(client), runner);
        await updater.InstallAsync(temp.Path, Release(archive), null, Token); var calls = runner.Calls; await File.WriteAllTextAsync(Path.Combine(temp.Path, "media-tools.previous", "ffprobe.exe"), "tampered", Token);
        await Assert.ThrowsAsync<IOException>(() => updater.RollbackAsync(temp.Path, Token)); Assert.Equal(calls, runner.Calls); Assert.Equal(New, await File.ReadAllBytesAsync(Path.Combine(temp.Path, "ffmpeg.exe"), Token));
    }
    [Theory]
    [InlineData("[null,null]")] [InlineData("{")]
    public async Task InvalidRecoveryRecordDoesNotChangeOrExecuteEitherFile(string content)
    {
        using var temp = new TempDirectory(); await Seed(temp.Path); using var client = new HttpClient(new Handler([])); var runner = new Runner(); var updater = new MediaToolUpdater(new(client), runner);
        await File.WriteAllTextAsync(Path.Combine(temp.Path, "media-tools.transaction.json"), content, Token);
        await Assert.ThrowsAsync<IOException>(() => updater.RecoverAsync(temp.Path, Token)); Assert.Equal(0, runner.Calls);
        foreach (var name in new[] { "ffmpeg.exe", "ffprobe.exe" }) Assert.Equal(Old, await File.ReadAllBytesAsync(Path.Combine(temp.Path, name), Token));
    }
}
