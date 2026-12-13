using iTerminal.Application.Services.Torrents;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One torrent: its name, state, progress and speeds.</summary>
public sealed record TorrentRow(TorrentItem Item)
{
    public override string ToString() =>
        $"{Item.Name,-28} {Item.Status,-11} {Item.Progress,6:0.0}%  ↓{Rate(Item.DownloadRate)} ↑{Rate(Item.UploadRate)}  {Item.Peers}p"
        + (Item.Error is { Length: > 0 } error ? $"  {error}" : string.Empty);

    private static string Rate(long bytes) => bytes >= 1_000_000 ? $"{bytes / 1_000_000.0:0.0}M" : $"{bytes / 1000}k";
}

/// <summary>
/// Ctrl+Shift+F1: the BitTorrent downloads. A adds a magnet link, a .torrent file or its address; Space pauses or resumes; Del asks and
/// removes (y keeps the files, w deletes them); O shows the save folder in the active panel. Every change runs on its own task.
/// </summary>
public sealed class TorrentsModel : ObservableModel
{
    public const string Footer = "A add  Space pause/resume  Del remove  O open folder  Esc close";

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
        }
    }

    public TorrentRow? Current { get => _current; set => Set(ref _current, value); }

    public string Source { get => _source; set => Set(ref _source, value); }

    public string Folder { get => _folder; set => Set(ref _folder, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsAsking => _removing is not null;

    /// <summary>Adds what is typed; false, with the reason, when it is not a torrent's source.</summary>
    public bool Add()
    {
        var (source, folder) = (_source.Trim(), _folder.Trim());
        if (_torrents.Classify(source) == TorrentSourceKind.Invalid)
        {
            Status = "Type a magnet link, a .torrent file or its web address.";
            return false;
        }
        Source = string.Empty;
        Status = "Adding…";
        Apply(async () =>
        {
            await _torrents.AddAsync(source, folder.Length > 0 ? folder : null);
            return "Added.";
        });
        return true;
    }

    public void PauseOrResume()
    {
        if (_current?.Item is not { } item)
        {
            return;
        }
        var resume = item.Status is TorrentStatus.Paused or TorrentStatus.Stopped or TorrentStatus.Error;
        Apply(async () =>
        {
            await (resume ? _torrents.ResumeAsync(item.Id) : _torrents.PauseAsync(item.Id));
            return resume ? $"Resumed {item.Name}." : $"Paused {item.Name}.";
        });
    }

    public void AskRemove()
    {
        if (_current?.Item is { } item)
        {
            _removing = item;
            Status = $"Remove {item.Name}? y keeps the files, w deletes them";
        }
    }

    public void Answer(char key)
    {
        if (_removing is not { } item)
        {
            return;
        }
        _removing = null;
        Status = string.Empty;
        if (char.ToLowerInvariant(key) is 'y' or 'w')
        {
            var data = char.ToLowerInvariant(key) == 'w';
            Apply(async () =>
            {
                await _torrents.RemoveAsync(item.Id, data);
                return data ? $"Removed {item.Name} and its files." : $"Removed {item.Name}; the files are kept.";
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
        // The speeds move on their own, so the list is read again about once a second.
        if (done is null && Environment.TickCount64 - _read < 1000)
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
        _current = rows.FirstOrDefault(row => row.Item.Id == keep) ?? rows.FirstOrDefault();
        OnPropertyChanged(nameof(Current));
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
