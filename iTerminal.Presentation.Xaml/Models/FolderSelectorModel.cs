using iConsole.Data;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Remote;
using iTerminal.Domain.Model;
using iTerminal.Domain.Model.Remote;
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
/// removes one. The SSH page connects to a typed user@host, the servers page lists the saved connections (Ins adds one) and the network
/// page opens the network browser.
/// </summary>
public sealed class FolderSelectorModel : ObservableModel
{
    /// <summary>The key hints, in the key bar as the original shows them.</summary>
    public static readonly (string Key, string Description)[] KeyHints =
    [
        ("Enter", "Go"), ("Up/Down", "Move"), ("Ctrl+Up/Down", "Page"), ("F1", "Help"), ("Esc", "Cancel"),
    ];

    /// <summary>Names of the nine pages, as the original numbers them: 0-Favourites to 8-FTP/SFTP.</summary>
    private static readonly string[] PageNames = ["Favourites", "Drives", "Recent", "Places", "Folder Tree", "SSH", "Path", "SMB", "FTP/SFTP"];

    private const string Browse = "browse:";

    private const string FavouritesKey = "Favourites";

    // The ids of the pages in the order of PageNames: the same pages, numbered as the original numbers them.
    private static readonly string[] Pages = ["Favourites", "Drives", "History", "Places", "Tree", "SSH", "Path", "Network", "Servers"];

    private readonly ISettingsService _settings;
    private readonly FolderHistoryService _history;
    private readonly DriveInfoModel _drives;
    private readonly IRemoteConnectionService _connections;
    private readonly string _current;
    private IReadOnlyList<PlaceRow> _rows = [];
    private PlaceRow? _row;
    private int _page;
    private string _path;
    private string _status = string.Empty;
    private PlaceRow? _removing;
    private string _treeRoot;
    private Task<IReadOnlyList<PlaceRow>>? _tree;

    public FolderSelectorModel(ISettingsService settings, FolderHistoryService history, DriveInfoModel drives, IRemoteConnectionService connections, string current)
    {
        _settings = settings;
        _history = history;
        _drives = drives;
        _connections = connections;
        _current = current;
        _treeRoot = current;
        _path = current;
        Fill();
    }

    /// <summary>Whether the Favourites page is showing: only there are the favourite buttons offered.</summary>
    public bool IsFavouritesPage => Pages[_page] == "Favourites";

    /// <summary>The list's empty text: on the Favourites page, what adding one does, as the original's says.</summary>
    public string EmptyText => Pages[_page] == "Favourites" ? "No favourites yet — Add to favourites saves the folder the panel is showing." : string.Empty;

    /// <summary>
    /// The strip of pages down the left, as the original draws it: a box 19 cells wide, a row per page with its number and name, the
    /// selected page marked with &lt; and &gt;, a rule between the rows and the box closed at the bottom. Below the box the lines are
    /// empty but for the box's sides, as the original's empty rows are.
    /// </summary>
    public IReadOnlyList<string> Strip
    {
        get
        {
            const string rule = "═══════════════════";
            var lines = new List<string>(StripRows) { "╔" + rule[..17] + "╗" };
            for (var index = 0; index < PageNames.Length; index++)
            {
                var label = index == _page
                    ? $"< {index}-{PageNames[index]}".PadRight(16) + ">"
                    : $"  {index}-{PageNames[index]}".PadRight(17);
                lines.Add("║" + label + "║");
                lines.Add(index == PageNames.Length - 1 ? "╚" + rule[..17] + "╝" : "╠" + rule[..17] + "╣");
            }
            while (lines.Count < StripRows)
            {
                lines.Add("║" + new string(' ', 17) + "║");
            }
            return lines;
        }
    }

    /// <summary>The rows the strip is drawn over: the box and the empty rows below it, enough for any dialog height.</summary>
    private const int StripRows = 60;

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

    public string Status
    {
        get => _status;
        private set
        {
            Set(ref _status, value);
            OnPropertyChanged(nameof(HasStatus));
        }
    }

    /// <summary>Whether a line of status is up: the error or the question under the box, which takes a row only then.</summary>
    public bool HasStatus => _status.Length > 0;

