using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Ctrl+F5: the network interfaces. The table has the focus, and C copies its selected address; Tab reaches the filter box. Its layout
/// is in <c>NetworkDialog.xaml</c>.
/// </summary>
public sealed partial class NetworkDialog : XamlDialog
{
    public NetworkDialog(IThemeService themeService, IServiceProvider services, NetworkModel model)
        : base("Network manager", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        ViewModel.Read();
    }

    public NetworkModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => InterfaceList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width, Math.Min(20, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && InterfaceList.IsFocused && !keyEvent.Alt && !keyEvent.Shift
            && keyEvent.ConsoleKey == ConsoleKey.C)
        {
            await ViewModel.CopyAddressAsync();
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
