using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Tools > Network tools. Its layout is in <c>NetworkToolsDialog.xaml</c>.</summary>
public sealed partial class NetworkToolsDialog : XamlDialog
{
    public NetworkToolsDialog(IThemeService themeService, IServiceProvider services, NetworkToolsModel model)
        : base("Network tools", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public NetworkToolsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => TargetBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width, Math.Min(22, Parent.ViewSize.Height));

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
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            // Esc stops a run first; the next one closes the dialog.
            if (keyEvent.ConsoleKey == ConsoleKey.Escape && ViewModel.IsRunning)
            {
                ViewModel.Stop();
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.Enter && !ToolBox.IsOpen)
            {
                ViewModel.Run();
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
