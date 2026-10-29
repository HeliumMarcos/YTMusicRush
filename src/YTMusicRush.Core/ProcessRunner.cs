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
        try { await process.WaitForExitAsync(token); await Task.WhenAll(stdout, stderr); }
        catch (OperationCanceledException)
        {
            // Release the executable before an updater attempts rollback.
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); await process.WaitForExitAsync(CancellationToken.None); } catch (InvalidOperationException) { }
            try { await Task.WhenAll(stdout, stderr); } catch (OperationCanceledException) { }
            throw;
        }
        return new(process.ExitCode, stdout.Result, stderr.Result);
    }
}

public enum DownloadFailureKind { Unknown, Network, Authentication, AgeRestricted, RateLimited, Forbidden, Unavailable, DiskFull, AccessDenied, MissingTool, InvalidOutput }
public sealed record DownloadFailure(DownloadFailureKind Kind, string Message);
public static class DownloadErrors
{
    public static DownloadFailure FromException(Exception ex) => Classify(ex is UnauthorizedAccessException ? "access denied: " + ex.Message : ex is IOException && (ex.HResult & 0xffff) is 112 or 39 ? "disk full: " + ex.Message : ex.Message);
    public static string Friendly(string message) => Classify(message).Message;
    public static DownloadFailure Classify(string message)
    {
        if (Contains("no space", "disk full", "errno 28", "disco cheio", "espaço suficiente", "space on the disk")) return new(DownloadFailureKind.DiskFull, "A pasta está sem espaço. Libere espaço ou escolha outra pasta nas configurações e tente novamente.");
        if (Contains("permission", "access denied", "acesso negado", "unauthorized")) return new(DownloadFailureKind.AccessDenied, "Sem permissão para salvar. Confira o acesso à pasta ou escolha outra nas configurações.");
        if (Contains("confirm your age", "age-restricted", "age restricted")) return new(DownloadFailureKind.AgeRestricted, "Este vídeo exige confirmação de idade no YouTube. Abra-o no navegador para conferir a disponibilidade.");
        if (Contains("sign in", "confirm you're not a bot", "confirm you’re not a bot", "login required")) return new(DownloadFailureKind.Authentication, "O YouTube exige autenticação ou confirmação no navegador. O aplicativo não compartilha a sessão do Chrome. Abra o vídeo para conferir ou tente outro link.");
        if (Contains("429", "too many requests")) return new(DownloadFailureKind.RateLimited, "O YouTube limitou as tentativas por enquanto. Aguarde alguns minutos antes de tentar novamente.");
        if (Contains("403", "410", "forbidden")) return new(DownloadFailureKind.Forbidden, "O YouTube recusou a conexão de áudio. Tente novamente; se persistir, confira a atualização do yt-dlp em Configurações → Ferramentas.");
        if (Contains("requested format is not available")) return new(DownloadFailureKind.Unavailable, "O YouTube não oferece esse formato para o vídeo. Escolha MP3 ou outro formato e adicione o link novamente.");
        if (Contains("private", "unavailable", "removed", "not available", "copyright")) return new(DownloadFailureKind.Unavailable, "Este vídeo está privado ou indisponível. Abra no YouTube para conferir ou tente outro link.");
        if (Contains("network", "timed out", "resolve", "connection", "urlopen", "conexão")) return new(DownloadFailureKind.Network, "Não foi possível conectar. Confira sua internet e tente novamente.");
        if (Contains("ferramenta", "no such file", "cannot find", "not found", "não foi encontrado")) return new(DownloadFailureKind.MissingTool, "Uma ferramenta ou arquivo de áudio não foi encontrado. Confira Configurações → Ferramentas e reinstale o aplicativo se necessário.");
        if (Contains("mp3 válido", "m4a válido", "opus válido", "áudio válido", "verificação", "invalid data", "conversion failed")) return new(DownloadFailureKind.InvalidOutput, "A conversão não gerou um MP3 válido. Verifique as ferramentas e tente novamente.");
        return new(DownloadFailureKind.Unknown, "Não foi possível baixar esta música. Confira o link ou copie o diagnóstico pelo menu do item.");
        bool Contains(params string[] words) => words.Any(word => message.Contains(word, StringComparison.OrdinalIgnoreCase));
    }
    public static bool CanRefresh(string message) => Classify(message).Kind == DownloadFailureKind.Forbidden && (message.Contains("403") || message.Contains("410"));
    public static string Sanitize(string message)
    {
        var clean = System.Text.RegularExpressions.Regex.Replace(message, @"https?://\S+", "[endereço omitido]", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        clean = System.Text.RegularExpressions.Regex.Replace(clean, @"(?im)^.*(?:cookie|authorization|token|password).*$", "[informação de acesso omitida]");
        var user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (user.Length > 0) clean = clean.Replace(user, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
        return clean.Length > 4000 ? clean[..4000] : clean;
    }
}
