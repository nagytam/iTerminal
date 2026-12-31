using iConsole.Data;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Remote;
using iTerminal.Domain.Model;
using iTerminal.Domain.Model.Remote;
using iTerminal.Presentation.Model;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One place of a page. A disabled row (a cloud drive that is not signed in) is listed but cannot be gone to.</summary>
public sealed record PlaceRow(string Text, string Location, bool Enabled = true)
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
    /// <summary>The key hints, in the key bar.</summary>
    public static readonly (string Key, string Description)[] KeyHints =
    [
        ("Enter", "Go"), ("Up/Down", "Move"), ("Ctrl+Up/Down", "Page"), ("F1", "Help"), ("Esc", "Cancel"),
    ];

    /// <summary>Names of the nine pages: 0-Favourites to 8-FTP/SFTP.</summary>
    private static readonly string[] PageNames = ["Favourites", "Drives", "Recent", "Places", "Folder Tree", "SSH", "Path", "SMB", "FTP/SFTP"];

    private const string Browse = "browse:";

    private const string FavouritesKey = "Favourites";

    // The ids of the pages in the order of PageNames: the same pages, with the same numbers.
    private static readonly string[] Pages = ["Favourites", "Drives", "History", "Places", "Tree", "SSH", "Path", "Network", "Servers"];

    /// <summary>The placeholder of the Path box and of the SSH box, shown while the box is empty.</summary>
    private const string PathPlaceholder = "e.g. /home/me, C:\\Users, ssh://host/path";

    private const string SshPlaceholder = "user@host";

    /// <summary>The most suggestions the Path page's box lists, as the completion list shows a few at a time.</summary>
    private const int MaxSuggestions = 5;

    /// <summary>The special folders of the Places page, in a fixed order. Each is resolved on its own: a folder the platform
    /// does not have is empty and is left out.</summary>
    private static readonly Environment.SpecialFolder[] SpecialFolders =
    [
        Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyMusic,
        Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.Desktop,
        Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.LocalApplicationData,
        Environment.SpecialFolder.CommonDesktopDirectory, Environment.SpecialFolder.CommonPictures, Environment.SpecialFolder.CommonVideos,
        Environment.SpecialFolder.Recent,
    ];

    /// <summary>The app's own drives, listed after the special folders on the Places page.</summary>
    private static readonly string[] VirtualDrives =
    [
        Container.MEMORY_DRIVE, Container.MUSIC_CATALOG, Container.MUSIC_PLAYLIST, Container.DOCKER, Container.GIT,
        Container.SEARCH_RESULTS, Container.RECYCLE, Container.MTP, Container.S3, Container.ONEDRIVE, Container.GOOGLE_DRIVE,
        Container.DROPBOX, Container.AZURE_BLOB, Container.OBEX,
    ];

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

    /// <summary>The list's empty text, as the pages show it: on the Favourites page what adding one does, on the FTP/SFTP
    /// page how to add a server, and on the Drives page whether the drives are still being read.</summary>
    public string EmptyText => Pages[_page] switch
    {
        "Favourites" => " No favourites yet — Add to favourites saves the folder the panel is showing.",
        "Servers" => " No FTP or SFTP servers are saved. Press N to add one.",
        "Drives" => _drives.IsLoaded ? " No drives found." : " Reading the drives…",
        _ => string.Empty,
    };

    /// <summary>
    /// The strip of pages down the left, as it is drawn: a box 19 cells wide, a row per page with its number and name, the
    /// selected page marked with &lt; and &gt;, a rule between the rows and the box closed at the bottom. Below the box the lines are
    /// empty but for the box's sides.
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

    /// <summary>The text of the Path or SSH box. Set from the page's own list only when the page is changed, never from the list.</summary>
    public string Path
    {
        get => _path;
        set
        {
            if (Set(ref _path, value))
            {
                OnPropertyChanged(nameof(Suggestions));
            }
        }
    }

    /// <summary>The suggestion list under the Path box: the visited places the typed text starts or continues, as the list shows them while
    /// the text is typed. Empty on every other page and while nothing is typed.</summary>
    public IReadOnlyList<string> Suggestions
    {
        get
        {
            var typed = _path.Trim();
            if (!IsPathPage || typed.Length == 0)
            {
                return [];
            }
            return [.. _history.History.AsSnapshot()
                .Where(each => each.Contains(typed, StringComparison.OrdinalIgnoreCase) && !string.Equals(each, typed, StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(MaxSuggestions)
                // Matched as stored; drawn masked, so a password in a remembered URL is not shown.
                .Select(each => Url.RedactCredentials(each))];
        }
    }

    /// <summary>Whether the page is the Path page: its box holds a path or URL, under which the suggestion list is drawn.</summary>
    public bool IsPathPage => Pages[_page] == "Path";

    /// <summary>Whether the page's list is drawn: every page but the Path page, whose list is the suggestion box.</summary>
    public bool ShowsList => !IsPathPage;

    /// <summary>The placeholder of the box: the example of a path, or the form of an SSH host.</summary>
    public string Placeholder => Pages[_page] == "SSH" ? SshPlaceholder : PathPlaceholder;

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

    /// <summary>The button under the list on the pages that are not the favourites: what its Enter does, as its label says.</summary>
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

    /// <summary>Whether the New server button is offered: the FTP/SFTP page only.</summary>
    public bool ShowsNewServerButton => IsServersPage;

    public bool WantsNetworkBrowser => Pages[_page] == "Network" && _row?.Location == Browse;

    public string BoxLabel => Pages[_page] == "SSH" ? "SSH username@host" : "Path or URL";

    public bool IsSshPage => Pages[_page] == "SSH";

    public void Switch(int step) => GoToPage((_page + step + Pages.Length) % Pages.Length);

    public void GoToPage(int page)
    {
        _page = Math.Clamp(page, 0, Pages.Length - 1);
        _removing = null;
        _treeRoot = _current;
        // The box starts empty on every page; its placeholder shows the example.
        Path = string.Empty;
        OnPropertyChanged(nameof(Strip));
        OnPropertyChanged(nameof(EmptyText));
        OnPropertyChanged(nameof(IsFavouritesPage));
        OnPropertyChanged(nameof(BoxLabel));
        OnPropertyChanged(nameof(Placeholder));
        OnPropertyChanged(nameof(IsBoxPage));
        OnPropertyChanged(nameof(IsPathPage));
        OnPropertyChanged(nameof(ShowsList));
        OnPropertyChanged(nameof(ShowsNewServerButton));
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
        if (Pages[_page] == "Drives" && _row is { Enabled: false })
        {
            // A drive that is not signed in is listed grey and cannot be gone to.
            return null;
        }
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
        // The drives are read in the background: the empty text says so until they are.
        OnPropertyChanged(nameof(EmptyText));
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
                // The drives that can be gone to come first, then by name. A drive's row is the text its list line shows.
                Show([.. _drives.Drives.AsSnapshot()
                    .OrderBy(drive => !drive.IsEnabled).ThenBy(drive => drive.Name)
                    .Select(drive => new PlaceRow(drive.Name ?? string.Empty, drive.Url.FullUrl, drive.IsEnabled))]);
                break;
            case "History":
                // The label is masked; the row's location stays as stored, so the entry still opens with its password.
                Show([.. _history.History.AsSnapshot().Select(each => new PlaceRow(PlaceLabel(Url.RedactCredentials(each)), each))]);
                break;
            case "Places":
                Show(SpecialFolderRows());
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
                // The FTP/SFTP page: only the FTP and SSH connections, the SSH ones as SFTP, sorted by host.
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

    /// <summary>The Places page: the operating system's folders, the temporary folder and the app's own drives. A place listed twice (two special
    /// folders that resolve to one path) is listed once.</summary>
    private static List<PlaceRow> SpecialFolderRows()
    {
        List<string> places = [];
        foreach (var folder in SpecialFolders)
        {
            string? path = null;
            try
            {
                path = Environment.GetFolderPath(folder);
            }
            catch (Exception)
            {
                // A folder this platform cannot resolve is simply not a place to offer.
            }
            places.Add(path ?? string.Empty);
        }
        try
        {
            places.Add(System.IO.Path.GetTempPath());
        }
        catch (Exception)
        {
            // The failure leaves nothing to offer: the temporary folder is left out.
        }
        places.AddRange(VirtualDrives);
        return [.. places
            .Where(each => !string.IsNullOrWhiteSpace(each))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(each => new PlaceRow(PlaceLabel(each), each))];
    }

    /// <summary>The text of a row that names a folder by its path: the folder's own name, two spaces, then the path, so Documents and Downloads
    /// are told apart. A root and an app drive's URL have no folder name and are shown as they are.</summary>
    internal static string PlaceLabel(string place)
    {
        var path = FilePathOf(place);
        if (path.Contains("://", StringComparison.Ordinal) || System.IO.Path.GetPathRoot(path) == path)
        {
            return path;
        }
        var name = System.IO.Path.GetFileName(path.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar));
        return string.IsNullOrEmpty(name) ? path : $"{name}  {path}";
    }

    /// <summary>The local path a file:// URL names (percent-decoded, as the OS writes it); anything else is returned unchanged.</summary>
    private static string FilePathOf(string place)
    {
        if (!place.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            return place;
        }
        try
        {
            return new Uri(place).LocalPath;
        }
        catch (UriFormatException)
        {
            return place;
        }
    }
}
