namespace YTMusicRush.Core;

public static class ToolHealthCheck
{
    public static async Task<ToolHealth> CheckAsync(ToolPaths tools, CancellationToken token = default, IProcessRunner? runner = null)
    {
        runner ??= new ProcessRunner();
        async Task<ToolDiagnostic> Check(string name, string path, string argument)
        {
            token.ThrowIfCancellationRequested();
            if (Path.IsPathFullyQualified(path) && !File.Exists(path)) return new(name, false, "", "Não encontrado. Reinstale o aplicativo.");
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token); timeout.CancelAfter(TimeSpan.FromSeconds(10));
                var result = await runner.RunAsync(path, [argument], null, timeout.Token);
                var version = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? "";
                if (name is "FFmpeg" or "ffprobe") version = version.Split(' ').ElementAtOrDefault(2) ?? version;
                return new(name, result.ExitCode == 0 && version.Length > 0, version.Length > 80 ? version[..80] : version, "Falha ao executar. Reinstale o aplicativo.");
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { return new(name, false, "", "Não respondeu em 10 segundos. Verifique novamente."); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { return new(name, false, "", "Não foi possível executar. Confira o acesso à pasta do app."); }
        }
        return new(await Task.WhenAll(Check("yt-dlp", tools.Downloader, "--version"), Check("FFmpeg", tools.Converter, "-version"), Check("ffprobe", tools.Probe, "-version"), Check("Node.js", tools.Runtime, "--version")));
    }
}
