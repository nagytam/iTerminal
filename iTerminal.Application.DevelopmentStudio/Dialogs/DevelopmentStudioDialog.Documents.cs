using iConsole.Display;
using iConsole.Localization;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Documentation;

namespace iTerminal.Application.DevelopmentStudio.Dialogs;

/// <summary>
/// The Document Explorer (F6 cycles to it): the XML documentation of each .NET project, as a tree of project, namespace, type and
/// member. A background task reads it from the documentation files the project's builds write under <c>bin</c>. The task starts when
/// the explorer first shows the tree, after each background build once it has been shown, and on refresh. A read that starts while
/// another runs supersedes it, and a superseded result is dropped, as the Spec and Worktree explorers do.
/// </summary>
/// <remarks>
/// Enter, Right and Left expand and collapse the node under the cursor. A project that has no documentation file says how to get one:
/// <c>GenerateDocumentationFile</c> set, and a build.
/// </remarks>
public partial class DevelopmentStudioDialog
{
    private IReadOnlyList<DocumentationNode> _documents = [];
    private bool _documentsBuilt;
    private bool _documentsLoading;
    private int _documentsGeneration;

    /// <summary>Starts the read of the documentation when the explorer shows it for the first time.</summary>
    private void LoadDocumentsIfNeeded()
    {
        if (!_documentsBuilt && !_documentsLoading) _ = LoadDocumentsAsync();
    }

    /// <summary>
    /// Reads the documentation of every .NET project off the UI thread, then lists it. The projects are taken from the scan as it is now.
    /// <paramref name="announce"/> says the read was asked for (by Ctrl+R), so its outcome is put on the status line; a read the explorer
    /// starts itself leaves the status line to the explorer's hint.
    /// </summary>
    private async Task LoadDocumentsAsync(bool announce = false)
    {
        int generation = ++_documentsGeneration;
        _documentsLoading = true;
        List<DevelopmentProject> projects = _items.Where(item => item.Kind == DevelopmentProjectKind.DotNetProject).ToList();
        try
        {
            IReadOnlyList<DocumentationNode> roots = await Task.Run(() => projects
                .Select(project => XmlDocumentationScanner.ForProject(project.Path, project.Name, project.Directory))
                .ToList(), CancellationToken.None);
            if (generation != _documentsGeneration) return;

            _documents = roots;
            _documentsBuilt = true;
            if (announce && _explorerMode == ExplorerMode.Documents)
            {
                SetStatus(string.Format(UiText.Get("DevelopmentStudio.DocumentationUpdated", "Documentation updated for {0} projects."), roots.Count), StatusSeverity.Info);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            if (generation != _documentsGeneration) return;
            _documents = [];
            _documentsBuilt = true;
            SetStatus(exception.Message, StatusSeverity.Error);
        }
        finally
        {
            if (generation == _documentsGeneration) _documentsLoading = false;
        }

        if (generation != _documentsGeneration) return;
        RebuildExplorer();
        StateHasChanged();
    }

    /// <summary>The Document Explorer rows: each project, then the namespaces, types and members of the expanded nodes.</summary>
    private void AddDocumentRows(List<ExplorerRow> rows)
    {
        if (!_documentsBuilt)
        {
            rows.Add(new ExplorerRow(UiText.Get("DevelopmentStudio.ReadingDocumentation", "(reading the documentation...)"), null, null));
            return;
        }

        if (_documents.Count == 0)
        {
            rows.Add(new ExplorerRow(UiText.Get("DevelopmentStudio.NoDotNetProjects", "(no .NET projects in this folder)"), null, null));
            return;
        }

        foreach (DocumentationNode project in _documents) AddDocumentNode(rows, project, 0);
    }

    private void AddDocumentNode(List<ExplorerRow> rows, DocumentationNode node, int depth)
    {
        string key = DocumentExpandKey(node);
        bool expandable = node.Children.Count > 0;
        bool expanded = expandable && _expandedFolders.Contains(key);
        string text = new string(' ', depth * 2) + ExpandMarker(expandable, expanded) + node.Name;
        if (node.Summary.Length > 0) text += "  " + node.Summary;
        if (node.Kind == DocumentationNodeKind.Project && !expandable)
        {
            text += "  " + UiText.Get("DevelopmentStudio.NoDocumentation", "(no XML documentation: set GenerateDocumentationFile and build the project)");
        }

        rows.Add(new ExplorerRow(text, null, node.Kind == DocumentationNodeKind.Project ? Color.Cyan : null, ExpandKey: expandable ? key : null));
        if (!expanded) return;
        foreach (DocumentationNode child in node.Children) AddDocumentNode(rows, child, depth + 1);
    }

    /// <summary>The expansion key of a documentation node: the prefix <c>docs:</c> keeps it apart from the other explorers' keys.</summary>
    private static string DocumentExpandKey(DocumentationNode node) => "docs:" + node.Key;

    /// <summary>Enter on a Document Explorer row expands or collapses it, as Right and Left do.</summary>
    private void EnterDocumentRow()
    {
        if (SelectedRow?.ExpandKey is { } key) ToggleExpandedAt(key);
    }
}
