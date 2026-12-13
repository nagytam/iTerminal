using iConsole.Data;
using iTerminal.Application.Services;
using iTerminal.Presentation.Model;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One place of a page.</summary>
public sealed record PlaceRow(string Text, string Location)
{
    public override string ToString() => Text;
}

/// <summary>
/// Ctrl+F1: where to go. Pages of places — favourites, drives, history, the special folders, the folders under the current one, and a
/// path typed in the box — chosen with Left/Right. Enter goes there; on the favourites page Ins adds the current folder and Del asks and
/// removes one. The network and remote pages of the original are in the connection dialogs.
/// </summary>
public sealed class FolderSelectorModel : ObservableModel
{
    public const string Footer = "Enter go  ←/→ page  Ins favourite  Del remove  Esc cancel";

    private const string FavouritesKey = "Favourites";

    private static readonly string[] Pages = ["Favourites", "Drives", "History", "Places", "Tree", "Path"];

    private readonly ISettingsService _settings;
    private readonly FolderHistoryService _history;
    private readonly DriveInfoModel _drives;
    private readonly string _current;
    private IReadOnlyList<PlaceRow> _rows = [];
    private PlaceRow? _row;
    private int _page;
    private string _path;
    private string _status = string.Empty;
    private PlaceRow? _removing;
    private string _treeRoot;
    private Task<IReadOnlyList<PlaceRow>>? _tree;

    public FolderSelectorModel(ISettingsService settings, FolderHistoryService history, DriveInfoModel drives, string current)
    {
        _settings = settings;
        _history = history;
        _drives = drives;
        _current = current;
        _treeRoot = current;
        _path = current;
        Fill();
    }

    public string Heading => string.Join("  ", Pages.Select((name, index) => index == _page ? $"[{name}]" : name));

    public IReadOnlyList<PlaceRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public PlaceRow? Current { get => _row; set => Set(ref _row, value); }

    public string Path { get => _path; set => Set(ref _path, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsAsking => _removing is not null;

    public bool IsPathPage => _page == Pages.Length - 1;

    public void Switch(int step)
    {
        _page = (_page + step + Pages.Length) % Pages.Length;
        _treeRoot = _current;
        OnPropertyChanged(nameof(Heading));
        Status = string.Empty;
        Fill();
    }

    public void AddFavourite()
    {
        if (_page != 0)
        {
            return;
        }
        var all = Favourites();
        if (!all.Contains(_current, StringComparer.Ordinal))
        {
            all.Add(_current);
            _settings.Set(FavouritesKey, FolderListCodec.Join(all));
        }
        Fill();
    }

    public void AskRemove()
    {
        if (_page == 0 && _row is { } row)
        {
            _removing = row;
            Status = $"Remove {row.Location} from the favourites? (y/n)";
        }
    }

    public void Answer(bool yes)
    {
        if (_removing is not { } row)
        {
            return;
        }
        _removing = null;
        Status = string.Empty;
        if (yes)
        {
            var all = Favourites();
            all.Remove(row.Location);
            _settings.Set(FavouritesKey, FolderListCodec.Join(all));
            Fill();
        }
    }

    /// <summary>Space on the tree page: shows the folders under the highlighted one.</summary>
    public void Expand()
    {
        if (Pages[_page] == "Tree" && _row is { } row)
        {
            _treeRoot = row.Location;
            Fill();
        }
    }

    /// <summary>The URL Enter goes to, or null with the reason in <see cref="Status"/>.</summary>
    public Url? Validate()
    {
        var target = new LocationModel(_current) { Location = IsPathPage ? _path : _row?.Location ?? string.Empty };
        var url = target.Validate();
        if (url is null)
        {
            Status = target.Error;
        }
        return url;
    }

    public void Tick()
    {
        if (_tree is { IsCompleted: true } done)
        {
            _tree = null;
            if (Pages[_page] == "Tree")
            {
                Show(done.IsCompletedSuccessfully ? done.Result : []);
                if (_rows.Count == 0)
                {
                    Status = "There are no folders here.";
                }
            }
        }
    }

    private List<string> Favourites() =>
        [.. FolderListCodec.Split(_settings.Get(FavouritesKey) ?? string.Empty).Where(each => !string.IsNullOrWhiteSpace(each))];

    private void Fill()
    {
        _tree = null;
        switch (Pages[_page])
        {
            case "Favourites":
                Show([.. Favourites().Select(each => new PlaceRow(each, each))]);
                break;
            case "Drives":
                Show([.. _drives.Drives.AsSnapshot().Select(drive => new PlaceRow($"{drive.Name}  {drive.Url.FullUrl}", drive.Url.FullUrl))]);
                break;
            case "History":
                Show([.. _history.History.AsSnapshot().Select(each => new PlaceRow(each, each))]);
                break;
            case "Places":
                Show(SpecialFolders());
                break;
            case "Tree":
                Show([]);
                var root = _treeRoot;
                // A folder on a slow disk or share must not hold up the key.
                _tree = Task.Run<IReadOnlyList<PlaceRow>>(() =>
                    [.. Directory.EnumerateDirectories(new Url(root).Path).Order(StringComparer.OrdinalIgnoreCase)
                        .Select(folder => new PlaceRow(System.IO.Path.GetFileName(folder) + "/", folder))]);
                break;
            default:
                Show([]);
                break;
        }
    }

    private void Show(IReadOnlyList<PlaceRow> rows)
    {
        Rows = rows;
        _row = rows.FirstOrDefault();
        OnPropertyChanged(nameof(Current));
    }

    private static List<PlaceRow> SpecialFolders()
    {
        var folders = new[]
        {
            Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments,
            Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyVideos,
            Environment.SpecialFolder.ApplicationData,
        }.Select(Environment.GetFolderPath).Append(System.IO.Path.GetTempPath());
        return [.. folders.Where(each => !string.IsNullOrWhiteSpace(each)).Distinct(StringComparer.OrdinalIgnoreCase).Select(each => new PlaceRow(each, each))];
    }
}
