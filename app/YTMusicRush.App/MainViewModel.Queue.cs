using System.ComponentModel;
using System.Globalization;
using Avalonia.Threading;
using YTMusicRush.Core;

namespace YTMusicRush.App;

public sealed class QueueChoice(string key, string label) : ObservableObject
{
    public string Key { get; } = key;
    private string _label = label;
    public string Label { get => _label; set => Set(ref _label, value); }
    public override string ToString() => Label;
}

public sealed partial class MainViewModel
{
    private readonly Dictionary<string, DownloadJob> _jobsById = [];
    public IReadOnlyList<QueueChoice> FilterOptions { get; } = new[] {
        new QueueChoice("all", "Todos"), new("active", "Em andamento"), new("queued", "Aguardando"),
        new("downloading", "Baixando / convertendo"), new("paused", "Pausados"), new("error", "Falhas"), new("completed", "Concluídos"), new("cancelled", "Cancelados")
    };
    public QueueChoice SelectedFilter { get => FilterOptions.First(o => o.Key == Filter); set { if (value is not null) Filter = value.Key; } }
    public IReadOnlyList<QueueChoice> SortOptions { get; } = new[] { new QueueChoice("queue", "Ordem da fila"), new("newest", "Mais recentes"), new("oldest", "Mais antigos"), new("title", "Título A–Z") };
    private QueueChoice? _selectedSort;
    public QueueChoice SelectedSort { get => _selectedSort ?? SortOptions[0]; set { if (value is not null && Set(ref _selectedSort, value)) { Raise(nameof(CanReorder)); RefreshVisible(); } } }
    public bool CanReorder => SelectedSort.Key == "queue";
    private string _search = "";
    public string Search { get => _search; set { if (Set(ref _search, value)) RefreshVisible(); } }
    private bool _isSelecting;
    private bool _batchingSelection;
    public bool IsSelecting { get => _isSelecting; set { if (!Set(ref _isSelecting, value)) return; ChangeSelection(() => { foreach (var job in Jobs) { job.ShowSelection = value; if (!value) job.IsSelected = false; } }); } }
    public int SelectedCount => Jobs.Count(j => j.IsSelected);
    public bool HasSelection => SelectedCount > 0;
    public string SelectionText { get { var visible = VisibleJobs.Select(j => j.Id).ToHashSet(); var hidden = Jobs.Count(j => j.IsSelected && !visible.Contains(j.Id)); return $"{SelectedCount} selecionado(s)" + (hidden > 0 ? $" · {hidden} fora do filtro" : ""); } }
    public bool CanPauseSelection => Jobs.Any(j => j.IsSelected && j.CanPause);
    public bool CanResumeSelection => IsReady && Jobs.Any(j => j.IsSelected && j.CanResume);
    public bool CanRetrySelection => IsReady && Jobs.Any(j => j.IsSelected && j.CanRetry);
    private IReadOnlyList<RemovedQueueItem> _lastCleared = [];
    public bool CanUndoClear => _lastCleared.Count > 0;
    public RelayCommand ToggleSelectionCommand { get; private set; } = null!;
    public RelayCommand SelectVisibleCommand { get; private set; } = null!;
    public RelayCommand ClearSelectionCommand { get; private set; } = null!;
    public RelayCommand PauseSelectedCommand { get; private set; } = null!;
    public RelayCommand ResumeSelectedCommand { get; private set; } = null!;
    public RelayCommand RetrySelectedCommand { get; private set; } = null!;
    public RelayCommand RemoveSelectedCommand { get; private set; } = null!;
    public RelayCommand UndoClearCommand { get; private set; } = null!;
    public RelayCommand ResetViewCommand { get; private set; } = null!;
    public bool HasJobs => Jobs.Count > 0;
    public string QueueSummary => $"{Jobs.Count(j => j.IsBusy)} em execução · {Jobs.Count(j => j.Status == JobStatus.Queued)} aguardando · {Jobs.Count(j => j.CanResume)} pausado(s) · {Jobs.Count(j => j.Status == JobStatus.Error)} falha(s)" + (Jobs.Sum(j => j.IsBusy ? j.Speed : 0) is > 0 and var speed ? $" · {speed / 1_000_000:F1} MB/s" : "");
    public double GlobalProgress => Jobs.Where(j => j.IsActive).Select(j => j.Status == JobStatus.Converting ? 99 : j.Progress).DefaultIfEmpty(0).Average();
    public bool HasPendingProgress => Jobs.Any(j => j.IsActive);
    public string GlobalProgressName => $"Progresso médio das tarefas pendentes: {GlobalProgress:F0}%";
    private readonly DownloadNoticeBatch _noticeBatch = new();
    private Task? _noticeTask;
    public event Action<DownloadNotice>? DownloadsNotified;

