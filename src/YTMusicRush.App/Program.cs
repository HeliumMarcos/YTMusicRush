using Avalonia;
using YTMusicRush.Core;

namespace YTMusicRush.App;

internal static class Program
{
    internal static string[] Arguments = [];
    [STAThread]
    public static int Main(string[] args)
    {
        Arguments = args;
        if (args.Contains("--prepare-update")) { DesktopControl.SendAsync("shutdown").GetAwaiter().GetResult(); return 0; }
        if (args.FirstOrDefault()?.StartsWith("chrome-extension://", StringComparison.Ordinal) == true)
            return RunNativeHostAsync(args[0]).GetAwaiter().GetResult();
        if (args.Contains("--verify-download")) return Verification.RunAsync(args).GetAwaiter().GetResult();
        if (args.Contains("--verify-browser-bridge")) return Verification.RunBrowserBridgeAsync(args).GetAwaiter().GetResult();
        if (args.Contains("--verify-engine-update")) return Verification.VerifyEngineUpdateAsync(args).GetAwaiter().GetResult();
        if (args.Contains("--verify-release-updates")) return Verification.VerifyReleasesAsync(args).GetAwaiter().GetResult();
        using var mutex = new Mutex(true, OperatingSystem.IsWindows() ? "Local\\YTMusicRush.Desktop" : "YTMusicRush.Desktop", out var created);
        if (!created) { if (!args.Contains("--background")) DesktopControl.SendAsync("show").GetAwaiter().GetResult(); return 0; }
        try { BuildAvaloniaApp().StartWithClassicDesktopLifetime(args); return 0; }
        catch (Exception ex)
        {
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YTMusicRush");
            Directory.CreateDirectory(directory); File.AppendAllText(Path.Combine(directory, "startup.log"), $"{DateTimeOffset.Now:O} {ex}\n");
            return 1;
        }
    }
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont().LogToTrace();
    private static Task<int> RunNativeHostAsync(string origin) => BrowserNativeHost.RunAsync(origin, Console.OpenStandardInput(), Console.OpenStandardOutput(), async (request, token) =>
    {
        if (request.Action == "ping") return new(true, "YTMusicRush conectado.", ProductVersion.Current, Path.Combine(AppContext.BaseDirectory, "ChromeExtension"));
        return await BrowserBridgeClient.SendAsync(request, () => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, WorkingDirectory = AppContext.BaseDirectory, Arguments = request.Action == "download" ? "--background" : "" }), token: token);
    });
}

