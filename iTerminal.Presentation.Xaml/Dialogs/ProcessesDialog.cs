using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Alt+F12: the process manager. Its layout is in <c>ProcessesDialog.xaml</c>.</summary>
public sealed partial class ProcessesDialog : XamlDialog
{
    public ProcessesDialog(IThemeService themeService, IServiceProvider services, ProcessesModel model)
        : base("Processes", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public ProcessesModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => FilterBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width * 9 / 10, Parent.ViewSize.Height * 9 / 10);

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        if (ProcessList.ViewSize.Width > 0)
        {
            ViewModel.Width = (int)ProcessList.ViewSize.Width;
        }
    }

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        if (ViewModel.IsAsking && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            ViewModel.Answer(plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
            return true;
        }
        // The list's keys are the dialog's while the list has the keyboard, before the filter box, which types even unfocused.
        if (ProcessList.IsFocused && plain)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Delete:
                    ViewModel.AskKill();
                    return true;
                case ConsoleKey.S:
                    ViewModel.CycleOrder();
                    return true;
                case ConsoleKey.P:
                    ViewModel.TogglePause();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
