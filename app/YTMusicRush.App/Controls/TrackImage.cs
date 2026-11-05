using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace YTMusicRush.App.Controls;

public sealed class TrackImage : Image
{
    public static readonly StyledProperty<string?> UrlProperty = AvaloniaProperty.Register<TrackImage, string?>(nameof(Url));
    public string? Url { get => GetValue(UrlProperty); set => SetValue(UrlProperty, value); }
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(10), MaxResponseContentBufferSize = 2_000_000 };
    private CancellationTokenSource? _load;
    static TrackImage() => UrlProperty.Changed.AddClassHandler<TrackImage>((image, _) => image.Load());
    private async void Load()
    {
        _load?.Cancel(); _load?.Dispose(); _load = new(); var token = _load.Token;
        if (!Uri.TryCreate(Url, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.Host is not ("i.ytimg.com" or "img.youtube.com")) return;
        try
        {
            var bytes = await Client.GetByteArrayAsync(uri, token);
            using var stream = new MemoryStream(bytes); var bitmap = Bitmap.DecodeToWidth(stream, 128);
            if (token.IsCancellationRequested) { bitmap.Dispose(); return; }
            await Dispatcher.UIThread.InvokeAsync(() => { var old = Source as Bitmap; Source = bitmap; old?.Dispose(); });
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or ArgumentException or IOException or InvalidOperationException or NotSupportedException) { /* Decorative artwork has a local fallback. */ }
    }
}
