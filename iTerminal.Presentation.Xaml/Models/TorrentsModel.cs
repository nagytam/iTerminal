using iTerminal.Application.Services.Torrents;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One torrent: its name, state, progress and speeds.</summary>
public sealed record TorrentRow(TorrentItem Item)
{
    /// <summary>The row as the original lists it: the columns of <see cref="TorrentsModel.ColumnHeader"/>, each figure under its title.</summary>
    public override string ToString() =>
        $"{Clip(Item.Name, TorrentsModel.NameWidth),-45} {StatusLabel(Item.Status),-8} {Item.Progress,5:0.0}% {Size(Item.Size),9} {Rate(Item.DownloadRate),10} {Rate(Item.UploadRate),10} {Item.Peers,4}";

    private static string Clip(string text, int width) => text.Length > width ? text[..(width - 1)] + "…" : text;

    /// <summary>The state as the original's list names it.</summary>
    public static string StatusLabel(TorrentStatus status) => status switch
    {
        TorrentStatus.Starting => "Starting",
        TorrentStatus.Metadata => "Metadata",
        TorrentStatus.Checking => "Checking",
        TorrentStatus.Downloading => "Down",
        TorrentStatus.Seeding => "Seeding",
        TorrentStatus.Paused => "Paused",
        TorrentStatus.Stopped => "Stopped",
        _ => "Error",
    };

    /// <summary>A byte count in the units the original uses: B, KB, MB, GB or TB.</summary>
    public static string Size(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        int unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return unit == 0 ? $"{bytes} B" : $"{value:0.0} {units[unit]}";
    }

    /// <summary>A speed: a dash when nothing moves, otherwise the size per second.</summary>
    public static string Rate(long bytesPerSecond) => bytesPerSecond <= 0 ? "-" : Size(bytesPerSecond) + "/s";
}

/// <summary>
/// Ctrl+Shift+F1: the BitTorrent downloads. A adds a magnet link, a .torrent file or its address; Space pauses or resumes; Del asks and
/// removes (y keeps the files, w deletes them); O shows the save folder in the active panel. Every change runs on its own task.
/// </summary>
public sealed class TorrentsModel : ObservableModel
{
    public const string Empty = "No torrents yet. A adds a magnet link, a .torrent file or its URL.";

    /// <summary>The width of the name column; the six figures after it keep their widths, as in the original.</summary>
    public const int NameWidth = 45;

    /// <summary>The column titles over the list, aligned with <see cref="TorrentRow"/>.</summary>
    public const string ColumnHeader = "Name                                          State      Done      Size       Down         Up Peer";

    private const string ListHint = "A add  Space pause/resume  D remove  O open folder  Esc:close";
    private const string AskHint = "y remove  w remove + delete files  any other key cancels";
    private const string AddHint = "Tab field  Enter add  Ctrl+U clear  Esc back";

    private bool _adding;

    /// <summary>The add form is open: the list gives way to it, as in the original.</summary>
    public bool Adding => _adding;

    /// <summary>The totals over the list, as the original's: how many torrents, and the download and upload speeds together.</summary>
    public string Header
    {
        get
        {
            long down = _rows.Sum(row => row.Item.DownloadRate);
            long up = _rows.Sum(row => row.Item.UploadRate);
            return $" {_rows.Count} torrents  ·  down {TorrentRow.Rate(down)}  ·  up {TorrentRow.Rate(up)}";
        }
    }

    /// <summary>The progress bar and percentage of the highlighted torrent, under the list.</summary>
    public string Progress
    {
        get
        {
            if (_current?.Item is not { } item)
            {
                return string.Empty;
            }
            return $" {ProgressBar(item.Progress, 40)} {item.Progress:0.0}%";
        }
    }

    /// <summary>Where the highlighted torrent saves, or its error, under the progress bar.</summary>
    public string SavedIn
    {
        get
        {
            if (_current?.Item is not { } item)
            {
                return string.Empty;
            }
            return item.Error is { } error ? $" Error: {error}" : $" Saved in {item.SavePath}";
        }
    }

    /// <summary>The key hints inside the box, under the status line: the list's, the add form's or the question's.</summary>
    public string Hint => " " + (_removing is not null ? AskHint : _adding ? AddHint : ListHint);

    public void OpenAdd()
    {
        _source = string.Empty;
        _folder = _torrents.DefaultDownloadDirectory;
        _adding = true;
        OnPropertyChanged(nameof(Adding));
        OnPropertyChanged(nameof(Hint));
        Status = "Paste a magnet link, or give a .torrent file or its URL. Enter adds, Esc goes back.";
        OnPropertyChanged(nameof(Source));
        OnPropertyChanged(nameof(Folder));
    }

    public void CloseAdd()
    {
        _adding = false;
        OnPropertyChanged(nameof(Adding));
        OnPropertyChanged(nameof(Hint));
        Status = string.Empty;
    }

