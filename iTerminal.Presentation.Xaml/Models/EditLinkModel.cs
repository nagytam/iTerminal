using iConsole.Data;
using iConsole.Helper;
using iTerminal.Application.Services.Links;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Ctrl+Shift+L: changes where an existing link leads (<see cref="ILinkService"/>). A symbolic link gets a new target, written relative or
/// absolute, or becomes a hard link; a file with other names (a hard link) can have this name pointed at another file, or turned into a
/// symbolic link. A file with only one name is refused: pointing it elsewhere would lose its data. The disk is asked on a background task.
/// </summary>
public sealed class EditLinkModel : ObservableModel
{
    private readonly ILinkService _links;
    private readonly Task<LinkInfo> _inspection;
    private LinkInfo? _info;
    private string _target = string.Empty;
    private bool _hard;
    private bool _relative;
    private string _status = iConsole.Localization.UiText.Get("Msg.ReadingLink", "Reading the link…");
    private string _error = string.Empty;
    private int _wrapWidth = 80;

    public EditLinkModel(ILinkService links, string linkPath)
    {
        _links = links;
        LinkPath = linkPath;
        _inspection = Task.Run(() => links.InspectAsync(linkPath));
    }

    public string LinkPath { get; }

    /// <summary>The line under the target: which link this is, as the original shows it.</summary>
    public string LinkLine => $"link {LinkPath}";

    public string Target
    {
        get => _target;
        set => Set(ref _target, value ?? string.Empty);
    }

    public bool Hard
    {
        get => _hard;
        set => Set(ref _hard, value);
    }

    /// <summary>A symbolic link's target written relative to its folder.</summary>
    public bool Relative
    {
        get => _relative;
        set => Set(ref _relative, value);
    }

    /// <summary>The kind of link, as the original's line under the link: a symbolic link's target, or how many names a hard link has.</summary>
    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    /// <summary>The reason a change is refused, shown under the check boxes as the original's "Error: ..." lines.</summary>
    public string Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value.Length == 0 ? string.Empty : string.Format(iConsole.Localization.UiText.Get("Msg.ErrorPrefix", "Error: {0}"), value)))
            {
                RaiseErrorLines();
            }
        }
    }

    /// <summary>
    /// The width the error wraps to, set by the dialog when it is laid out. The original wraps the error over its three
    /// error rows at its field width, so a long reason reads on several rows.
    /// </summary>
    public int WrapWidth
    {
        get => _wrapWidth;
        set
        {
            if (Set(ref _wrapWidth, Math.Max(10, value)))
            {
                RaiseErrorLines();
            }
        }
    }

    /// <summary>The first row of <see cref="Error"/> when wrapped to <see cref="WrapWidth"/>; the three rows are the original's.</summary>
    public string ErrorLine1 => ErrorRow(0);

    /// <summary>The second row of the wrapped error.</summary>
    public string ErrorLine2 => ErrorRow(1);

    /// <summary>The third row of the wrapped error; a longer reason is cut here, as the original cuts it.</summary>
    public string ErrorLine3 => ErrorRow(2);

    private string ErrorRow(int index)
    {
        var lines = _error.WrapWords(WrapWidth);
        return index < lines.Count ? lines[index] : string.Empty;
    }

    private void RaiseErrorLines()
    {
        OnPropertyChanged(nameof(ErrorLine1));
        OnPropertyChanged(nameof(ErrorLine2));
        OnPropertyChanged(nameof(ErrorLine3));
    }

    /// <summary>Whether this name can be edited at all, once the disk has answered.</summary>
    public bool IsEditable => _info is { } info && (info.IsSymbolic || (info.NameCount > 1 && !info.IsFolder));

    /// <summary>On the idle passes: the link's present state, once the disk has answered.</summary>
    public void Tick()
    {
        if (_info is not null || !_inspection.IsCompleted)
        {
            return;
        }
        if (_inspection.IsFaulted)
        {
            _info = new LinkInfo(null, 1, false);
            Status = string.Empty;
            Error = _inspection.Exception?.GetBaseException().Message ?? string.Empty;
            return;
        }
        var info = _inspection.Result;
        _info = info;
        if (info.IsSymbolic)
        {
            Target = info.SymbolicTarget!;
            Hard = false;
            Relative = !Path.IsPathRooted(info.SymbolicTarget);
            Status = info.IsFolder ? iConsole.Localization.UiText.Get("Msg.SymlinkFolder", "A symbolic link to a folder.") : iConsole.Localization.UiText.Get("Msg.SymlinkFile", "A symbolic link to a file.");
        }
        else if (info.NameCount > 1 && !info.IsFolder)
        {
            Hard = true;
            Status = string.Format(iConsole.Localization.UiText.Get("Msg.HardLinkNames", "A hard link: this file has {0} names. Type the file this name should lead to."), info.NameCount);
        }
        else
        {
            Status = string.Empty;
            Error = info.IsFolder
                ? iConsole.Localization.UiText.Get("Link.FolderNotLink", "A folder is not a link.")
                : iConsole.Localization.UiText.Get("Link.NotALink", "This is not a link, and the file has no other name; pointing it elsewhere would lose it.");
        }
    }

    /// <summary>The replacement to make, or null with the reason in <see cref="Error"/>.</summary>
    public (LinkKind Kind, string Target, bool Relative)? Validate()
    {
        Error = string.Empty;
        if (!IsEditable)
        {
            return null;
        }
        var target = _target.Trim();
        if (target.Length == 0)
        {
            Error = iConsole.Localization.UiText.Get("Link.TypeLead", "Type where the link should lead.");
            return null;
        }
        var folder = Path.GetDirectoryName(LinkPath) ?? string.Empty;
        var resolved = Path.GetFullPath(Path.IsPathRooted(target) ? target : Path.Combine(folder, target));
        if (!File.Exists(resolved) && !Directory.Exists(resolved))
        {
            Error = $"{target} does not exist.";
            return null;
        }
        if (_hard && Directory.Exists(resolved))
        {
            Error = "A hard link leads to a file, not a folder.";
            return null;
        }
        return (_hard ? LinkKind.Hard : LinkKind.Symbolic, resolved, _relative);
    }

    public Task SaveAsync((LinkKind Kind, string Target, bool Relative) change) => _links.ReplaceAsync(change.Kind, LinkPath, change.Target, change.Relative);
}
