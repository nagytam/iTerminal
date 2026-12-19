using iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Documentation;
using iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Specs;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

/// <summary>One indented line of an outline, with the place it points to and the text shown under the list.</summary>
public sealed record OutlineRow(int Depth, string Name, string? Path, int Line, string Detail)
{
    public override string ToString() => new string(' ', Depth * 2) + Name;
}

/// <summary>An indented list read on a background task: the specs of a folder, or the documentation of its projects.</summary>
public sealed class OutlineModel : ObservableModel
{
    public const string Footer = "Enter open  Esc close";

    private IReadOnlyList<OutlineRow> _rows = [];
    private OutlineRow? _current;
    private string _status = "Reading…";
    private Task<IReadOnlyList<OutlineRow>>? _read;

    public OutlineModel(string title, Func<IReadOnlyList<OutlineRow>> read)
    {
        Title = title;
        _read = Task.Run(read);
    }

    public string Title { get; }

    public IReadOnlyList<OutlineRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public OutlineRow? Current
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                Status = value?.Detail ?? string.Empty;
            }
        }
    }

    public string Status { get => _status; private set => Set(ref _status, value); }

    /// <summary>Feature files, their scenarios and steps; a step says which method runs it.</summary>
    public static OutlineModel Specs(string folder) => new("Specs", () =>
    {
        var skipped = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "bin", "obj", ".git", "node_modules", "TestResults" };
        List<OutlineRow> rows = [];
        foreach (var feature in SpecWorkspaceScanner.Scan(folder, skipped, CancellationToken.None))
        {
            rows.Add(new OutlineRow(0, feature.Name, feature.Path, feature.Line, feature.RelativePath));
            Add(rows, feature.Path, feature.Items, 1);
        }
        return rows;

        static void Add(List<OutlineRow> rows, string path, IReadOnlyList<SpecItem> items, int depth)
        {
            foreach (var item in items)
            {
                var detail = item.Binding is { } binding ? $"{binding.Method} in {System.IO.Path.GetFileName(binding.Path)}" : string.Empty;
                rows.Add(new OutlineRow(depth, $"{item.Keyword} {item.Text}", path, item.Line, detail));
                Add(rows, path, item.Children, depth + 1);
            }
        }
    });

    /// <summary>The XML documentation each built project wrote.</summary>
    public static OutlineModel Documents(IReadOnlyList<(string Path, string Name, string Folder)> projects) => new("Documentation", () =>
    {
        List<OutlineRow> rows = [];
        foreach (var project in projects)
        {
            Add(rows, XmlDocumentationScanner.ForProject(project.Path, project.Name, project.Folder), 0);
        }
        return rows;

        static void Add(List<OutlineRow> rows, DocumentationNode node, int depth)
        {
            rows.Add(new OutlineRow(depth, node.Name, null, 0, node.Summary));
            foreach (var child in node.Children)
            {
                Add(rows, child, depth + 1);
            }
        }
    });

    public void Tick()
    {
        if (_read is not { IsCompleted: true } read)
        {
            return;
        }
        _read = null;
        if (!read.IsCompletedSuccessfully)
        {
            Status = read.Exception?.GetBaseException().Message ?? "Cancelled.";
            return;
        }
        Rows = read.Result;
        _current = Rows.Count > 0 ? Rows[0] : null;
        OnPropertyChanged(nameof(Current));
        Status = _current?.Detail ?? "Nothing found.";
    }
}
