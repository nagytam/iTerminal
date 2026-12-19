using iTerminal.Application.Formats.Csv;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// F3 on a file of a known format: its sections, one shown at a time. Left and Right change section, the arrows and Page keys scroll,
/// Shift+Left and Shift+Right scroll sideways. Reading runs on background tasks.
/// </summary>
public sealed class FormatViewerModel : ObservableModel
{
    public const string Footer = "Left/Right section  Shift+Left/Right sideways  F7 find  F2 export  -/+ fold";

    private readonly Dictionary<int, IReadOnlyList<string>> _loaded = [];
    private IReadOnlyList<FormatSection> _sections = [];
    private IReadOnlyList<string> _lines = [];
    private string _heading = "Reading…";
    private Task<IReadOnlyList<FormatSection>>? _open;
    private Task<IReadOnlyList<string>>? _load;
    private Task<string>? _export;
    private int _loading;
    private readonly HashSet<int> _failed = [];
    private int _section;
    private int _top;
    private int _left;
    private string _search = string.Empty;
    private int _depth = int.MaxValue;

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
            (_top, _left, _depth) = (0, 0, int.MaxValue);
            Show();
        }
    }

    public void Scroll(int lines)
    {
        var count = Visible().Count;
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
        if (_search.Length == 0 || Visible() is not { Count: > 0 } all)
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

    /// <summary>
    /// "-" and "+": hides the lines indented deeper than a level, as folding every block below it does, or shows one level more.
    /// </summary>
    public void Fold(int step)
    {
        if (!_loaded.TryGetValue(_section, out var all) || all.Count == 0)
        {
            return;
        }
        var deepest = all.Max(Depth);
        var depth = Math.Clamp(Math.Min(_depth, deepest) + step, 0, deepest);
        _depth = depth == deepest ? int.MaxValue : depth;
        _top = 0;
        Show();
    }

    /// <summary>
    /// F2: writes the section to a new file. A table is written as CSV, JSON or XML by the name's extension; anything else as text. An
    /// existing file is left alone.
    /// </summary>
    public void Export(string target, ITableExporter tables)
    {
        if (_sections.Count == 0 || !_loaded.TryGetValue(_section, out var lines) || _export is not null)
        {
            return;
        }
        var data = _sections[_section].Data;
        TableExportFormat? format = System.IO.Path.GetExtension(target).ToLowerInvariant() switch
        {
            ".csv" => TableExportFormat.Csv,
            ".json" => TableExportFormat.Json,
            ".xml" => TableExportFormat.Xml,
            _ => null,
        };
        _export = Task.Run(() =>
        {
            var text = data is not null && format is { } chosen
                ? tables.Build(chosen, data().Headers, data().Rows)
                : string.Join(Environment.NewLine, lines);
            using var writer = new StreamWriter(new FileStream(target, FileMode.CreateNew));
            writer.Write(text);
            return $"Written to {System.IO.Path.GetFileName(target)}.";
        });
    }

    private static int Depth(string line) => (line.Length - line.TrimStart(' ').Length) / 2;

    private IReadOnlyList<string> Visible() => !_loaded.TryGetValue(_section, out var all) ? []
        : _depth == int.MaxValue ? all
        : [.. all.Where(line => Depth(line) <= _depth)];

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
        if (_export is { IsCompleted: true } exported)
        {
            _export = null;
            Heading = exported.IsCompletedSuccessfully ? exported.Result : exported.Exception?.GetBaseException().Message ?? "Cancelled.";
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
        if (_loaded.ContainsKey(_section))
        {
            var all = Visible();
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
