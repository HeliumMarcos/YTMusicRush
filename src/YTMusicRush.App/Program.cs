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
        if (args.Contains("--verify-download")) return Verification.RunAsync(args).GetAwaiter().GetResult();
        using var mutex = new Mutex(true, OperatingSystem.IsWindows() ? "Local\\YTMusicRush.Desktop" : "YTMusicRush.Desktop", out var created);
        if (!created) return 0;
        try { BuildAvaloniaApp().StartWithClassicDesktopLifetime(args); return 0; }
        catch (Exception ex)
        {
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YTMusicRush");
            Directory.CreateDirectory(directory); File.AppendAllText(Path.Combine(directory, "startup.log"), $"{DateTimeOffset.Now:O} {ex}\n");
            return 1;
        }
    }
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont().LogToTrace();
}

internal static class Verification
{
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
