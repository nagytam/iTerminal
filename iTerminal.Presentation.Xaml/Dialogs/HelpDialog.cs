using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// F1: the help of the screen, a scrollable list of the commands. Esc closes it; the arrow, Page and Home/End keys scroll it. Its layout is in
/// <c>HelpDialog.xaml</c>.
/// </summary>
public sealed partial class HelpDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Up/Down PgUp/PgDn", "Scroll the help");
        yield return ("Esc", "Close the help");
    }

    public HelpDialog(IThemeService themeService, IServiceProvider services, HelpModel model)
        : base(UiText.Get("Common.Help", "Help"), themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public HelpModel ViewModel { get; }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        Title = UiText.Get("Common.Help", "Help");
        // The dialog fills its parent, less the frame and the scroll bar.
        var width = Parent is not null ? (int)Parent.ViewSize.Width - 4 : int.MaxValue;
        Report.TextModel.Lines = [.. ViewModel.Build(width)];
    }

    /// <summary>
    /// F1 inside the help does nothing: the framework's F1 fallback would otherwise stack a second help over this one. Everything else
    /// is the viewer's (the scroll keys) or the dialog's (Esc closes it).
    /// </summary>
    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.ConsoleKey == ConsoleKey.F1 && !keyEvent.Shift && !keyEvent.Control && !keyEvent.Alt)
        {
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
