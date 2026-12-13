using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>The start-up warnings; Enter or Esc dismisses them. Its layout is in <c>StartupWarningDialog.xaml</c>.</summary>
public sealed partial class StartupWarningDialog : XamlDialog
{
    /// <summary>The dialog's width at most; the text is wrapped to it less the border and a margin.</summary>
    public const int PreferredWidth = 80;

    public StartupWarningDialog(IThemeService themeService, IServiceProvider services, StartupWarningModel model)
        : base("Warning", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public StartupWarningModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => WarningList;

    // Sized to what it holds, within the screen: the lines, the hint and the border.
    protected override Size? PreferredSize
    {
        get
        {
            if (Parent is null)
            {
                return null;
            }
            var width = (int)Math.Min(PreferredWidth, Parent.ViewSize.Width);
            // The border and a margin.
            ViewModel.Width = width - 4;
            return new Size(width, Math.Min(ViewModel.Lines.Count + 3, Parent.ViewSize.Height));
        }
    }

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down)
        {
            // A notice has one thing to do with it: Enter is the key people press to "OK" a message.
            if (keyEvent.ConsoleKey == ConsoleKey.Enter)
            {
                Close();
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.K && !keyEvent.Alt && !keyEvent.Control && ViewModel.StopOther())
            {
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