    private void InitializeQueueCommands()
    {
        Jobs.CollectionChanged += (_, args) => {
            if (args.OldItems is not null) foreach (DownloadJob job in args.OldItems) { job.PropertyChanged -= OnJobSelectionChanged; _jobsById.Remove(job.Id); }
            if (args.NewItems is not null) foreach (DownloadJob job in args.NewItems) { _jobsById[job.Id] = job; job.PropertyChanged += OnJobSelectionChanged; job.ShowSelection = IsSelecting; }
        };
        ToggleSelectionCommand = new(() => IsSelecting = !IsSelecting);
        SelectVisibleCommand = new(() => ChangeSelection(() => { foreach (var job in VisibleJobs) job.IsSelected = true; }));
        ClearSelectionCommand = new(() => ChangeSelection(() => { foreach (var job in Jobs) job.IsSelected = false; }));
        PauseSelectedCommand = new(() => ApplySelected("pause"), () => CanPauseSelection);
        ResumeSelectedCommand = new(() => ApplySelected("resume"), () => CanResumeSelection);
        RetrySelectedCommand = new(() => ApplySelected("retry"), () => CanRetrySelection);
        RemoveSelectedCommand = new(RemoveSelected, () => HasSelection);
        UndoClearCommand = new(() => { var restored = _queue?.RestoreFinished(_lastCleared) ?? 0; _lastCleared = []; SyncJobs(); ScheduleSave(true); Raise(nameof(CanUndoClear)); ShowToast($"{restored} registro(s) restaurado(s)."); }, () => CanUndoClear);
        ResetViewCommand = new(() => { Search = ""; Filter = "all"; });
    }
    private void ChangeSelection(Action action) { _batchingSelection = true; try { action(); } finally { _batchingSelection = false; RefreshSelection(); } }
    private void OnJobSelectionChanged(object? sender, PropertyChangedEventArgs args) { if (!_batchingSelection && args.PropertyName == nameof(DownloadJob.IsSelected)) RefreshSelection(); }
    private void RefreshSelection()
    {
        foreach (var name in new[] { nameof(SelectedCount), nameof(HasSelection), nameof(SelectionText), nameof(CanPauseSelection), nameof(CanResumeSelection), nameof(CanRetrySelection) }) Raise(name);
        PauseSelectedCommand?.Refresh(); ResumeSelectedCommand?.Refresh(); RetrySelectedCommand?.Refresh(); RemoveSelectedCommand?.Refresh(); UndoClearCommand?.Refresh();
    }
    private void ApplySelected(string action)
    {
        try {
            var result = _queue?.ControlMany(Jobs.Where(j => j.IsSelected).Select(j => j.Id).ToArray(), action);
            SyncJobs(); ScheduleSave(true); if (result is not null) ShowToast($"{result.Applied} tarefa(s) alterada(s)." + (result.Skipped > 0 ? $" {result.Skipped} sem alteração: estado incompatível, duplicata ou fila cheia." : ""));
        } catch (InvalidOperationException ex) { ShowToast(ex.Message, true); }
    }
    private void RemoveSelected()
    {
        var removed = _queue?.Remove(Jobs.Where(j => j.IsSelected).Select(j => j.Id).ToArray()) ?? 0;
        SyncJobs(); ScheduleSave(true); ShowToast($"{removed} registro(s) removido(s) da fila. Os arquivos no computador foram preservados.");
    }
    public void RemoveRecord(string id) => RememberCleanup(_queue?.RemoveRecord(id) ?? [], "Item removido da fila. Use Desfazer limpeza para restaurar.");

    private void ClearFinished()
    {
        var cleared = _queue?.ClearFinished() ?? [];
        RememberCleanup(cleared, $"{cleared.Count} concluído(s) retirado(s) da lista. Use Desfazer limpeza para restaurar.");
    }

