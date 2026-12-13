using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Tools > Tasks: the task list. The list has the focus and takes the letter keys; N, E and R move to the entry line, whose Enter commits
/// and whose Esc goes back to the list without a change (Esc on the list closes). Its layout is in <c>ToDoDialog.xaml</c>.
/// </summary>
public sealed partial class ToDoDialog : XamlDialog
{
    public ToDoDialog(IThemeService themeService, IServiceProvider services, ToDoModel model)
        : base("Tasks", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        ViewModel.Load();
    }

    public ToDoModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => TaskList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width, Math.Min(22, Parent.ViewSize.Height));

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
        if (EntryBox.IsFocused)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.Escape)
            {
                ViewModel.Cancel();
                TaskList.SetFocus();
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.Enter && plain)
            {
                if (ViewModel.Commit())
                {
                    TaskList.SetFocus();
                }
                return true;
            }
            return await base.HandleKeyEventAsync(keyEvent);
        }
        if (plain && TaskList.IsFocused)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.N or ConsoleKey.Enter or ConsoleKey.Insert:
                    ViewModel.BeginNew();
                    EntryBox.SetFocus();
                    return true;
                case ConsoleKey.E or ConsoleKey.F2:
                    if (ViewModel.BeginEdit())
                    {
                        EntryBox.SetFocus();
                    }
                    return true;
                case ConsoleKey.R:
                    if (ViewModel.BeginReminder())
                    {
                        EntryBox.SetFocus();
                    }
                    return true;
                case ConsoleKey.Spacebar:
                    ViewModel.Toggle();
                    return true;
                case ConsoleKey.P:
                    ViewModel.CyclePriority();
                    return true;
                case ConsoleKey.H:
                    ViewModel.ToggleDone();
                    return true;
                case ConsoleKey.D or ConsoleKey.Delete:
                    ViewModel.AskDelete();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
