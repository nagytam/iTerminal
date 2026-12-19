using iConsole.Helper;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// A copy or move that is running: the files and bytes done so far, the row being copied and whether it was cancelled. The transfer
/// writes to it on a background task under a lock; the progress window copies a snapshot in <see cref="Tick"/> on the UI thread.
/// Progress moves once per row, and a folder counts its files when it is done, because the file system reports nothing inside a file.
/// </summary>
public sealed class TransferProgressModel(string title, string verb) : ObservableModel
{
    private readonly object _gate = new();
    private readonly CancellationTokenSource _cancellation = new();
    private long _totalItems;
    private long _totalBytes;
    private long _itemsDone;
    private long _bytesDone;
    private string _current = string.Empty;
    private volatile bool _finished;
    private string _currentText = string.Empty;
    private int _percent;
    private string _stats = string.Empty;

    /// <summary>The window's title: the operation's name.</summary>
    public string Title { get; } = title;

    /// <summary>The row being copied, as "Copying name"; empty before the first row.</summary>
    public string CurrentText
    {
        get => _currentText;
        private set => Set(ref _currentText, value);
    }

    public int Percent
    {
        get => _percent;
        private set => Set(ref _percent, value);
    }

    public string Stats
    {
        get => _stats;
        private set => Set(ref _stats, value);
    }

    public string Footer => iConsole.Localization.UiText.Get("Progress.CancelFooter", "Esc cancel");

    /// <summary>Stops the run before its next row. Once it has finished this does nothing.</summary>
    public CancellationToken Token => _cancellation.Token;

    /// <summary>Set once the run is over, whatever its outcome; the window then closes.</summary>
    public bool Finished => _finished;

    public void Finish() => _finished = true;

    /// <summary>Esc, or a close while the run goes on, cancels it.</summary>
    public void Cancel()
    {
        if (!_finished)
        {
            _cancellation.Cancel();
        }
    }

    /// <summary>Called on the transfer's thread before the first row, once the rows have been measured.</summary>
    public void SetTotals(long files, long bytes)
    {
        lock (_gate)
        {
            _totalItems = files;
            _totalBytes = bytes;
        }
    }

    /// <summary>Called on the transfer's thread when a row starts.</summary>
    public void StartRow(string name)
    {
        lock (_gate)
        {
            _current = name;
        }
    }

    /// <summary>Called on the transfer's thread when a row is done, skipped included, with the files and bytes it holds.</summary>
    public void RowDone(long files, long bytes)
    {
        lock (_gate)
        {
            _itemsDone += files;
            _bytesDone += bytes;
        }
    }

    /// <summary>
    /// Called on the transfer's thread as the bytes of the running row move, so the bar follows a large file while it streams. The row's
    /// <see cref="RowDone"/> then counts only the bytes these calls did not.
    /// </summary>
    public void AddBytes(long bytes)
    {
        lock (_gate)
        {
            _bytesDone += bytes;
        }
    }

    /// <summary>Copies the run's state into the bound properties; the window calls this from its idle pass.</summary>
    public void Tick()
    {
        long items;
        long totalItems;
        long bytes;
        long totalBytes;
        string current;
        lock (_gate)
        {
            items = _itemsDone;
            totalItems = _totalItems;
            bytes = _bytesDone;
            totalBytes = _totalBytes;
            current = _current;
        }
        var percent = totalBytes > 0 ? bytes * 100 / totalBytes : totalItems > 0 ? items * 100 / totalItems : 0;
        Percent = (int)Math.Clamp(percent, 0, 100);
        CurrentText = current.Length == 0 ? string.Empty : $"{verb} {current}";
        Stats = $"Files: {Math.Min(items, totalItems)}/{totalItems}   Size: {Math.Min(bytes, totalBytes).ToFileSize()}/{totalBytes.ToFileSize()}";
    }
}
