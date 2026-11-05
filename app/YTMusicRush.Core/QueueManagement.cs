namespace YTMusicRush.Core;

public sealed record QueueActionResult(int Applied, int Skipped);
public sealed record RemovedQueueItem(DownloadJob Job, int Index);
public sealed record DownloadNotice(int Completed, int Failed)
{
    public bool HasFailures => Failed > 0;
    public string Title => HasFailures ? "Confira sua fila" : "Áudios prontos para ouvir";
    public string Message => string.Join(" · ", new[] {
        Completed > 0 ? $"{Completed} download(s) concluído(s)" : null,
        Failed > 0 ? $"{Failed} download(s) com falha. Abra a fila para tentar novamente." : null
    }.OfType<string>());
}

// One notice per fixed window, even when results keep arriving continuously.
public sealed class DownloadNoticeBatch
{
    private int _completed, _failed;
    public void Add(bool failed) { if (failed) _failed++; else _completed++; }
    public DownloadNotice? Take()
    {
        if (_completed + _failed == 0) return null;
        var result = new DownloadNotice(_completed, _failed); _completed = _failed = 0; return result;
    }
}
