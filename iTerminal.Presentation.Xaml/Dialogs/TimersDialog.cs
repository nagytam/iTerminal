using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.Watch;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Tools > Timers: Enter in the entry box starts the countdown typed there. On the list, Space pauses or resumes, R restarts, and Del
/// removes after a y. The application announces a timer that runs out whether or not this dialog is open. Its layout is in
/// <c>TimersDialog.xaml</c>.
/// </summary>
public sealed partial class TimersDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Up/Down", "Choose a timer");
        yield return ("Space", "Start or pause");
        yield return ("R", "Restart it");
        yield return ("N", "Start a timer: type its time and a name, then Enter");
        yield return ("Delete", "Remove the timer (asks first)");
    }

    public TimersDialog(IThemeService themeService, IServiceProvider services, WatchTimers timers, IDateTimeProviderService clock)
        : base("Timers", themeService)
    {
        ViewModel = new TimersModel(timers, clock);
        ViewModel.Refresh();
        InitializeComponent(services, ViewModel);
    }

    public TimersModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => EntryBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(76, Parent.ViewSize.Width), Math.Min(18, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Refresh();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        if (ViewModel.IsAsking)
        {
            ViewModel.Answer(plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
            return true;
        }
        if (EntryBox.IsFocused && plain && keyEvent.ConsoleKey == ConsoleKey.Enter)
        {
            ViewModel.Add();
            return true;
        }
        // The list's keys are the dialog's while the list has the keyboard, before the entry box, which types even unfocused.
        if (TimerList.IsFocused && plain && ViewModel.Current is not null)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Spacebar:
                    ViewModel.Toggle();
                    return true;
                case ConsoleKey.R:
                    ViewModel.Restart();
                    return true;
                case ConsoleKey.Delete:
                    ViewModel.AskRemove();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
