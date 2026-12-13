using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Tools > Software updates. Its layout is in <c>SoftwareUpdatesDialog.xaml</c>.</summary>
public sealed partial class SoftwareUpdatesDialog : XamlDialog
{
    public SoftwareUpdatesDialog(IThemeService themeService, IServiceProvider services, SoftwareUpdatesModel model)
        : base("Software updates", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        ViewModel.Check();
    }

    public SoftwareUpdatesModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => UpdateList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(80, Parent.ViewSize.Width), Math.Min(20, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down)
        {
            var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
            if (ViewModel.IsAsking && keyEvent.ConsoleKey != ConsoleKey.Escape)
            {
                ViewModel.Answer(plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
                return true;
            }
            if (plain && keyEvent.ConsoleKey == ConsoleKey.Enter)
            {
                ViewModel.AskInstall();
                return true;
            }
            if (plain && keyEvent.ConsoleKey == ConsoleKey.F5)
            {
                ViewModel.Check();
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
