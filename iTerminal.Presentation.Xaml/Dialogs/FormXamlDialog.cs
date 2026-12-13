using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// A dialog that asks for a few values and acts on Enter: Enter is read before the focused control, so it accepts from a text box and a
/// check box alike, and Esc (the dialog's own) cancels. <see cref="Accept"/> returns false, and keeps the dialog open, while the values
/// are not usable; the reason is then on the dialog.
/// </summary>
public abstract class FormXamlDialog(string title, IThemeService themeService) : XamlDialog(title, themeService)
{
    /// <summary>Acts on the values and closes the dialog; false keeps it open.</summary>
    public abstract bool Accept();

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.Enter
            && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            if (Accept())
            {
                Close();
            }
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
