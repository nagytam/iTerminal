using iConsole.Data;
using iTerminal.Presentation.Xaml.Models;
using iTerminal.Presentation.Xaml.Screens;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>Ctrl+F3 and the info listing: the other panel's place shows what is under the cursor; the same command, or Esc, ends it.</summary>
public sealed class SideViewCommand(MainScreen screen, SideViewMode mode) : PanelCommand(screen)
{
    public override string Title => mode == SideViewMode.QuickView ? "Quick view" : "Info listing";
    public override string Description => "Show a quick view or an info listing beside the panel.";

    public override Key? Key { get; init; } = mode == SideViewMode.QuickView ? new(ConsoleKey.F3, false, false, true) : null;

    protected override Task OpenAsync()
    {
        Screen.ToggleSideView(mode);
        return Task.CompletedTask;
    }
}

/// <summary>Size and time beside each name of the active panel, or the names alone.</summary>
public sealed class BriefListingCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Brief listing";

    public override string Description => "Show the entries in several name columns, or back to one column.";

    public override Key? Key { get; init; } = new(ConsoleKey.F11, true, true, false);

    protected override Task OpenAsync()
    {
        var panel = Screen.ActivePanel;
        panel.IsBrief = !panel.IsBrief;
        return Task.CompletedTask;
    }
}

/// <summary>The long listing: attributes, date and time in place of the size.</summary>
public sealed class LongListingCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Long listing";

    public override string Description => iConsole.Localization.UiText.Get("Listing.LongDescription", "Show each entry's attributes, date and time, with no size column, or back to the normal listing.");

    protected override Task OpenAsync()
    {
        var panel = Screen.ActivePanel.ViewModel;
        panel.IsLong = !panel.IsLong;
        return Task.CompletedTask;
    }
}
