using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Tools > Calculator: Basic, Scientific and Programming modes over the original's engine. Digits, operators, Enter (=), Backspace and
/// Delete work from the keyboard wherever the focus is, and Enter never presses the focused button: it is "=". The buttons, laid out in
/// <c>CalculatorDialog.xaml</c>, take Space or a click; Ctrl+Left and Ctrl+Right change the mode.
/// </summary>
public sealed partial class CalculatorDialog : XamlDialog
{
    public CalculatorDialog(IThemeService themeService, IServiceProvider services)
        : base("Calculator", themeService)
    {
        ViewModel = new CalculatorModel();
        InitializeComponent(services, ViewModel);
    }

    public CalculatorModel ViewModel { get; }

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(60, Parent.ViewSize.Width), Math.Min(22, Parent.ViewSize.Height));

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        var width = (int)DisplayLine.ViewSize.Width;
        if (width > 0 && width != ViewModel.Width)
        {
            ViewModel.Width = width;
            ViewModel.Changed();
        }
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Alt)
        {
            if (keyEvent.Control && keyEvent.ConsoleKey is ConsoleKey.LeftArrow or ConsoleKey.RightArrow)
            {
                ViewModel.CycleMode(keyEvent.ConsoleKey == ConsoleKey.RightArrow ? 1 : -1);
                OnInitializeLayout();
                StateHasChanged();
                return true;
            }
            if (!keyEvent.Control && ViewModel.Type(keyEvent.KeyChar, keyEvent.ConsoleKey))
            {
                StateHasChanged();
                return true;
            }
        }
        var handled = await base.HandleKeyEventAsync(keyEvent);
        // A button pressed with Space or a click changed the engine: everything shown is read again.
        ViewModel.Changed();
        return handled;
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        var handled = await base.HandleMouseEventAsync(mouseEvent);
        ViewModel.Changed();
        return handled;
    }
}
