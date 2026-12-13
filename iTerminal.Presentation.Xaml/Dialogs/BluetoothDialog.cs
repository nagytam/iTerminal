using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+Shift+J: the Bluetooth devices. Its layout is in <c>BluetoothDialog.xaml</c>.</summary>
public sealed partial class BluetoothDialog : XamlDialog
{
    public BluetoothDialog(IThemeService themeService, IServiceProvider services, BluetoothModel model)
        : base("Bluetooth devices", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public BluetoothModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => DeviceList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(78, Parent.ViewSize.Width), Math.Min(16, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            if (ViewModel.IsAsking)
            {
                ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
                return true;
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.C:
                    ViewModel.ToggleConnection();
                    return true;
                case ConsoleKey.P:
                    ViewModel.Pair();
                    return true;
                case ConsoleKey.S:
                    ViewModel.Scan();
                    return true;
                case ConsoleKey.R:
                    ViewModel.Read();
                    return true;
                case ConsoleKey.Delete:
                    ViewModel.AskForget();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
