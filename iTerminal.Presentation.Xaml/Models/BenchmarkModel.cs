using System.Globalization;
using iTerminal.Application.Services.Benchmark;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Ctrl+Shift+B: a score for this machine's CPU, memory, disk, network and timer latency, a line a measurement and a score a group, with
/// an overall score that is the geometric mean of the groups. Enter runs it, Esc stops a run. The run is on a task; its progress is taken
/// under a lock and shown by <see cref="Tick"/>.
/// </summary>
public sealed class BenchmarkModel(IPerformanceBenchmarkService service) : ObservableModel, IDisposable
{
    public const string Footer = "Enter run  Esc stop/close   Higher is better; 1 000 is a reference machine";

    private readonly Lock _gate = new();
    private readonly Dictionary<string, BenchmarkResult> _results = [];
    private IReadOnlyList<string> _rows = [];
    private string _status = "Press Enter to run the benchmark.";
    private string? _probe;
    private bool _dirty = true;
    private CancellationTokenSource? _cancellation;
    private Task<bool>? _run;

    public IReadOnlyList<string> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsRunning => _run is not null;

    public void Run()
    {
        if (_run is not null)
        {
            return;
        }
        lock (_gate)
        {
            _results.Clear();
            _probe = null;
            _dirty = true;
        }
        _cancellation?.Dispose();
        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        Status = "Running…";
        _run = Task.Run(async () =>
        {
            try
            {
                return (await service.RunAsync(new Report(Take), token)).IsComplete;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }, CancellationToken.None);
    }

    public void Stop() => _cancellation?.Cancel();

    public void Tick()
    {
        var done = _run is { IsCompleted: true } run ? run : null;
        bool dirty;
        lock (_gate)
        {
            dirty = _dirty;
            _dirty = false;
            if (_run is not null && _probe is { } probe)
            {
                Status = $"Running: {probe}…";
            }
        }
        if (dirty || done is not null)
        {
            Show();
        }
        if (done is not null)
        {
            _run = null;
            Status = done.IsFaulted ? done.Exception!.GetBaseException().Message : done.Result ? "Finished." : "Stopped; the scores so far are kept.";
        }
    }

    public void Dispose()
    {
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        _cancellation = null;
    }

    private void Take(BenchmarkProgress progress)
    {
        lock (_gate)
        {
            if (progress.Result is null)
            {
                _probe = progress.Name;
                return;
            }
            _results[progress.Result.Id] = progress.Result;
            _probe = null;
            _dirty = true;
        }
    }

    private void Show()
    {
        BenchmarkReport report;
        lock (_gate)
        {
            report = new BenchmarkReport([.. service.Probes.Where(probe => _results.ContainsKey(probe.Id)).Select(probe => _results[probe.Id])], false);
        }
        var scores = report.CategoryScores;
        var rows = new List<string> { $"Overall score  {Score(report.Overall)}" };
        foreach (var category in Enum.GetValues<BenchmarkCategory>())
        {
            var probes = service.Probes.Where(probe => probe.Category == category).ToList();
            if (probes.Count == 0)
            {
                continue;
            }
            rows.Add($"{category,-24}{Score(scores.TryGetValue(category, out var score) ? score : null)}");
            foreach (var probe in probes)
            {
                var result = report.Results.FirstOrDefault(each => each.Id == probe.Id);
                rows.Add($"  {probe.Name,-24}" + result switch
                {
                    null => "-",
                    { Score: { } value } => $"{Value(result.Measurement.Value!.Value)} {result.Measurement.Unit,-10} {Score(value)}",
                    _ => $"unavailable: {result.Measurement.Reason}",
                });
            }
        }
        Rows = rows;
    }

    private static string Score(double? score) => score is { } value ? value.ToString("N0", CultureInfo.InvariantCulture) : "-";

    private static string Value(double value) => value.ToString(value >= 100 ? "N0" : "0.##", CultureInfo.InvariantCulture);

    /// <summary>Progress taken on the reporting thread itself, not posted to a synchronization context.</summary>
    private sealed class Report(Action<BenchmarkProgress> take) : IProgress<BenchmarkProgress>
    {
        void IProgress<BenchmarkProgress>.Report(BenchmarkProgress value) => take(value);
    }
}
