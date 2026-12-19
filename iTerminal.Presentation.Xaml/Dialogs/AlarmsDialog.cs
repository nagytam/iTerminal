using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.Watch;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Tools > Alarms: Enter in the entry box adds the alarm typed there. On the list, Space switches an alarm on or off, and Del removes it
/// after a y. The alarms ring from the application's background job, whether or not this dialog is open. Its layout is in
/// <c>AlarmsDialog.xaml</c>.
/// </summary>
public sealed partial class AlarmsDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Up/Down", "Choose an alarm");
        yield return ("Space", "Turn the alarm on or off");
        yield return ("N", "Add an alarm: type its time and a name, then Enter");
        yield return ("Delete", "Remove the alarm (asks first)");
    }

    public AlarmsDialog(IThemeService themeService, IServiceProvider services, WatchStore store, IDateTimeProviderService clock)
        : base("Alarms", themeService)
    {
        ViewModel = new AlarmsModel(store, clock);
        ViewModel.Refresh();
        InitializeComponent(services, ViewModel);
    }

    public AlarmsModel ViewModel { get; }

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
        if (AlarmList.IsFocused && plain && ViewModel.Current is not null)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Spacebar:
                    ViewModel.Toggle();
                    return true;
                case ConsoleKey.Delete:
                    ViewModel.AskRemove();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