    private void RememberCleanup(IReadOnlyList<RemovedQueueItem> cleared, string message)
    {
        if (cleared.Count == 0) return;
        _lastCleared = cleared; SyncJobs(); ScheduleSave(true); Raise(nameof(CanUndoClear)); UndoClearCommand.Refresh();
        ShowToast(message);
    }
    private bool MatchesFilter(DownloadJob j) => Filter switch { "all" => true, "active" => j.IsActive, "queued" => j.Status == JobStatus.Queued, "downloading" => j.IsBusy, "paused" => j.CanResume, "error" => j.Status == JobStatus.Error, "completed" => j.IsCompleted, "cancelled" => j.Status == JobStatus.Cancelled, _ => true };
    private static int QueueDisplayGroup(DownloadJob job) => job.IsBusy ? 0 : job.IsQueued ? 1 : job.IsCompleted ? 3 : 2;
    private void RefreshQueueCounts()
    {
        foreach (var option in FilterOptions) { var count = Jobs.Count(j => option.Key switch { "all" => true, "active" => j.IsActive, "queued" => j.Status == JobStatus.Queued, "downloading" => j.IsBusy, "paused" => j.CanResume, "error" => j.Status == JobStatus.Error, "completed" => j.IsCompleted, _ => j.Status == JobStatus.Cancelled }); var label = option.Key switch { "all" => "Todos", "active" => "Em andamento", "queued" => "Aguardando", "downloading" => "Baixando / convertendo", "paused" => "Pausados", "error" => "Falhas", "completed" => "Concluídos", _ => "Cancelados" }; option.Label = $"{label} ({count})"; }
        foreach (var name in new[] { nameof(TotalCount), nameof(ActiveCount), nameof(CompletedCount), nameof(HasFinished), nameof(FooterText), nameof(HasJobs), nameof(QueueSummary), nameof(GlobalProgress), nameof(GlobalProgressName), nameof(HasPendingProgress) }) Raise(name);
        RefreshSelection();
    }
    private void RefreshVisible()
    {
        var search = Search.Trim(); var compare = CultureInfo.GetCultureInfo("pt-BR").CompareInfo;
        var matching = Jobs.Where(j => MatchesFilter(j) && (search.Length == 0 || compare.IndexOf(j.Title, search, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0 || compare.IndexOf(j.Channel, search, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0));
        var grouped = matching.OrderBy(QueueDisplayGroup);
        var desired = (SelectedSort.Key switch
        {
            "newest" => grouped.ThenByDescending(j => j.CreatedAt),
            "oldest" => grouped.ThenBy(j => j.CreatedAt),
            "title" => grouped.ThenBy(j => j.Title, StringComparer.Create(CultureInfo.GetCultureInfo("pt-BR"), true)),
            _ => grouped
        }).ToList();
        var desiredIds = desired.Select(j => j.Id).ToHashSet();
        for (var i = VisibleJobs.Count - 1; i >= 0; i--) if (!desiredIds.Contains(VisibleJobs[i].Id)) VisibleJobs.RemoveAt(i);
        var visibleIds = VisibleJobs.Select(j => j.Id).ToHashSet();
        for (var i = 0; i < desired.Count; i++) { if (i < VisibleJobs.Count && VisibleJobs[i].Id == desired[i].Id) continue; if (visibleIds.Add(desired[i].Id)) VisibleJobs.Insert(i, desired[i]); else VisibleJobs.Move(VisibleJobs.IndexOf(desired[i]), i); }
        Raise(nameof(IsEmpty)); Raise(nameof(EmptyTitle)); Raise(nameof(EmptyHint)); RefreshSelection();
    }
    private void QueueNotice(bool failed)
    {
        if (_disposed) return;
        _noticeBatch.Add(failed);
        if (_noticeTask is null || _noticeTask.IsCompleted) _noticeTask = PublishNoticeAsync();
    }
    private async Task PublishNoticeAsync()
    {
        try {
            await Task.Delay(2500, _saveShutdown.Token);
            if (_noticeBatch.Take() is { } notice && !_disposed) { ShowToast(notice.Message, notice.HasFailures); if (Settings.Notifications) DownloadsNotified?.Invoke(notice); }
        } catch (OperationCanceledException) { }
    }
}
