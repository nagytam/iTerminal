using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Tools > Software updates. Its layout is in <c>SoftwareUpdatesDialog.xaml</c>.</summary>
public sealed partial class SoftwareUpdatesDialog : XamlDialog
{
    public SoftwareUpdatesDialog(IThemeService themeService, IServiceProvider services, SoftwareUpdatesModel model)
        : base(UiText.Get("Dialog.SoftwareUpdates", "Software updates"), themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        Buttons.Add(UiText.Get("Button.InstallUpdates", "Install updates"), ViewModel.Install);
        Buttons.Add(UiText.Get("SoftwareUpdates.CheckAgain", "Check again"), ViewModel.Check);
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

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", UiText.Get("SoftwareUpdates.HintInstall", "Install the updates"));
        yield return ("F5", UiText.Get("SoftwareUpdates.HintCheck", "Check again"));
        yield return ("Esc", UiText.Get("Common.Close", "Close"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            // A focused button takes its own Enter.
            if (keyEvent.ConsoleKey == ConsoleKey.Enter && GetFocusedControl() is not iConsole.Controls.Buttons.Button)
            {
                ViewModel.Install();
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.F5)
            {
                ViewModel.Check();
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
