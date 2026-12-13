using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+Shift+I: the scanner. Its layout is in <c>ScannerDialog.xaml</c>.</summary>
public sealed partial class ScannerDialog : XamlDialog
{
    public ScannerDialog(IThemeService themeService, IServiceProvider services, ScannerModel model)
        : base("Scan", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public ScannerModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => ScannerList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(78, Parent.ViewSize.Width), Math.Min(20, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Dispose();
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            // Esc cancels a scan first; the next one closes the dialog.
            if (keyEvent.ConsoleKey == ConsoleKey.Escape && ViewModel.IsScanning)
            {
                ViewModel.Stop();
                return true;
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter or ConsoleKey.S:
                    ViewModel.Scan();
                    return true;
                case ConsoleKey.D:
                    ViewModel.ToggleSource();
                    return true;
                case ConsoleKey.C:
                    ViewModel.NextColorMode();
                    return true;
                case ConsoleKey.F:
                    ViewModel.NextFormat();
                    return true;
                case ConsoleKey.W:
                    ViewModel.Save();
                    return true;
                case ConsoleKey.F5:
                    ViewModel.Refresh();
                    return true;
            }
            switch (keyEvent.KeyChar)
            {
                case '+':
                    ViewModel.StepResolution(1);
                    return true;
                case '-':
                    ViewModel.StepResolution(-1);
                    return true;
                case '[':
                    ViewModel.StepPage(-1);
                    return true;
                case ']':
                    ViewModel.StepPage(1);
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
