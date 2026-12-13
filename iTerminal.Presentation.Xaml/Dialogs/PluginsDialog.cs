using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Tools > Plugin manager. Its layout is in <c>PluginsDialog.xaml</c>.</summary>
public sealed partial class PluginsDialog : XamlDialog
{
    public PluginsDialog(IThemeService themeService, IServiceProvider services, PluginsModel model)
        : base("Plugin manager", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        ViewModel.Rescan();
        ViewModel.Tick();
    }

    public PluginsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => PluginList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(78, Parent.ViewSize.Width), Math.Min(16, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Spacebar or ConsoleKey.Enter:
                    ViewModel.Toggle();
                    return true;
                case ConsoleKey.R:
                    ViewModel.Rescan();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