internal static class Verification
{
    internal static async Task<int> VerifyReleasesAsync(string[] args)
    {
        var at = Array.IndexOf(args, "--output"); if (at < 0 || at + 1 >= args.Length || !Path.IsPathFullyQualified(args[at + 1])) return 2;
        var output = args[at + 1]; Directory.CreateDirectory(output); var pairDirectory = Path.Combine(output, "pair"); if (Directory.Exists(pairDirectory)) return 2; Directory.CreateDirectory(pairDirectory);
        using var client = ReleaseTransport.CreateClient(); var access = new GitHubCredentials(output); var app = new AppReleaseUpdater(new(client, token => access.GetAsync(true, token))); var release = await app.CheckAsync();
        var installer = Path.Combine(output, release.Name); await app.DownloadAsync(release, installer, null); using (AppReleaseUpdater.OpenVerifiedInstaller(installer, release)) { }
        var tools = ToolPaths.Locate(AppPaths.ToolsDirectory); File.Copy(tools.Converter, Path.Combine(pairDirectory, "ffmpeg.exe")); File.Copy(tools.Probe, Path.Combine(pairDirectory, "ffprobe.exe"));
        string Hash(string file) { using var stream = File.OpenRead(file); return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream)); }
        var before = new[] { Hash(Path.Combine(pairDirectory, "ffmpeg.exe")), Hash(Path.Combine(pairDirectory, "ffprobe.exe")) };
        var media = new MediaToolUpdater(new(client)); var latest = await media.CheckAsync(); await media.InstallAsync(pairDirectory, latest, null); await media.RollbackAsync(pairDirectory);
        var restored = before.SequenceEqual(new[] { Hash(Path.Combine(pairDirectory, "ffmpeg.exe")), Hash(Path.Combine(pairDirectory, "ffprobe.exe")) });
        await File.WriteAllTextAsync(Path.Combine(output, "verification.json"), System.Text.Json.JsonSerializer.Serialize(new { applicationRelease = release.Version, installerVerified = true, mediaRelease = latest.Version, mediaPairInstalled = true, mediaRollbackHashesMatch = restored }, LibraryStore.JsonOptions)); return restored ? 0 : 1;
    }
    internal static async Task<int> VerifyEngineUpdateAsync(string[] args)
    {
        string? Argument(string name) { var index = Array.IndexOf(args, name); return index >= 0 && index + 1 < args.Length ? args[index + 1] : null; }
        var output = Argument("--output"); var source = Argument("--source");
        if (output is null || source is null || !Path.IsPathFullyQualified(output) || !Path.IsPathFullyQualified(source) || !File.Exists(source)) return 2;
        Directory.CreateDirectory(output); var executable = Path.Combine(output, "yt-dlp.exe");
        if (File.Exists(executable)) return 2;
        File.Copy(source, executable);
        using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(2) }; var updater = new ToolUpdater(client);
        var release = await updater.CheckAsync();
        var runner = new ProcessRunner();
        var before = (await runner.RunAsync(executable, ["--version"], null, CancellationToken.None)).Output.Trim();
        await updater.InstallAsync(executable, release);
        var updated = (await runner.RunAsync(executable, ["--version"], null, CancellationToken.None)).Output.Trim();
        await updater.RollbackAsync(executable);
        var restored = (await runner.RunAsync(executable, ["--version"], null, CancellationToken.None)).Output.Trim();
        await File.WriteAllTextAsync(Path.Combine(output, "verification.json"), System.Text.Json.JsonSerializer.Serialize(new { before, available = release.Version, updated, restored, release.Sha256, success = updated == release.Version && before == restored }, LibraryStore.JsonOptions));
        return updated == release.Version && before == restored ? 0 : 1;
    }
    internal static async Task<int> RunBrowserBridgeAsync(string[] args)
    {
        var outputIndex = Array.IndexOf(args, "--output");
        if (outputIndex < 0 || outputIndex + 1 >= args.Length || !Path.IsPathFullyQualified(args[outputIndex + 1])) return 2;
        var destination = args[outputIndex + 1];
        await using var queue = new DownloadQueue(ToolPaths.Locate(Path.Combine(AppContext.BaseDirectory, "tools")), new AppSettings { Destination = destination, Notifications = false });
        await using var server = new BrowserBridgeServer(async (request, token) =>
        {
            if (request.Action == "ping") return new(true, "YTMusicRush conectado.");
            var count = await queue.EnqueueAsync(request.Url!, token: token);
            return new(true, count > 0 ? "Música adicionada à fila do YTMusicRush." : "Essa música já está na fila.");
        });
        server.Start(); Directory.CreateDirectory(destination); await File.WriteAllTextAsync(Path.Combine(destination, "bridge-ready.txt"), BrowserIntegration.PipeName);
        var deadline = DateTime.UtcNow.AddMinutes(3);
        while (queue.Snapshot.Count == 0 || queue.Snapshot.Any(job => job.IsActive))
        { if (DateTime.UtcNow > deadline) return 4; await Task.Delay(250); }
        var jobs = queue.Snapshot;
        await File.WriteAllTextAsync(Path.Combine(destination, "verification.json"), System.Text.Json.JsonSerializer.Serialize(jobs, LibraryStore.JsonOptions));
        return jobs.Count == 1 && jobs[0].IsCompleted ? 0 : 1;
    }
    internal static async Task<int> RunAsync(string[] args)
    {
        var index = Array.IndexOf(args, "--verify-download");
        if (index < 0 || index + 1 >= args.Length) return 2;
        var destination = args.Contains("--output") ? args[Array.IndexOf(args, "--output") + 1] : Path.Combine(Path.GetTempPath(), "YTMusicRush-Verification", Guid.NewGuid().ToString("N"));
        var tools = ToolPaths.Locate(Path.Combine(AppContext.BaseDirectory, "tools"));
        if (args.Contains("--tools")) tools = ToolPaths.Locate(args[Array.IndexOf(args, "--tools") + 1]);
        await using var queue = new DownloadQueue(tools, new AppSettings { Destination = destination, Notifications = false });
        var health = await ToolHealthCheck.CheckAsync(tools);
        if (!health.Ready) return 3;
        await queue.EnqueueAsync(args[index + 1]);
        var deadline = DateTime.UtcNow.AddMinutes(3);
        while (queue.Snapshot.Any(job => job.IsActive))
        {
            if (DateTime.UtcNow > deadline) return 4;
            await Task.Delay(250);
        }
        var jobs = queue.Snapshot;
        Directory.CreateDirectory(destination);
        await File.WriteAllTextAsync(Path.Combine(destination, "verification.json"), System.Text.Json.JsonSerializer.Serialize(jobs, LibraryStore.JsonOptions));
        return jobs.Count == 1 && jobs[0].IsCompleted ? 0 : 1;
    }
}
