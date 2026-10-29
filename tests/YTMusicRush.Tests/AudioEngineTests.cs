using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Xunit;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

public sealed class AudioEngineTests
{
    public static bool ToolsAvailable => Environment.GetEnvironmentVariable("YTMUSICRUSH_AUDIO_TOOLS") is { } path && File.Exists(Path.Combine(path, "yt-dlp.exe"));
    [Fact(Skip = "Verificação local requer ferramentas em YTMUSICRUSH_AUDIO_TOOLS.", SkipUnless = nameof(ToolsAvailable))]
    public async Task RealBundledEnginePreservesOriginalPacketsAndWritesTagsAndCovers()
    {
        using var temp = new TempDirectory(); var tools = ToolPaths.Locate(Environment.GetEnvironmentVariable("YTMUSICRUSH_AUDIO_TOOLS")!); var runner = new ProcessRunner(); var token = TestContext.Current.CancellationToken;
        async Task<ProcessResult> Run(string executable, params string[] args) { var result = await runner.RunAsync(executable, args, null, token); Assert.True(result.ExitCode == 0, DownloadErrors.Sanitize(result.Error)); return result; }
        var opus = Path.Combine(temp.Path, "source.webm"); var m4a = Path.Combine(temp.Path, "source.m4a"); var cover = Path.Combine(temp.Path, "cover.png"); var report = new List<object>();
        await Run(tools.Converter, "-hide_banner", "-loglevel", "error", "-n", "-f", "lavfi", "-i", "sine=frequency=440:sample_rate=48000:duration=1", "-c:a", "libopus", opus);
        await Run(tools.Converter, "-hide_banner", "-loglevel", "error", "-n", "-f", "lavfi", "-i", "sine=frequency=440:sample_rate=48000:duration=1", "-c:a", "aac", m4a);
        await Run(tools.Converter, "-hide_banner", "-loglevel", "error", "-n", "-f", "lavfi", "-i", "color=c=blue:s=64x64", "-frames:v", "1", cover);
        var socket = new TcpListener(IPAddress.Loopback, 0); socket.Start(); var port = ((IPEndPoint)socket.LocalEndpoint).Port; socket.Stop();
        using var listener = new HttpListener(); var origin = $"http://127.0.0.1:{port}/"; listener.Prefixes.Add(origin); listener.Start(); using var shutdown = CancellationTokenSource.CreateLinkedTokenSource(token);
        async Task Serve()
        {
            try { while (!shutdown.IsCancellationRequested) { var request = await listener.GetContextAsync().WaitAsync(shutdown.Token); var file = request.Request.Url!.AbsolutePath switch { "/source.webm" => opus, "/source.m4a" => m4a, "/cover.png" => cover, _ => null }; if (file is null) request.Response.StatusCode = 404; else { var bytes = await File.ReadAllBytesAsync(file, token); request.Response.ContentLength64 = bytes.Length; await request.Response.OutputStream.WriteAsync(bytes, token); } request.Response.Close(); } }
            catch (OperationCanceledException) { }
        }
        var server = Serve();
        try
        {
            var info = Path.Combine(temp.Path, "media.json");
            await File.WriteAllTextAsync(info, JsonSerializer.Serialize(new { id = "00000000001", title = "Título de teste", uploader = "Artista de teste", webpage_url = origin, extractor = "generic", extractor_key = "Generic", thumbnails = new[] { new { url = origin + "cover.png", id = "0", ext = "png" } }, formats = new object[] { new { format_id = "251", url = origin + "source.webm", ext = "webm", vcodec = "none", acodec = "opus", abr = 140, asr = 48000, protocol = "http" }, new { format_id = "140", url = origin + "source.m4a", ext = "m4a", vcodec = "none", acodec = "mp4a.40.2", abr = 128, asr = 48000, protocol = "http" } } }), token);
            foreach (var format in new[] { "mp3", "m4a", "opus" })
            {
                var destination = Path.Combine(temp.Path, format); Directory.CreateDirectory(destination);
                var job = new DownloadJob { Url = "https://youtu.be/00000000001", Destination = destination, AudioFormat = format, EmbedCover = true, NumberTracks = true, TrackNumber = 7, PlaylistTitle = "Playlist: 100% \\ teste", NamingPattern = "track-title", OutputVersion = 2, BestQuality = true, SourceSampleRate = 48000 };
                await using var queue = new DownloadQueue(tools, new()); var args = queue.BuildArguments(job, Path.Combine(destination, "temp")).SkipLast(2).Concat(new[] { "--load-info-json", info }).ToArray();
                var result = await runner.RunAsync(tools.Downloader, args, null, token); Assert.True(result.ExitCode == 0, result.Error + "\n" + result.Output);
                var fileLine = result.Output.Split('\n').First(l => l.StartsWith("__FILE__", StringComparison.Ordinal)); var file = JsonSerializer.Deserialize<string>(fileLine[8..])!;
                Assert.True(DownloadQueue.IsSafeOutput(destination, file)); Assert.Equal("." + format, Path.GetExtension(file)); Assert.StartsWith("007 - ", Path.GetFileName(file));
                var probe = await Run(tools.Probe, "-v", "error", "-show_streams", "-show_format", "-of", "json", file); var verified = AudioOutput.Verify(probe.Output, job);
                Assert.Equal("Título de teste", verified.Title); Assert.Equal("Artista de teste", verified.Artist); Assert.Equal(job.PlaylistTitle, verified.Album); Assert.Equal("7", verified.Track); Assert.True(verified.Cover, probe.Output);
                if (format != "mp3")
                {
                    async Task<string> Packets(string path) => (await Run(tools.Converter, "-hide_banner", "-loglevel", "error", "-i", path, "-map", "0:a:0", "-c:a", "copy", "-f", "hash", "-hash", "sha256", "-")).Output.Trim();
                    Assert.Equal(await Packets(format == "m4a" ? m4a : opus), await Packets(file));
                }
                report.Add(new { format, verified, originalPacketsUnchanged = format != "mp3", source = "synthetic-loopback-fixture" });
            }
            if (Environment.GetEnvironmentVariable("YTMUSICRUSH_VISUAL_DIR") is { } reportDirectory) { Directory.CreateDirectory(reportDirectory); await File.WriteAllTextAsync(Path.Combine(reportDirectory, "audio-engine-verification.json"), JsonSerializer.Serialize(report, LibraryStore.JsonOptions), token); }
        }
        finally { shutdown.Cancel(); await server; listener.Stop(); }
    }
}
