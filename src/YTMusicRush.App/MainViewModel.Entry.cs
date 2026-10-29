using System.Collections.ObjectModel;
using System.Diagnostics;
using YTMusicRush.Core;

namespace YTMusicRush.App;

public sealed class EntryChoice(MediaEntry entry) : ObservableObject
{
    public MediaEntry Entry { get; } = entry;
    public bool Available => Entry.Available;
    public string Label => Entry.Description;
    private bool _selected = entry.Available;
    public bool Selected { get => _selected; set => Set(ref _selected, value && Available); }
}

public sealed partial class MainViewModel
{
    private int _entryRevision;
    private CancellationTokenSource? _analysisCancellation;
    private Task? _analysisTask;
    private MediaSelection? _entrySelection;
    private string? _reviewedInput;
    private bool _isAnalyzing;
    public bool IsAnalyzing { get => _isAnalyzing; private set { if (Set(ref _isAnalyzing, value)) { RaiseReview(); PreviewCommand.Refresh(); } } }
    public bool HasEntryReview => _entrySelection is not null;
    public bool IsPlaylistReview => _entrySelection?.PlaylistId is not null;
    public bool IsVideoReview => HasEntryReview && !IsPlaylistReview;
    public bool ReviewHasVideo => IsPlaylistReview && YouTubeLink.Parse(Url)?.VideoUrl is not null;
    private bool CanChooseEntrySource => !_disposed && IsReady && !IsAdding && !IsAnalyzing && _queue is not null;
    public string ReviewTitle => _entrySelection?.Title ?? "";
    public string ReviewHint => IsPlaylistReview ? $"{EntryChoices.Count(c => c.Selected)} selecionada(s) · {EntryChoices.Count(c => !c.Available)} indisponível(is) identificado(s)." + (_entrySelection?.IsTruncated == true ? " Mostrando somente as primeiras 100 faixas." : "") : EntryChoices.FirstOrDefault()?.Entry is { } e ? $"{e.Channel}" + (e.Duration > 0 ? $" · {TimeSpan.FromSeconds(e.Duration):m\\:ss}" : "") : "";
    public string ReviewCaution => "A disponibilidade pode mudar no YouTube. Links em lote: um por linha, até 100 vídeos; playlists são escolhidas separadamente.";
    public string? ReviewThumbnail => EntryChoices.FirstOrDefault()?.Entry.Thumbnail;
    public bool CanEnqueueReview => IsReady && !IsAnalyzing && EntryChoices.Any(c => c.Selected && c.Available) && _reviewedInput == Url;
    public ObservableCollection<EntryChoice> EntryChoices { get; } = [];
    public RelayCommand PreviewCommand { get; private set; } = null!;
    public RelayCommand CancelAnalysisCommand { get; private set; } = null!;
    public RelayCommand EnqueueReviewCommand { get; private set; } = null!;
    public RelayCommand MarkAllEntriesCommand { get; private set; } = null!;
    public RelayCommand UnmarkAllEntriesCommand { get; private set; } = null!;
    private void InitializeEntryCommands()
    {
        PreviewCommand = new(() => Run(() => InspectEntryAsync(false)), () => IsReady && !IsAnalyzing && !IsAdding && YouTubeLink.Parse(Url) is not null);
        CancelAnalysisCommand = new(CancelEntry);
        EnqueueReviewCommand = new(EnqueueReview, () => CanEnqueueReview);
        MarkAllEntriesCommand = new(() => { foreach (var c in EntryChoices) c.Selected = true; });
        UnmarkAllEntriesCommand = new(() => { foreach (var c in EntryChoices) c.Selected = false; });
    }
    private void ClearReview()
    {
        foreach (var c in EntryChoices) c.PropertyChanged -= OnEntryChoiceChanged;
        EntryChoices.Clear(); _entrySelection = null; _reviewedInput = null; RaiseReview();
    }
    private void RaiseReview()
    {
        foreach (var name in new[] { nameof(HasEntryReview), nameof(IsPlaylistReview), nameof(IsVideoReview), nameof(ReviewHasVideo), nameof(ReviewTitle), nameof(ReviewHint), nameof(ReviewThumbnail), nameof(CanEnqueueReview) }) Raise(name);
        EnqueueReviewCommand?.Refresh();
        Raise(nameof(DownloadLabel)); DownloadCommand?.Refresh();
        OnlyTrackCommand?.Refresh(); PlaylistCommand?.Refresh();
    }
    private void OnEntryChoiceChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args) { if (args.PropertyName == nameof(EntryChoice.Selected)) { Raise(nameof(ReviewHint)); Raise(nameof(CanEnqueueReview)); EnqueueReviewCommand.Refresh(); DownloadCommand.Refresh(); } }
    private void CancelEntry()
    {
        _entryRevision++; _analysisCancellation?.Cancel(); ClearReview(); Playlist = null; PreviewCommand?.Refresh();
    }
    public async Task InspectEntryAsync(bool playlist)
    {
        var parsed = YouTubeLink.Parse(Url); if (_queue is null || parsed is null || !IsReady) return;
        if (!playlist && parsed is { IsPlaylist: true, VideoUrl: not null }) { CancelEntry(); Playlist = parsed; return; }
        CancelEntry(); var revision = _entryRevision; var input = Url; var previous = _analysisTask;
        var cancellation = CancellationTokenSource.CreateLinkedTokenSource(_saveShutdown.Token); _analysisCancellation = cancellation;
        IsAnalyzing = true; InputError = "";
        async Task Inspect()
        {
            try
            {
                if (previous is not null) await previous;
                cancellation.Token.ThrowIfCancellationRequested();
                var result = await _queue.InspectAsync(parsed, playlist || parsed.IsPlaylist, cancellation.Token);
                if (revision != _entryRevision || Url != input || cancellation.IsCancellationRequested || _disposed) return;
                _entrySelection = result; _reviewedInput = input;
                foreach (var entry in result.Entries.Take(100)) { var choice = new EntryChoice(entry); choice.PropertyChanged += OnEntryChoiceChanged; EntryChoices.Add(choice); }
                RaiseReview();
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or System.Text.Json.JsonException or System.ComponentModel.Win32Exception or UnauthorizedAccessException) { if (revision == _entryRevision && !_disposed) { InputError = ex is IOException ? ex.Message : "Não foi possível analisar o link. Confira sua conexão e tente novamente."; if (parsed is { IsPlaylist: true, VideoUrl: not null }) Playlist = parsed; } }
            finally { cancellation.Dispose(); if (ReferenceEquals(_analysisCancellation, cancellation)) { _analysisCancellation = null; IsAnalyzing = false; } }
        }
        _analysisTask = Inspect(); await _analysisTask;
    }
    private void EnqueueReview()
    {
        if (!CanEnqueueReview || _queue is null || _entrySelection is not { } selection) return;
        var result = _queue.EnqueueEntries(EntryChoices.Where(c => c.Selected).Select(c => c.Entry), Settings, selection.PlaylistId, selection.Title);
        FinishEntry(result with { Unavailable = result.Unavailable + EntryChoices.Count(c => !c.Available) }, $" {EntryChoices.Count(c => c.Available && !c.Selected)} faixa(s) não selecionada(s).");
    }
    private void FinishEntry(EnqueueResult result, string extra = "")
    {
        if (result.Added > 0) Url = "";
        SyncJobs(); ScheduleSave(true); ShowToast(result.Message + extra, result.Full > 0 || result.Invalid > 0);
    }
    private async Task SubmitEntryAsync()
    {
        if (IsAdding || IsAnalyzing || !IsReady || _queue is null) return;
        if (HasPlaylist) return;
        if (HasEntryReview) { EnqueueReview(); return; }
        var parsed = YouTubeLink.Parse(Url);
        if (parsed is { IsPlaylist: true, VideoUrl: not null }) { Playlist = parsed; return; }
        if (parsed?.IsPlaylist == true) { await InspectEntryAsync(true); return; }
        if (parsed?.VideoUrl is { } video)
        {
            IsAdding = true; try { FinishEntry(_queue.EnqueueEntries([new(video, "Encontrando sua música…")], Settings)); } finally { IsAdding = false; } return;
        }
        var batch = LinkBatch.Parse(Url);
        if (batch.Entries.Count == 0) { InputError = batch.Playlists > 0 ? "Cole uma playlist de cada vez para escolher as músicas." : "Link não reconhecido. Cole um link do YouTube ou um vídeo por linha."; return; }
        IsAdding = true;
        try { var result = _queue.EnqueueEntries(batch.Entries, Settings); FinishEntry(result with { Invalid = result.Invalid + batch.Invalid }, (batch.Playlists > 0 ? $" {batch.Playlists} playlist(s) ignorada(s); cole-as separadamente para escolher as faixas." : "") + (batch.Overflow > 0 ? $" {batch.Overflow} link(s) além do limite de 100 não foram adicionados." : "")); }
        finally { IsAdding = false; }
    }
    private void DownloadOnlyTrack()
    {
        if (!CanChooseEntrySource || !(PlaylistHasVideo || ReviewHasVideo) || YouTubeLink.Parse(Url)?.VideoUrl is not { } video) return;
        IsAdding = true;
        try { FinishEntry(_queue!.EnqueueEntries([new(video, "Encontrando sua música…")], Settings)); }
        finally { IsAdding = false; }
    }
    public void OpenFile(DownloadJob job)
    {
        if (!job.IsCompleted || job.FilePath is not { } file || !DownloadQueue.IsSafeOutput(job.Destination, file) || !File.Exists(file)) { ShowToast("O arquivo não está mais no destino. Confira a pasta da música.", true); return; }
        try { Process.Start(new ProcessStartInfo(file) { UseShellExecute = true }); } catch { ShowToast("Não foi possível abrir o áudio. Confira o aplicativo de áudio padrão do Windows.", true); }
    }
}
