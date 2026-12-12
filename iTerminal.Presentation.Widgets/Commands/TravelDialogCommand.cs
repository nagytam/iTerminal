using iTerminal.Presentation.Commands;
using iConsole.Data;
using iConsole.Localization;
using iTerminal.Presentation.Widgets.Dialogs.Travel;

namespace iTerminal.Presentation.Widgets.Commands;

public class TravelDialogCommand(TravelDialog travelDialog) : ShowDialogCommand<TravelDialog>(travelDialog)
{
    public override string Title => "Timetables";
    public override string Description => UiText.Describe("Show the next departures from the stops near home, a place or a stop name, from the imported national timetables.");

    // No global hot key: every Ctrl+Shift+F-key is taken, so the dialog opens from the Tools menu.
    public override Key? Key { get; init; } = null;
}
