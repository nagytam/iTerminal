using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Formats.Csv;
using Microsoft.Extensions.DependencyInjection;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>F3 on a table, tree, document, certificate or executable. Its layout is in <c>FormatViewerDialog.xaml</c>.</summary>
public sealed partial class FormatViewerDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (CanExport)
        {
            yield return ("F2", "Export the table as a file in the file's folder");
        }
        yield return ("F7", "Find text");
        yield return ("F3", "Find the next");
        yield return ("+/-", "Fold or unfold the sections");
        yield return ("Left/Right", "Previous or next section");
        yield return ("Shift+Left/Right", "Scroll sideways");
        yield return ("Up/Down PgUp/PgDn", "Scroll");
        yield return ("Home/End", "Go to the start or the end");
    }

    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;

    public FormatViewerDialog(IThemeService themeService, IServiceProvider services, FormatViewerModel model, string title)
        : base(title, themeService)
    {
        _theme = themeService;
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        Content.CanFocus = true;
    }

    public FormatViewerModel ViewModel { get; }

    /// <summary>The file shown; an export is written beside it.</summary>
    public required string Path { get; init; }

    public bool CanExport { get; init; } = true;

    protected override iConsole.Controls.IControl? InitialFocus => Content;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            var page = Math.Max(1, (int)Content.ViewSize.Height - 1);
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.F2 when CanExport:
                    var suggested = $"{System.IO.Path.GetFileNameWithoutExtension(Path)}-export{(System.IO.Path.GetExtension(Path).Equals(".csv", StringComparison.OrdinalIgnoreCase) ? ".csv" : ".txt")}";
                    await ShowDialogAsync(new PromptDialog(_theme, _services, "Export as (in the file's folder)", new PromptModel("Name", suggested),
                        name => ViewModel.Export(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Path)!, System.IO.Path.GetFileName(name.Trim())),
                            _services.GetRequiredService<ITableExporter>())));
                    return true;
                case ConsoleKey.F7:
                    await ShowDialogAsync(new PromptDialog(_theme, _services, "Find", new PromptModel("Text"), ViewModel.Find));
                    return true;
                case ConsoleKey.F3:
                    ViewModel.FindNext();
                    return true;
                case ConsoleKey.Subtract or ConsoleKey.OemMinus:
                    ViewModel.Fold(-1);
                    return true;
                case ConsoleKey.Add or ConsoleKey.OemPlus:
                    ViewModel.Fold(1);
                    return true;
                case ConsoleKey.LeftArrow when keyEvent.Shift:
                    ViewModel.Sideways(-10);
                    return true;
                case ConsoleKey.RightArrow when keyEvent.Shift:
                    ViewModel.Sideways(10);
                    return true;
                case ConsoleKey.LeftArrow:
                    ViewModel.Section(-1);
                    return true;
                case ConsoleKey.RightArrow:
                    ViewModel.Section(1);
                    return true;
                case ConsoleKey.UpArrow:
                    ViewModel.Scroll(-1);
                    return true;
                case ConsoleKey.DownArrow:
                    ViewModel.Scroll(1);
                    return true;
                case ConsoleKey.PageUp:
                    ViewModel.Scroll(-page);
                    return true;
                case ConsoleKey.PageDown:
                    ViewModel.Scroll(page);
                    return true;
                case ConsoleKey.Home:
                    ViewModel.Scroll(-int.MaxValue);
                    return true;
                case ConsoleKey.End:
                    ViewModel.Scroll(int.MaxValue);
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
