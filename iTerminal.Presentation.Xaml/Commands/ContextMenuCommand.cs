using iConsole.Data;
using iTerminal.Presentation.Xaml.Screens;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>The Menu key: what can be done with the entry under the cursor. A right click on a row opens the same menu.</summary>
public sealed class ContextMenuCommand(MainScreen screen) : PanelCommand(screen)
{
    public override string Title => "Context menu";

    public override string Description => iConsole.Localization.UiText.Describe("Open the menu of what can be done with the entry under the cursor.");

    public override string KeyDisplayText => "Menu";

    public override Key? Key { get; init; } = new(ConsoleKey.Applications, false, false, false);

    public override bool CanExecute() => base.CanExecute() && Screen.FileMenuItems().Count > 0;

    protected override Task OpenAsync() => Screen.ShowFileMenuAsync();
}
