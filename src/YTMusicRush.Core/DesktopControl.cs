using System.IO.Pipes;

namespace YTMusicRush.Core;

public sealed class DesktopControl(Func<string, Task> dispatch, string? pipeName = null) : IAsyncDisposable
{
    public static string PipeName => BrowserIntegration.PipeName + ".Desktop";
    private readonly CancellationTokenSource _shutdown = new();
    private Task? _loop;
    public void Start() => _loop ??= Task.Run(async () => {
        while (!_shutdown.IsCancellationRequested)
        {
            try { await using var pipe = new NamedPipeServerStream(pipeName ?? PipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly); await pipe.WaitForConnectionAsync(_shutdown.Token); using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_shutdown.Token); timeout.CancelAfter(TimeSpan.FromSeconds(10)); var request = await BrowserFrames.ReadAsync<BrowserRequest>(pipe, timeout.Token); var ok = request?.Action is "show" or "shutdown"; await BrowserFrames.WriteAsync(pipe, new BrowserReply(ok, ok ? "Pedido recebido." : "Pedido inválido."), timeout.Token); if (ok) await dispatch(request!.Action); }
            catch (OperationCanceledException) when (_shutdown.IsCancellationRequested) { break; }
            catch (Exception ex) when (ex is IOException or OperationCanceledException or System.Text.Json.JsonException or UnauthorizedAccessException) { }
        }
    });
    public static async Task<bool> SendAsync(string action, string? pipeName = null, CancellationToken token = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token); timeout.CancelAfter(TimeSpan.FromSeconds(5));
        try { await using var pipe = new NamedPipeClientStream(".", pipeName ?? PipeName, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly); await pipe.ConnectAsync(timeout.Token); await BrowserFrames.WriteAsync(pipe, new BrowserRequest(action), timeout.Token); return (await BrowserFrames.ReadAsync<BrowserReply>(pipe, timeout.Token))?.Ok == true; }
        catch (Exception ex) when (ex is IOException or OperationCanceledException) { return false; }
    }
    public async ValueTask DisposeAsync() { await _shutdown.CancelAsync(); if (_loop is not null) await _loop; _shutdown.Dispose(); }
}
