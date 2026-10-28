namespace YTMusicRush.Core;

public static class ToolHealthCheck
{
    public static async Task<ToolHealth> CheckAsync(ToolPaths tools, CancellationToken token = default)
    {
        var runner = new ProcessRunner();
        async Task<(bool Ok, string Output)> Check(string path, string argument)
        {
            try { using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token); timeout.CancelAfter(TimeSpan.FromSeconds(10)); var result = await runner.RunAsync(path, [argument], null, timeout.Token); return (result.ExitCode == 0, result.Output.Trim()); }
            catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception or OperationCanceledException) { return (false, ""); }
        }
        var results = await Task.WhenAll(Check(tools.Downloader, "--version"), Check(tools.Converter, "-version"), Check(tools.Probe, "-version"), Check(tools.Runtime, "--version"));
        return new(results[0].Ok, results[1].Ok && results[2].Ok, results[3].Ok, results[0].Output);
    }
}
