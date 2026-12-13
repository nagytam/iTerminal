namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// F3 on a file of a known format: its sections, one shown at a time. Left and Right change section, the arrows and Page keys scroll,
/// Shift+Left and Shift+Right scroll sideways. Reading runs on background tasks.
/// </summary>
public sealed class FormatViewerModel : ObservableModel
{
    public const string Footer = "Left/Right section  Shift+Left/Right sideways  F7 find  F3 next  Esc close";

    private readonly Dictionary<int, IReadOnlyList<string>> _loaded = [];
    private IReadOnlyList<FormatSection> _sections = [];
    private IReadOnlyList<string> _lines = [];
    private string _heading = "Reading…";
    private Task<IReadOnlyList<FormatSection>>? _open;
    private Task<IReadOnlyList<string>>? _load;
    private int _loading;
    private readonly HashSet<int> _failed = [];
    private int _section;
    private int _top;
    private int _left;
    private string _search = string.Empty;

    public FormatViewerModel(Func<Task<IReadOnlyList<FormatSection>>> open) => _open = Task.Run(open);

    public string Heading { get => _heading; private set => Set(ref _heading, value); }

    public IReadOnlyList<string> Lines
    {
        get => _lines;
        private set
        {
            _lines = value;
            OnPropertyChanged(nameof(Lines));
        }
    }

    public void Section(int step)
    {
        if (_sections.Count > 0)
        {
            _section = (_section + step + _sections.Count) % _sections.Count;
            (_top, _left) = (0, 0);
            Show();
        }
    }

    public void Scroll(int lines)
    {
        var count = _loaded.TryGetValue(_section, out var all) ? all.Count : 0;
        _top = (int)Math.Clamp((long)_top + lines, 0, Math.Max(0, count - 1));
        Show();
    }

    public void Sideways(int columns)
    {
        _left = Math.Max(0, _left + columns);
        Show();
    }

    /// <summary>F7: finds a text in the section shown, from the top line on.</summary>
    public void Find(string text)
    {
        _search = text;
        Jump(_top);
    }

    /// <summary>F3: the next line with the text, starting again at the first after the last.</summary>
    public void FindNext() => Jump(_top + 1);

    private void Jump(int from)
    {
        if (_search.Length == 0 || !_loaded.TryGetValue(_section, out var all) || all.Count == 0)
        {
            return;
        }
        for (var i = 0; i < all.Count; i++)
        {
            var at = (from + i) % all.Count;
            var column = all[at].IndexOf(_search, StringComparison.OrdinalIgnoreCase);
            if (column >= 0)
            {
                _top = at;
                _left = column < 60 ? 0 : column - 20;
                Show();
                return;
            }
        }
        Heading = $"'{_search}' is not in this section.";
    }

    public void Tick()
    {
        if (_open is { IsCompleted: true } opened)
        {
            _open = null;
            if (opened.IsCompletedSuccessfully)
            {
                _sections = opened.Result;
                if (_sections.Count == 0)
                {
                    Heading = "The file holds nothing to show.";
                }
                Show();
            }
            else
            {
                Heading = opened.Exception?.GetBaseException().Message ?? "Cancelled.";
            }
        }
        if (_load is { IsCompleted: true } loaded)
        {
            _load = null;
            _loaded[_loading] = loaded.IsCompletedSuccessfully
                ? loaded.Result
                : [loaded.Exception?.GetBaseException().Message ?? "Cancelled."];
            if (!loaded.IsCompletedSuccessfully)
            {
                _failed.Add(_loading);
            }
            Show();
        }
    }

    private void Show()
    {
        if (_sections.Count == 0)
        {
            return;
        }
        var name = $"{_sections[_section].Name}  ({_section + 1}/{_sections.Count})";
        if (_loaded.TryGetValue(_section, out var all))
        {
            Heading = _failed.Contains(_section) ? $"{name}  could not be read" : name;
            Lines = [.. all.Skip(_top).Take(200).Select(line => _left < line.Length ? line[_left..] : string.Empty)];
            return;
        }
        Heading = $"{name}  reading…";
        Lines = [];
        if (_load is null)
        {
            _loading = _section;
            _load = Task.Run(_sections[_section].Load);
        }
    }
}
