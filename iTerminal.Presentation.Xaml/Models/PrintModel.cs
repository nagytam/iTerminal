using iTerminal.Application.Services;
using iTerminal.Application.Services.Printing;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One job of the printer's queue.</summary>
public sealed record PrintRow(PrintJob Job)
{
    public override string ToString() => $"{Job.Id,4}  {Job.Document,-34} {Job.Owner,-10} {Job.State}";
}

/// <summary>
/// Ctrl+P: prints the file under the cursor and manages the chosen printer's queue. Left/Right choose the printer (remembered), + and -
/// the copies, Enter prints, P holds or resumes a job, Del asks and then cancels it, F5 reads the queue again. Every call runs on its
/// own task and lands in <see cref="Tick"/>; a reply for a printer that is no longer chosen is dropped.
/// </summary>
public sealed class PrintModel : ObservableModel, IDisposable
{
    private const string PrinterSetting = "Print.Printer";

    private readonly IPrintService _service;
    private readonly ISettingsService _settings;
    private readonly string? _file;
    private readonly CancellationTokenSource _cancellation = new();
    private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(OperatingSystem.IsWindows() ? 5 : 2);
    private IReadOnlyList<Printer> _printers = [];
    private IReadOnlyList<PrintRow> _jobs = [];
    private PrintRow? _current;
    private int _printer;
    private int _copies = 1;
    private string _status = string.Empty;
    private string? _listFailure;
    private PrintJob? _asking;
    private Task<PrinterListing>? _listing;
    private Task<QueueListing>? _queue;
    private string _queueOf = string.Empty;
    private Task<PrintResult>? _action;
    private long _lastPoll;

    public PrintModel(IPrintService service, ISettingsService settings, string? file)
    {
        _service = service;
        _settings = settings;
        _file = file;
        var token = _cancellation.Token;
        _listing = Task.Run(() => service.ListPrintersAsync(token), token);
    }

    public string FileLine => $" {"File",-11}{(_file is null ? "(no file under the cursor — the queue only)" : Path.GetFileName(_file))}";

    public string PrinterLine => Chosen is { } printer
        ? $" {"Printer",-11}{printer.Name}{(printer.IsDefault ? " (default)" : string.Empty)}  [{_printer + 1}/{_printers.Count}]  {printer.Status}"
        : $" {"Printer",-11}{(_listing is null ? _listFailure ?? "No printers are installed." : "Reading the printers…")}";

    public string CopiesLine => $" {"Copies",-11}{_copies}";

    public IReadOnlyList<PrintRow> Jobs
    {
        get => _jobs;
        private set
        {
            _jobs = value;
            OnPropertyChanged(nameof(Jobs));
        }
    }

    public PrintRow? Current { get => _current; set => Set(ref _current, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    /// <summary>Whether the printers have been read, so an empty queue can say so rather than that it is still being read.</summary>
    public bool PrintersLoaded => _listing is null;

    public bool IsAsking => _asking is not null;

    private Printer? Chosen => _printer < _printers.Count ? _printers[_printer] : null;

    public void ChoosePrinter(int step)
    {
        if (_printers.Count == 0)
        {
            return;
        }
        _printer = (_printer + step + _printers.Count) % _printers.Count;
        OnPropertyChanged(nameof(PrinterLine));
        _settings.Set(PrinterSetting, _printers[_printer].Name);
        Jobs = [];
        Current = null;
        ReadQueue();
    }

    public void ChangeCopies(int step)
    {
        _copies = Math.Clamp(_copies + step, 1, 99);
        OnPropertyChanged(nameof(CopiesLine));
    }

    public void Print()
    {
        if (_file is null)
        {
            Status = "There is no file under the cursor to print.";
        }
        else if (Chosen is not { } printer)
        {
            Status = _listFailure ?? "There is no printer to print on.";
        }
        else
        {
            Status = $"Sending {Path.GetFileName(_file)} to {printer.Name}…";
            var (file, copies) = (_file, _copies);
            Start(token => _service.PrintFileAsync(printer.Name, file, copies, token));
        }
    }

    public void HoldOrResume()
    {
        if (_current?.Job is not { } job)
        {
            return;
        }
        Start(token => job.State == PrintJobState.Held
            ? _service.ResumeJobAsync(job.Printer, job.Id, token)
            : _service.HoldJobAsync(job.Printer, job.Id, token));
    }

    public void AskCancel()
    {
        if (_current?.Job is { } job)
        {
            _asking = job;
            Status = $"Cancel job {job.Id} ({job.Document})? y cancels it.";
        }
    }

    public void Answer(bool yes)
    {
        if (_asking is not { } job)
        {
            return;
        }
        _asking = null;
        Status = string.Empty;
        if (yes)
        {
            Start(token => _service.CancelJobAsync(job.Printer, job.Id, token));
        }
    }

    public void ReadQueue()
    {
        if (Chosen is not { } printer)
        {
            return;
        }
        _lastPoll = Environment.TickCount64;
        _queueOf = printer.Name;
        var (name, token) = (printer.Name, _cancellation.Token);
        _queue = Task.Run(() => _service.GetQueueAsync(name, token), token);
    }

    public void Tick()
    {
        if (_listing is { IsCompleted: true } listed)
        {
            _listing = null;
            if (listed.IsCompletedSuccessfully)
            {
                _printers = listed.Result.Printers;
                _listFailure = listed.Result.Failure;
                var remembered = _printers.ToList().FindIndex(p => string.Equals(p.Name, _settings.Get(PrinterSetting), StringComparison.OrdinalIgnoreCase));
                _printer = remembered >= 0 ? remembered : Math.Max(0, _printers.ToList().FindIndex(p => p.IsDefault));
            }
            else
            {
                _listFailure = listed.Exception?.GetBaseException().Message;
            }
            OnPropertyChanged(nameof(PrinterLine));
            ReadQueue();
        }
        if (_action is { IsCompleted: true } done)
        {
            _action = null;
            Status = done.IsCompletedSuccessfully ? done.Result.Message : done.Exception?.GetBaseException().Message ?? "Stopped.";
            ReadQueue();
        }
        if (_queue is { IsCompleted: true } read)
        {
            _queue = null;
            if (read.IsCompletedSuccessfully && _queueOf == Chosen?.Name)
            {
                var keep = _current?.Job.Id;
                IReadOnlyList<PrintRow> rows = [.. read.Result.Jobs.Select(job => new PrintRow(job))];
                if (!rows.SequenceEqual(_jobs))
                {
                    Jobs = rows;
                    _current = rows.FirstOrDefault(row => row.Job.Id == keep) ?? rows.FirstOrDefault();
                    OnPropertyChanged(nameof(Current));
                }
                if (read.Result.Failure is { } failure)
                {
                    Status = failure;
                }
            }
        }
        else if (_queue is null && _listing is null && Environment.TickCount64 - _lastPoll >= _pollInterval.TotalMilliseconds)
        {
            ReadQueue();
        }
    }

    public void Dispose()
    {
        _cancellation.Cancel();
        _cancellation.Dispose();
    }

    private void Start(Func<CancellationToken, Task<PrintResult>> action)
    {
        if (_action is null)
        {
            var token = _cancellation.Token;
            _action = Task.Run(() => action(token), token);
        }
    }
}
