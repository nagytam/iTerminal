using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+D: the calendar. Its layout is in <c>CalendarDialog.xaml</c>.</summary>
public sealed partial class CalendarDialog : XamlDialog
{
    public CalendarDialog(IThemeService themeService, IServiceProvider services, CalendarModel model)
        : base("Calendar", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        MonthView.CanFocus = true;
    }

    public CalendarModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => MonthView;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(80, Parent.ViewSize.Width), Math.Min(14, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down || keyEvent.Control)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        if (ViewModel.IsAsking)
        {
            ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
            return true;
        }
        if (EntryBox.IsFocused)
        {
            // While a meeting is typed every key belongs to it; Esc abandons it, not the dialog.
            if (keyEvent.ConsoleKey is ConsoleKey.Enter or ConsoleKey.Escape)
            {
                if (keyEvent.ConsoleKey == ConsoleKey.Escape)
                {
                    ViewModel.CancelEntry();
                    MonthView.SetFocus();
                }
                else if (ViewModel.Save())
                {
                    MonthView.SetFocus();
                }
                return true;
            }
            return await base.HandleKeyEventAsync(keyEvent);
        }
        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.UpArrow when keyEvent.Alt:
                ViewModel.ChooseMeeting(-1);
                return true;
            case ConsoleKey.DownArrow when keyEvent.Alt:
                ViewModel.ChooseMeeting(1);
                return true;
            case ConsoleKey.LeftArrow:
                ViewModel.MoveDays(-1);
                return true;
            case ConsoleKey.RightArrow:
                ViewModel.MoveDays(1);
                return true;
            case ConsoleKey.UpArrow:
                ViewModel.MoveDays(-7);
                return true;
            case ConsoleKey.DownArrow:
                ViewModel.MoveDays(7);
                return true;
            case ConsoleKey.PageUp:
                ViewModel.MoveMonths(-1);
                return true;
            case ConsoleKey.PageDown:
                ViewModel.MoveMonths(1);
                return true;
            case ConsoleKey.Home:
                ViewModel.GoToToday();
                return true;
            case ConsoleKey.Enter or ConsoleKey.Insert or ConsoleKey.N:
                ViewModel.BeginAdd();
                EntryBox.SetFocus();
                return true;
            case ConsoleKey.F2 or ConsoleKey.E:
                if (ViewModel.BeginEdit())
                {
                    EntryBox.SetFocus();
                    EntryBox.SelectAll();
                }
                return true;
            case ConsoleKey.Delete or ConsoleKey.D:
                ViewModel.AskDelete();
                return true;
            case ConsoleKey.S:
                ViewModel.Sync();
                return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
