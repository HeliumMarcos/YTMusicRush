using System.Buffers.Binary;
using System.Text.Json;
using Xunit;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

public sealed class BrowserBridgeTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    [Theory]
    [InlineData("https://youtube.com.evil.test/watch?v=jNQXAC9IVRw")]
    [InlineData("file:///C:/Windows/System32/cmd.exe")]
    [InlineData("--exec calc")]
    [InlineData("https://youtube.com/playlist?list=PL1234567890abc")]
    public void BrowserRequestsRequireAVideo(string input) => Assert.Null(BrowserIntegration.Normalize(new("download", input, Guid.NewGuid().ToString())));

    [Fact]
    public void CanonicalizesVideoAndRequiresValidRequestId()
    {
        var request = new BrowserRequest("download", "https://youtube.com/watch?v=jNQXAC9IVRw&list=PL1234567890abc&t=10", Guid.NewGuid().ToString());
        Assert.Equal("https://www.youtube.com/watch?v=jNQXAC9IVRw&list=PL1234567890abc", BrowserIntegration.Normalize(request)?.Url);
        Assert.Null(BrowserIntegration.Normalize(request with { RequestId = "arbitrary" }));
        Assert.Null(BrowserIntegration.Normalize(request with { Action = "execute" }));
    }

    [Fact]
    public async Task FramesSupportUtf8AndFragmentedInput()
    {
        using var output = new MemoryStream(); var reply = new BrowserReply(true, "Música adicionada. ♫");
        await BrowserFrames.WriteAsync(output, reply, Token);
        using var fragmented = new FragmentedStream(output.ToArray());
        Assert.Equal(reply, await BrowserFrames.ReadAsync<BrowserReply>(fragmented, Token));
    }

    [Theory]
    [InlineData(-1)] [InlineData(0)] [InlineData(8193)] [InlineData(int.MaxValue)]
    public async Task RejectsUnboundedFrames(int length)
    {
        var bytes = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(bytes, length);
        using var stream = new MemoryStream(bytes);
        await Assert.ThrowsAsync<InvalidDataException>(() => BrowserFrames.ReadAsync<BrowserRequest>(stream, Token));
    }

    [Fact]
    public async Task RejectsTruncatedFrames()
    {
        using var stream = new MemoryStream([10, 0, 0, 0, 123]);
        await Assert.ThrowsAsync<EndOfStreamException>(() => BrowserFrames.ReadAsync<BrowserRequest>(stream, Token));
    }

    [Fact]
    public async Task NativeHostChecksOriginBeforeDispatching()
    {
        using var input = new MemoryStream(); using var output = new MemoryStream(); var calls = 0;
        var result = await BrowserNativeHost.RunAsync("chrome-extension://another/", input, output, (_, _) => { calls++; return Task.FromResult(new BrowserReply(true, "unexpected")); }, Token);
        Assert.Equal(1, result); Assert.Equal(0, calls); output.Position = 0;
        Assert.False((await BrowserFrames.ReadAsync<BrowserReply>(output, Token))!.Ok);
    }

    [Theory]
    [InlineData("https://youtu.be/jNQXAC9IVRw", "https://www.youtube.com/watch?v=jNQXAC9IVRw")]
    [InlineData("https://www.youtube.com/watch?v=pFspg6nkuRk&list=RDGMEMFDHdtbQF5jLxlUZMleBN_w&index=2", "https://www.youtube.com/watch?v=pFspg6nkuRk&list=RDGMEMFDHdtbQF5jLxlUZMleBN_w")]
    public async Task NativeHostDispatchesCanonicalRequestAndFramesItsReply(string url, string canonical)
    {
        using var input = new MemoryStream(); using var output = new MemoryStream();
        await BrowserFrames.WriteAsync(input, new BrowserRequest("download", url, Guid.NewGuid().ToString()), Token); input.Position = 0;
        var result = await BrowserNativeHost.RunAsync(BrowserIntegration.ExtensionOrigin, input, output, (request, _) =>
        { Assert.Equal(canonical, request.Url); return Task.FromResult(new BrowserReply(true, "Confirmado.", RequiresChoice: YouTubeLink.Parse(request.Url)!.IsPlaylist)); }, Token);
        Assert.Equal(0, result); output.Position = 0; var reply = await BrowserFrames.ReadAsync<BrowserReply>(output, Token); Assert.True(reply!.Ok); Assert.Equal(YouTubeLink.Parse(url)!.IsPlaylist, reply.RequiresChoice);
    }

    [Fact]
    public async Task PipeAcknowledgesOnceAndRejectsRequestIdCollisions()
    {
        var pipeName = "YTMusicRush.Tests." + Guid.NewGuid().ToString("N"); var count = 0;
        await using var server = new BrowserBridgeServer((_, _) => { count++; return Task.FromResult(new BrowserReply(true, "Na fila.")); }, pipeName);
        server.Start();
        var request = new BrowserRequest("download", "https://youtu.be/jNQXAC9IVRw", Guid.NewGuid().ToString());
        Assert.True((await BrowserBridgeClient.SendAsync(request, pipeName: pipeName, token: Token)).Ok);
        Assert.True((await BrowserBridgeClient.SendAsync(request, pipeName: pipeName, token: Token)).Ok);
        Assert.False((await BrowserBridgeClient.SendAsync(request with { Url = "https://youtu.be/BaW_jenozKc" }, pipeName: pipeName, token: Token)).Ok);
        Assert.Equal(1, count);
    }

    [Theory]
    [InlineData("download", "https://youtu.be/jNQXAC9IVRw")]
    [InlineData("download", "https://www.youtube.com/watch?v=pFspg6nkuRk&list=RDGMEMFDHdtbQF5jLxlUZMleBN_w&index=2")]
    [InlineData("show", null)]
    public async Task ClientStartsApplicationWaitsForItsPipeAndReusesRunningInstance(string action, string? url)
    {
        var pipeName = "YTMusicRush.Tests." + Guid.NewGuid().ToString("N"); var launches = 0; var received = new List<BrowserRequest>();
        await using var server = new BrowserBridgeServer((request, _) => { received.Add(request); return Task.FromResult(new BrowserReply(true, "Aberto.")); }, pipeName);
        var request = new BrowserRequest(action, url, Guid.NewGuid().ToString());
        void Start() { launches++; server.Start(); }
        Assert.True((await BrowserBridgeClient.SendAsync(request, Start, pipeName, Token)).Ok);
        Assert.Equal(BrowserIntegration.Normalize(request), Assert.Single(received)); Assert.Equal(1, launches);
        Assert.True((await BrowserBridgeClient.SendAsync(request, Start, pipeName, Token)).Ok);
        Assert.Single(received); Assert.Equal(1, launches);
    }

    private sealed class FragmentedStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => base.ReadAsync(buffer[..Math.Min(1, buffer.Length)], cancellationToken);
    }
}
