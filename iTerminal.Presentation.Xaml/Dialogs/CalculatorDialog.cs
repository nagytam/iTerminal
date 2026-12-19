using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Tools > Calculator: Basic, Scientific and Programming modes over the shared calculator engine. Digits, operators, Enter (=), Backspace and
/// Delete work from the keyboard wherever the focus is, and Enter never presses the focused button: it is "=". The buttons, laid out in
/// <c>CalculatorDialog.xaml</c>, take Space or a click; Ctrl+Left and Ctrl+Right change the mode.
/// </summary>
public sealed partial class CalculatorDialog : XamlDialog
{
    public CalculatorDialog(IThemeService themeService, IServiceProvider services)
        : base(iConsole.Localization.UiText.Get("Dialog.Calculator", "Calculator"), themeService)
    {
        ViewModel = new CalculatorModel();
        InitializeComponent(services, ViewModel);
    }

    public CalculatorModel ViewModel { get; }

    // Four fifths of the screen, but the keypad needs about 24 rows: a shorter terminal gives it all it has.
    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width * 4 / 5,
        Math.Max(Parent.ViewSize.Height * 4 / 5, Math.Min(Parent.ViewSize.Height, 24)));

    public override void OnInitializeLayout()
    {
        // On a short dialog the title line gives way, so the scientific keypad fits.
        HeaderLine.IsVisible = ViewSize.Height == 0 || ViewSize.Height >= 17;
        ViewModel.IsCompact = !HeaderLine.IsVisible;
        base.OnInitializeLayout();
        var width = (int)DisplayLine.ViewSize.Width;
        // Whole hints are dropped to fit, never cut in the middle.
        FooterLine.Text = iConsole.Helper.StringHelper.FitHints(CalculatorModel.Footer, width);
        if (width > 0)
        {
            ViewModel.Width = width;
        }
        ViewModel.Changed();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("0-9 . + - * / ^ %", iConsole.Localization.UiText.Get("DialogHint.EnterDigitsOperators", "Enter digits and operators"));
        yield return ("Enter/=", iConsole.Localization.UiText.Get("DialogHint.Evaluate", "Evaluate"));
        yield return ("Backspace", iConsole.Localization.UiText.Get("Hint.RemoveLastDigit", "Remove the last digit"));
        yield return ("Delete/C", iConsole.Localization.UiText.Get("DialogHint.ClearShort", "Clear"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Alt && !keyEvent.Control && ViewModel.Type(keyEvent.KeyChar, keyEvent.ConsoleKey))
        {
            ShowDisplay();
            StateHasChanged();
            return true;
        }
        var handled = await base.HandleKeyEventAsync(keyEvent);
        Sync();
        return handled;
    }

    /// <summary>A click on a mode's tab switches the page, and the engine has to follow at once.</summary>
    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        var handled = await base.HandleMouseEventAsync(mouseEvent);
        Sync();
        return handled;
    }

    /// <summary>The page shown says the mode; a button pressed changed the engine: everything shown is read again.</summary>
    private void Sync()
    {
        ViewModel.SetMode(Pages.FocusedTabPage);
        ViewModel.Changed();
        ShowDisplay();
    }

    private void ShowDisplay()
    {
        var colors = ThemeService.CurrentColorScheme;
        DisplayLine.ForegroundColor = ViewModel.IsError ? colors.Error : colors.SelectedFocusedForeground;
    }
}
