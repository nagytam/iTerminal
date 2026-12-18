using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The rows of Shift+Alt+F3. The original keeps no cursor on them, so a row keeps its status colour (OK green, extra yellow, the rest the
/// error colour) where the cursor is too: this list never draws its cursor row as selected. The colour itself is the dialog's
/// <see cref="ItemsListBox{T}.ItemForeground"/>.
/// </summary>
public sealed class ManifestRowsListBox(IThemeService themeService) : ItemsListBox<ManifestRow>(themeService)
{
    public override VisualState GetVisualState(int index) => VisualState.Normal;
}
