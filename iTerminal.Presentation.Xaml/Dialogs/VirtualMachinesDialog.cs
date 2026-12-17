using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.VirtualMachines;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Shift+Alt+F9: the virtual machines. Its layout is in <c>VirtualMachinesDialog.xaml</c>.</summary>
public sealed partial class VirtualMachinesDialog : XamlDialog
{
    private const string BaseTitle = "Virtual machine manager";

    public VirtualMachinesDialog(IThemeService themeService, IServiceProvider services, VirtualMachinesModel model)
        : base(BaseTitle, themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        ViewModel.Read();
    }

    public VirtualMachinesModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => MachineList;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.8;

    public override void OnIdle()
    {
        ViewModel.Tick();
        var title = ViewModel.Summary.Length == 0 ? BaseTitle : $"{BaseTitle} · {ViewModel.Summary}";
        if (Title != title)
        {
            Title = title;
        }
        base.OnIdle();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter / S", UiText.Get("DialogHint.StartVirtualMachine", "Start"));
        yield return ("D", UiText.Get("DialogHint.ShutDownVirtualMachine", "Shut down (y/n)"));
        yield return ("Shift+X", UiText.Get("DialogHint.PowerOffVirtualMachine", "Power off (y/n)"));
        yield return ("R", UiText.Get("DialogHint.RestartVirtualMachine", "Restart (y/n)"));
        yield return ("P", UiText.Get("DialogHint.PauseResumeVirtualMachine", "Pause or resume"));
        yield return ("V", UiText.Get("DialogHint.SaveVirtualMachine", "Save state (y/n)"));
        yield return ("C", UiText.Get("DialogHint.ConsoleVirtualMachine", "Open the console"));
        yield return ("F5", UiText.Get("DialogHint.RefreshVirtualMachines", "Refresh"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down || keyEvent.Control || keyEvent.Alt)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        if (ViewModel.IsAsking && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            ViewModel.Answer(!keyEvent.Shift && char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
            return true;
        }
        if (keyEvent.Shift)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.X)
            {
                ViewModel.Act(VirtualMachineAction.PowerOff);
                return true;
            }
            return await base.HandleKeyEventAsync(keyEvent);
        }
        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.Enter:
                ViewModel.Enter();
                return true;
            case ConsoleKey.S:
                ViewModel.Act(VirtualMachineAction.Start);
                return true;
            case ConsoleKey.D:
                ViewModel.Act(VirtualMachineAction.Shutdown);
                return true;
            case ConsoleKey.R:
                ViewModel.Act(VirtualMachineAction.Restart);
                return true;
            case ConsoleKey.P:
                ViewModel.PauseOrResume();
                return true;
            case ConsoleKey.V:
                ViewModel.Act(VirtualMachineAction.SaveState);
                return true;
            case ConsoleKey.C:
                ViewModel.Act(VirtualMachineAction.Console);
                return true;
            case ConsoleKey.F5:
                ViewModel.Read();
                return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
