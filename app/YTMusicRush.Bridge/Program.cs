using System.Diagnostics;
using YTMusicRush.Core;

var origin = args.FirstOrDefault();
if (origin != BrowserIntegration.ExtensionOrigin) return 1;

return await BrowserNativeHost.RunAsync(origin, Console.OpenStandardInput(), Console.OpenStandardOutput(), async (request, token) =>
{
    var directory = AppContext.BaseDirectory;
    if (request.Action == "ping")
        return new(true, "YTMusicRush conectado.", ProductVersion.Current, Path.Combine(directory, "ChromeExtension"));

    return await BrowserBridgeClient.SendAsync(request, () =>
    {
        using var process = Process.Start(new ProcessStartInfo(Path.Combine(directory, "YTMusicRush.exe"))
        {
            UseShellExecute = false,
            WorkingDirectory = directory
        });
    }, token: token);
});
