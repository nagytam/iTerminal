using iConsole.Data;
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
    private bool _relative = true;
    private string _status = "Looking at the link…";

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

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    /// <summary>Whether this name can be edited at all, once the disk has answered.</summary>
    public bool IsEditable => _info is { } info && (info.IsSymbolic || (info.NameCount > 1 && !info.IsFolder));

    /// <summary>The key hints, in the key bar as the original shows them.</summary>
    public static readonly (string Key, string Description)[] KeyHints =
    [
        ("Enter", "Save"), ("Tab", "Next"), ("Space", "Tick"), ("Esc", "Cancel"),
    ];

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
            Status = $"Could not look at it: {_inspection.Exception?.GetBaseException().Message}";
            return;
        }
        var info = _inspection.Result;
        _info = info;
        if (info.IsSymbolic)
        {
            Target = info.SymbolicTarget!;
            Hard = false;
            Relative = !Path.IsPathRooted(info.SymbolicTarget);
            Status = $"A symbolic link to {info.SymbolicTarget}.";
        }
        else if (info.NameCount > 1 && !info.IsFolder)
        {
            Hard = true;
            Status = $"A file with {info.NameCount} names: this one can be pointed at another file.";
        }
        else
        {
            Status = "Not a link: a file with only one name would lose its data if pointed elsewhere.";
        }
    }

    /// <summary>The replacement to make, or null with the reason in <see cref="Status"/>.</summary>
    public (LinkKind Kind, string Target, bool Relative)? Validate()
    {
        if (!IsEditable)
        {
            return null;
        }
        var target = _target.Trim();
        if (target.Length == 0)
        {
            Status = "Type where the link should lead.";
            return null;
        }
        var folder = Path.GetDirectoryName(LinkPath) ?? string.Empty;
        var resolved = Path.GetFullPath(Path.IsPathRooted(target) ? target : Path.Combine(folder, target));
        if (!File.Exists(resolved) && !Directory.Exists(resolved))
        {
            Status = $"{target} does not exist.";
            return null;
        }
        if (_hard && Directory.Exists(resolved))
        {
            Status = "A hard link leads to a file, not a folder.";
            return null;
        }
        return (_hard ? LinkKind.Hard : LinkKind.Symbolic, resolved, _relative);
    }

    public Task SaveAsync((LinkKind Kind, string Target, bool Relative) change) => _links.ReplaceAsync(change.Kind, LinkPath, change.Target, change.Relative);
}
