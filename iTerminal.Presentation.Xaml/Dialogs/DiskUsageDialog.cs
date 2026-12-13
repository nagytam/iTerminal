using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.DiskUsage;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Ctrl+Shift+F12: where the space went under the active panel's folder. The walk runs in the background and closing the dialog cancels
/// it. Enter goes into a folder, Backspace comes out, S sorts by name, R measures again. Its layout is in <c>DiskUsageDialog.xaml</c>.
/// </summary>
public sealed partial class DiskUsageDialog : XamlDialog
{
    public DiskUsageDialog(IThemeService themeService, IServiceProvider services, IDiskUsageService service, string path)
        : base("Disk usage", themeService)
    {
        ViewModel = new DiskUsageModel(service, path);
        InitializeComponent(services, ViewModel);
        ViewModel.Start();
    }

    public DiskUsageModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => RowList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width * 9 / 10, Parent.ViewSize.Height * 9 / 10);

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        if (RowList.ViewSize.Width > 0)
        {
            ViewModel.Width = (int)RowList.ViewSize.Width;
        }
    }

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Cancel();
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift && ViewModel.IsComplete)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter:
                case ConsoleKey.RightArrow:
                    ViewModel.Enter();
                    return true;
                case ConsoleKey.Backspace:
                case ConsoleKey.LeftArrow:
                    ViewModel.Leave();
                    return true;
                case ConsoleKey.S:
                    ViewModel.ToggleSort();
                    return true;
            }
        }
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.R && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            ViewModel.Start();
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
