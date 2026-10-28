using System.Diagnostics;

namespace YTMusicRush.Core;

public sealed record ProcessResult(int ExitCode, string Output, string Error);
public interface IProcessRunner
{
    Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> arguments, Action<string>? onLine, CancellationToken token);
}
public sealed class ProcessRunner : IProcessRunner
{
    public async Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> arguments, Action<string>? onLine, CancellationToken token)
    {
        var info = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = System.Text.Encoding.UTF8, StandardErrorEncoding = System.Text.Encoding.UTF8 };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        using var process = new Process { StartInfo = info };
        process.Start();
        using var registration = token.Register(() => { try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { } });
        async Task<string> ReadAsync(StreamReader reader)
        {
            var result = new System.Text.StringBuilder();
            while (await reader.ReadLineAsync(token) is { } line)
            {
                onLine?.Invoke(line);
                result.AppendLine(line);
                if (result.Length > 8_000_000) { try { process.Kill(true); } catch (InvalidOperationException) { } throw new IOException("A resposta recebida é grande demais."); }
            }
            return result.ToString();
        }
        var stdout = ReadAsync(process.StandardOutput); var stderr = ReadAsync(process.StandardError);
        await process.WaitForExitAsync(token);
        await Task.WhenAll(stdout, stderr);
        return new(process.ExitCode, stdout.Result, stderr.Result);
    }
}

public static class DownloadErrors
{
    public static string Friendly(string message)
    {
        if (Contains("confirm your age", "age-restricted")) return "Este vídeo exige confirmação de idade no YouTube.";
        if (Contains("sign in", "confirm you're not a bot", "confirm you’re not a bot")) return "O YouTube exige autenticação ou confirmação no navegador. O aplicativo não compartilha a sessão do Chrome. Tente outro vídeo ou tente novamente mais tarde.";
        if (Contains("429", "too many requests")) return "O YouTube limitou as tentativas por enquanto. Aguarde alguns minutos antes de tentar novamente.";
        if (Contains("403", "410", "forbidden")) return "O YouTube recusou a conexão de áudio. Tente novamente; se persistir, atualize o aplicativo.";
        if (Contains("private", "unavailable", "removed", "not available", "copyright")) return "Este vídeo está privado ou indisponível. Tente outro link.";
        if (Contains("network", "timed out", "resolve", "connection", "urlopen")) return "Não foi possível conectar. Confira sua internet e tente novamente.";
        if (Contains("permission", "access denied", "no space", "disk full")) return "Não foi possível salvar. Confira a pasta e o espaço disponível.";
        if (Contains("no such file", "cannot find", "not found")) return "Uma ferramenta de áudio não foi encontrada na pasta do aplicativo.";
        return "Não foi possível baixar esta música. Confira o link ou tente novamente.";
        bool Contains(params string[] words) => words.Any(word => message.Contains(word, StringComparison.OrdinalIgnoreCase));
    }
    public static bool CanRefresh(string message) => (message.Contains("403") || message.Contains("410")) && !message.Contains("sign in", StringComparison.OrdinalIgnoreCase);
}