    /// <summary>The button under the list on the pages that are not the favourites: what its Enter does, as the original labels it.</summary>
    public bool ShowsGoButton => !IsFavouritesPage;

    /// <summary>The title of that button, which names what the page selects.</summary>
    public string GoTitle => Pages[_page] switch
    {
        "Drives" => "Select drive",
        "SSH" => "Connect",
        "Path" => "Go",
        "Network" => "Browse",
        _ => "Select folder",
    };

    public bool IsAsking => _removing is not null;

    /// <summary>Whether the page is one where the text is typed: a path, or an SSH host.</summary>
    public bool IsBoxPage => Pages[_page] is "Path" or "SSH";

    public bool IsServersPage => Pages[_page] == "Servers";

    public bool WantsNetworkBrowser => Pages[_page] == "Network" && _row?.Location == Browse;

    public string BoxLabel => Pages[_page] == "SSH" ? "SSH username@host" : "Path or URL";

    public bool IsSshPage => Pages[_page] == "SSH";

    public void Switch(int step) => GoToPage((_page + step + Pages.Length) % Pages.Length);

    public void GoToPage(int page)
    {
        _page = Math.Clamp(page, 0, Pages.Length - 1);
        _removing = null;
        _treeRoot = _current;
        Path = Pages[_page] == "SSH" ? string.Empty : _current;
        OnPropertyChanged(nameof(Strip));
        OnPropertyChanged(nameof(EmptyText));
        OnPropertyChanged(nameof(IsFavouritesPage));
        OnPropertyChanged(nameof(BoxLabel));
        OnPropertyChanged(nameof(IsBoxPage));
        OnPropertyChanged(nameof(ShowsGoButton));
        OnPropertyChanged(nameof(GoTitle));
        Status = string.Empty;
        Fill();
    }

    /// <summary>Tab in the box: the rest of the first folder, or SSH host, visited before that starts with what is typed.</summary>
    public bool Complete()
    {
        var typed = _path;
        if (typed.Length == 0)
        {
            return false;
        }
        // The history holds URLs; a local folder is also offered as the path one would type.
        var visited = _history.History.AsSnapshot().SelectMany(each => new[] { each, new Url(each).Path });
        if (IsSshPage)
        {
            visited = visited.Where(each => each.StartsWith(Container.SSH, StringComparison.OrdinalIgnoreCase)).Select(each => each[Container.SSH.Length..]);
        }
        var found = visited.FirstOrDefault(each => each.Length > typed.Length && each.StartsWith(typed, StringComparison.OrdinalIgnoreCase));
        if (found is null)
        {
            return false;
        }
        Path = found;
        return true;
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
        if (Pages[_page] == "SSH")
        {
            var host = _path.Trim();
            if (host.Length == 0)
            {
                Status = "Type user@host.";
                return null;
            }
            host = host.StartsWith(Container.SSH, StringComparison.OrdinalIgnoreCase) ? host[Container.SSH.Length..] : host;
            return new Url(Container.SSH + (host.Contains('/') ? host : host + "/"));
        }
        if (IsServersPage)
        {
            return _row is null ? null : new Url(_row.Location);
        }
        var target = new LocationModel(_current) { Location = IsBoxPage ? _path : _row?.Location ?? string.Empty };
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

    /// <summary>Reads the page again, after a server was added.</summary>
    public void Reload() => Fill();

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
            case "Servers":
                // The FTP/SFTP page: only the FTP and SSH connections, the SSH ones as SFTP, sorted by host, as the original lists them.
                Show([.. _connections.GetAll()
                    .Where(each => each.Protocol is RemoteProtocol.Ftp or RemoteProtocol.Ssh)
                    .OrderBy(each => each.Host, StringComparer.OrdinalIgnoreCase)
                    .Select(each => new PlaceRow($"{(each.Protocol == RemoteProtocol.Ftp ? "FTP  " : "SFTP ")} {(each.Name.Length > 0 ? each.Name : each.Host)}  {each.DriveUrl}", each.DriveUrl))]);
                break;
            case "Network":
                Show([new PlaceRow("Browse the network…", Browse)]);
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
