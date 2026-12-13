using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>F3 on a table, tree, document, certificate or executable. Its layout is in <c>FormatViewerDialog.xaml</c>.</summary>
public sealed partial class FormatViewerDialog : XamlDialog
{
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
                case ConsoleKey.F7:
                    await ShowDialogAsync(new PromptDialog(_theme, _services, "Find", new PromptModel("Text"), ViewModel.Find));
                    return true;
                case ConsoleKey.F3:
                    ViewModel.FindNext();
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
