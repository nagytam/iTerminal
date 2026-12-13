using iConsole.Data;
using iConsole.Services;
using iTerminal.Application.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Tools > Theme: the colour schemes, the one in use marked. Enter applies the one under the cursor and leaves the dialog open; the whole
/// screen repaints in the new colours. Its layout is in <c>ThemeDialog.xaml</c>.
/// </summary>
public sealed partial class ThemeDialog : FormXamlDialog
{
    public ThemeDialog(IThemeService themeService, IServiceProvider services, ISettingsService? settings)
        : base("Theme manager", themeService)
    {
        ViewModel = new ThemeModel(themeService, settings);
        InitializeComponent(services, ViewModel);
    }

    public ThemeModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => ThemeList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(40, Parent.ViewSize.Width), Math.Min(ViewModel.Themes.Count + 4, Parent.ViewSize.Height));

    /// <summary>Applies the theme and stays open: everything on screen was drawn in the old colours, so the whole screen repaints.</summary>
    public override bool Accept()
    {
        if (ViewModel.Apply())
        {
            GetRootControl()?.Refresh();
        }
        return false;
    }
}