    private readonly ITorrentService _torrents;
    private IReadOnlyList<TorrentRow> _rows = [];
    private TorrentRow? _current;
    private string _source = string.Empty;
    private string _folder;
    private string _status = string.Empty;
    private TorrentItem? _removing;
    private Task<string>? _change;
    private long _read;

    public TorrentsModel(ITorrentService torrents)
    {
        _torrents = torrents;
        _folder = torrents.DefaultDownloadDirectory;
        Apply(async () =>
        {
            await torrents.RestoreAsync();
            return string.Empty;
        });
    }

    public IReadOnlyList<TorrentRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
            OnPropertyChanged(nameof(Header));
        }
    }

    public TorrentRow? Current
    {
        get => _current;
        set
        {
            Set(ref _current, value);
            OnPropertyChanged(nameof(Progress));
            OnPropertyChanged(nameof(SavedIn));
        }
    }

    public string Source { get => _source; set => Set(ref _source, value); }

    public string Folder { get => _folder; set => Set(ref _folder, value); }

    public string Status
    {
        get => _status;
        private set
        {
            Set(ref _status, value);
            OnPropertyChanged(nameof(StatusText));
        }
    }

    /// <summary>The status line with the box's inset, as the original draws it.</summary>
    public string StatusText => " " + _status;

    public bool IsAsking => _removing is not null;

    /// <summary>Adds what is typed; false, with the reason, when it is not a torrent's source.</summary>
    public bool Add()
    {
        var (source, folder) = (_source.Trim(), _folder.Trim());
        if (_torrents.Classify(source) == TorrentSourceKind.Invalid)
        {
            Status = "That is not a magnet link, a .torrent file or a URL.";
            return false;
        }
        Source = string.Empty;
        CloseAdd();
        Status = "Adding the torrent…";
        Apply(async () =>
        {
            await _torrents.AddAsync(source, folder.Length > 0 ? folder : null);
            return "Added. It starts at once.";
        });
        return true;
    }

    public void PauseOrResume()
    {
        if (_current?.Item is not { } item)
        {
            return;
        }
        var resume = item.Status is TorrentStatus.Paused or TorrentStatus.Stopped;
        Status = resume ? $"Resuming \"{item.Name}\"…" : $"Pausing \"{item.Name}\"…";
        Apply(async () =>
        {
            await (resume ? _torrents.ResumeAsync(item.Id) : _torrents.PauseAsync(item.Id));
            return resume ? $"Resumed \"{item.Name}\"." : $"Paused \"{item.Name}\".";
        });
    }

    public void AskRemove()
    {
        if (_current?.Item is { } item)
        {
            _removing = item;
            Status = $"Remove \"{item.Name}\"? y keeps the downloaded files, w deletes them too, anything else cancels.";
            OnPropertyChanged(nameof(IsAsking));
            OnPropertyChanged(nameof(Hint));
        }
    }

    public void Answer(char key)
    {
        if (_removing is not { } item)
        {
            return;
        }
        _removing = null;
        OnPropertyChanged(nameof(IsAsking));
        OnPropertyChanged(nameof(Hint));
        Status = string.Empty;
        if (char.ToLowerInvariant(key) is 'y' or 'w')
        {
            var data = char.ToLowerInvariant(key) == 'w';
            Status = $"Removing \"{item.Name}\"…";
            Apply(async () =>
            {
                await _torrents.RemoveAsync(item.Id, data);
                return data ? $"Removed \"{item.Name}\" and its files." : $"Removed \"{item.Name}\".";
            });
        }
    }

    public void Tick()
    {
        var done = _change is { IsCompleted: true } change ? change : null;
        if (done is not null)
        {
            _change = null;
            var message = done.IsFaulted ? done.Exception!.GetBaseException().Message : done.Result;
            if (message.Length > 0)
            {
                Status = message;
            }
        }
        // The speeds move on their own, so the list is read again about twice a second.
        if (done is null && Environment.TickCount64 - _read < 500)
        {
            return;
        }
        _read = Environment.TickCount64;
        IReadOnlyList<TorrentRow> rows = [.. _torrents.Snapshot().Select(item => new TorrentRow(item))];
        if (rows.SequenceEqual(_rows))
        {
            return;
        }
        var keep = _current?.Item.Id;
        Rows = rows;
        Current = rows.FirstOrDefault(row => row.Item.Id == keep) ?? rows.FirstOrDefault();
    }

    /// <summary>The bar of the progress: filled with # up to the percentage, the rest dashes, in brackets.</summary>
    private static string ProgressBar(double percent, int width)
    {
        int filled = (int)Math.Round(Math.Clamp(percent, 0, 100) / 100 * (width - 2));
        return "[" + new string('#', filled) + new string('-', width - 2 - filled) + "]";
    }

    private void Apply(Func<Task<string>> change)
    {
        // Changes follow one another, so a second key is not lost while the first one works.
        var before = _change ?? Task.FromResult(string.Empty);
        _change = Task.Run(async () =>
        {
            await before;
            return await change();
        });
    }
}
