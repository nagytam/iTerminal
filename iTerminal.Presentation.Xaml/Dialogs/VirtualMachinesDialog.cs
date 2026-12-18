using iConsole.Controls.ScrollBar;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.VirtualMachines;
using iTerminal.Presentation.Xaml.Controls;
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
        Scroll.ScrollBarOrientation = Orientation.Vertical;
        Scroll.ScrollableModel = MachineList.ScrollableModel;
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
        MachineList.EmptyText = ViewModel.EmptyText;
        DetailLine.Text = ViewModel.DetailLine;
        CommandLine.Text = ViewModel.Command;
        StatusLine.Text = ViewModel.StatusLine;
        BusyLine.Text = ViewModel.IsBusy ? " Working..." : string.Empty;
        base.OnIdle();
    }

    // As the original: the list fills the frame above four detail rows (the name line, the command, the status and the busy line), and the
    // Close button sits on the bottom row inside the frame.
    private const int DetailRows = 4;
    private const int ListChromeRows = 8;

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        var width = (int)ViewSize.Width;
        var height = (int)ViewSize.Height;
        var listHeight = Math.Max(1, height - ListChromeRows);

        Surface.Place(HeaderLine, 1, 1, Math.Max(1, width - 2), 1);
        Surface.Place(MachineList, 1, 2, Math.Max(1, width - 2), listHeight);
        MachineList.ScrollableModel.ViewSize = MachineList.ViewSize;
        Surface.Place(Scroll, width - 1, 2, 1, listHeight);

        var details = new[] { DetailLine, CommandLine, StatusLine, BusyLine };
        for (var line = 0; line < DetailRows; line++)
        {
            Surface.Place(details[line], 2, 2 + listHeight + line, Math.Max(1, width - 4), 1);
        }

        Surface.Place(Done, 1, height - 2, Math.Max(1, width - 2), 1);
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
