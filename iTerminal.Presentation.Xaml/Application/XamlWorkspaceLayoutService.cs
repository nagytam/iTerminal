using iConsole.Data;
using iTerminal.Application.Services.Workspaces;
using iTerminal.Domain.Model;
using iTerminal.Domain.Model.Workspaces;
using iTerminal.Presentation.Xaml.Models;
using iTerminal.Presentation.Xaml.Screens;

namespace iTerminal.Presentation.Xaml.Application;

/// <summary>
/// The workspaces' view of the XAML screen: what the two panels show and how they are ordered, and putting that back. The XAML screen has
/// no AI bar, only its command line, so the bar is always saved as the command line and ignored on restore.
/// </summary>
public sealed class XamlWorkspaceLayoutService : IWorkspaceLayoutService
{
    private const string Left = "Left panel";
    private const string Right = "Right panel";

    private MainScreen? _screen;

    /// <summary>The screen the workspaces are of; it attaches itself when it is built.</summary>
    public void Attach(MainScreen screen) => _screen = screen;

    public WorkspaceLayout Capture()
    {
        var screen = Screen;
        return new WorkspaceLayout(
            UrlOf(screen.ViewModel, PanelSide.Left),
            UrlOf(screen.ViewModel, PanelSide.Right),
            SortOf(screen.ViewModel, PanelSide.Left),
            SortOf(screen.ViewModel, PanelSide.Right),
            WorkspaceBar.Terminal,
            screen.ActiveSide == PanelSide.Right ? Right : Left);
    }

    public Task<IReadOnlyList<string>> ApplyAsync(WorkspaceLayout layout)
    {
        var screen = Screen;
        var problems = new List<string>();
        Apply(screen.ViewModel, PanelSide.Left, Left, layout.LeftUrl, layout.LeftSort, problems);
        Apply(screen.ViewModel, PanelSide.Right, Right, layout.RightUrl, layout.RightSort, problems);
        (layout.FocusedPanel == Right ? screen.RightPanel : screen.LeftPanel).SetFocus();
        return Task.FromResult<IReadOnlyList<string>>(problems);
    }

    private MainScreen Screen => _screen ?? throw new InvalidOperationException("No screen to take a workspace from.");

    private static string UrlOf(ShellViewModel shell, PanelSide side)
    {
        var folder = shell.FolderOf(side);
        if (shell.IsOnDrive(side))
        {
            return folder;
        }
        return new Url(folder.EndsWith(Path.DirectorySeparatorChar) ? folder : folder + Path.DirectorySeparatorChar).FullUrl;
    }

    private static string SortOf(ShellViewModel shell, PanelSide side)
    {
        var order = shell.OrderOf(side);
        return new PanelSort(Enum.Parse<PanelSortMode>(order.Key.ToString()), order.Descending).Serialize();
    }

    private static void Apply(ShellViewModel shell, PanelSide side, string panel, string url, string sort, List<string> problems)
    {
        var parsed = PanelSort.Parse(sort);
        shell.SetOrder(side, new PanelOrder(Enum.Parse<SortKey>(parsed.Mode.ToString()), parsed.Descending));
        var target = new Url(url);
        if (target.ContainerType == ContainerType.FileSystem && !Directory.Exists(target.FullName.Length > 0 ? target.FullName : target.Path))
        {
            problems.Add($"{panel}: {url} is gone.");
        }
        else if (!shell.OpenUrl(side, target))
        {
            problems.Add($"{panel}: {url} cannot be opened.");
        }
    }
}
