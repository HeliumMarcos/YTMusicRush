using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace YTMusicRush.Core;

public sealed record BrowserRequest(string Action, string? Url = null, string? RequestId = null);
public sealed record BrowserReply(bool Ok, string Message, string? Version = null, string? ExtensionDirectory = null, bool RequiresChoice = false);

public static class BrowserIntegration
{
    public const string HostName = "com.ytmusicrush.bridge";
    public const string ExtensionId = "fdjdjedbnfebocdbjfkpildhcmcobmjc";
    public const string ExtensionOrigin = "chrome-extension://" + ExtensionId + "/";
    public static string PipeName { get; } = "YTMusicRush.Browser." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))))[..20];

    public static BrowserRequest? Normalize(BrowserRequest request)
    {
        if (request.Action == "ping") return new("ping");
        if (request.Action == "show" && Guid.TryParseExact(request.RequestId, "D", out var showId)) return new("show", RequestId: showId.ToString("D"));
        if (request.Action != "download" || !Guid.TryParseExact(request.RequestId, "D", out var id) || request.Url?.Length > 2048) return null;
        var parsed = YouTubeLink.Parse(request.Url);
        return parsed?.VideoUrl is null ? null : new("download", parsed.Url, id.ToString("D"));
    }
}

// Both Chrome native messaging and the local pipe use bounded UTF-8 JSON frames.
public static class BrowserFrames
{
    public const int MaximumLength = 8192;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { MaxDepth = 8 };
    public static async Task<T?> ReadAsync<T>(Stream stream, CancellationToken token = default)
    {
        var prefix = new byte[4];
        var read = await stream.ReadAsync(prefix.AsMemory(0, 1), token);
        if (read == 0) return default;
        await stream.ReadExactlyAsync(prefix.AsMemory(1), token);
        var length = BinaryPrimitives.ReadInt32LittleEndian(prefix);
        if (length is <= 0 or > MaximumLength) throw new InvalidDataException("Mensagem inválida da extensão.");
        var bytes = new byte[length]; await stream.ReadExactlyAsync(bytes, token);
        return JsonSerializer.Deserialize<T>(bytes, Json) ?? throw new InvalidDataException("Mensagem vazia da extensão.");
    }
    public static async Task WriteAsync<T>(Stream stream, T value, CancellationToken token = default)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, Json);
        if (bytes.Length > MaximumLength) throw new InvalidDataException("Mensagem muito grande.");
        var prefix = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(prefix, bytes.Length);
        await stream.WriteAsync(prefix, token); await stream.WriteAsync(bytes, token); await stream.FlushAsync(token);
    }
}

public sealed class BrowserBridgeServer(Func<BrowserRequest, CancellationToken, Task<BrowserReply>> receive, string? pipeName = null) : IAsyncDisposable
{
    private readonly CancellationTokenSource _shutdown = new();
    private readonly Dictionary<string, (string Url, BrowserReply Reply)> _seen = [];
    private Task? _loop;
    public void Start() => _loop ??= Task.Run(ListenAsync);
    private async Task ListenAsync()
    {
        while (!_shutdown.IsCancellationRequested)
        {
            try
            {
                await using var pipe = new NamedPipeServerStream(pipeName ?? BrowserIntegration.PipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(_shutdown.Token);
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_shutdown.Token); timeout.CancelAfter(TimeSpan.FromSeconds(20));
                var request = await BrowserFrames.ReadAsync<BrowserRequest>(pipe, timeout.Token);
                var normalized = request is null ? null : BrowserIntegration.Normalize(request);
                BrowserReply reply;
                if (normalized is null) reply = new(false, "Link ou pedido inválido. Abra um vídeo do YouTube.");
                else if (normalized.RequestId is { } id && _seen.TryGetValue(id, out var previous)) reply = previous.Url == normalized.Url ? previous.Reply : new(false, "Pedido repetido com outro vídeo.");
                else
                {
                    reply = await receive(normalized, timeout.Token);
                    if (reply.Ok && normalized.RequestId is { } requestId)
                    {
                        if (_seen.Count >= 256) _seen.Remove(_seen.Keys.First());
                        _seen[requestId] = (normalized.Url!, reply);
                    }
                }
                await BrowserFrames.WriteAsync(pipe, reply, timeout.Token);
            }
            catch (OperationCanceledException) when (_shutdown.IsCancellationRequested) { break; }
            catch (Exception ex) when (ex is IOException or JsonException or OperationCanceledException or UnauthorizedAccessException) { Trace.WriteLine("YTMusicRush browser bridge: " + ex.Message); }
        }
    }
    public async ValueTask DisposeAsync()
    {
        await _shutdown.CancelAsync(); if (_loop is not null) await _loop; _shutdown.Dispose();
    }
}

public static class BrowserBridgeClient
{
    public static async Task<BrowserReply> SendAsync(BrowserRequest request, Action? startApplication = null, string? pipeName = null, CancellationToken token = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token); timeout.CancelAfter(TimeSpan.FromSeconds(30));
        await using var pipe = new NamedPipeClientStream(".", pipeName ?? BrowserIntegration.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        try { await pipe.ConnectAsync(300, timeout.Token); }
        catch (TimeoutException) { startApplication?.Invoke(); await pipe.ConnectAsync(timeout.Token); }
        await BrowserFrames.WriteAsync(pipe, request, timeout.Token);
        return await BrowserFrames.ReadAsync<BrowserReply>(pipe, timeout.Token) ?? new(false, "O aplicativo fechou antes de confirmar o pedido.");
    }
}

public static class BrowserNativeHost
{
    public static async Task<int> RunAsync(string? origin, Stream input, Stream output, Func<BrowserRequest, CancellationToken, Task<BrowserReply>> dispatch, CancellationToken token = default)
    {
        BrowserReply reply;
        try
        {
            if (origin != BrowserIntegration.ExtensionOrigin) reply = new(false, "Extensão não autorizada.");
            else
            {
                var request = await BrowserFrames.ReadAsync<BrowserRequest>(input, token);
                var normalized = request is null ? null : BrowserIntegration.Normalize(request);
                reply = normalized is null ? new(false, "Abra um vídeo do YouTube para baixar MP3.") : await dispatch(normalized, token);
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or OperationCanceledException or InvalidOperationException or System.ComponentModel.Win32Exception)
        { reply = new(false, "Não foi possível confirmar o pedido. Confira a fila do YTMusicRush antes de tentar novamente."); }
        await BrowserFrames.WriteAsync(output, reply, token); return reply.Ok ? 0 : 1;
    }
}
