namespace iConsole.Controls;

/// <summary>
/// A control that opens a panel of details and controls while the pointer rests on it. The panel opens below the control
/// and stays open while the pointer is on the control or on the panel, so its buttons and lists can be clicked. It closes
/// when the pointer goes elsewhere. <see cref="HoverPanelHost"/> does the showing; the source only builds the panel.
/// </summary>
public interface IHoverPanelSource
{
    /// <summary>
    /// Builds the panel. Its <see cref="Control.ViewSize"/> is the room it wants inside the border; the host keeps it on screen.
    /// The host builds a new panel each time it opens, so the panel can read the current state of the feature it shows.
    /// </summary>
    Control CreateHoverPanel();
}
