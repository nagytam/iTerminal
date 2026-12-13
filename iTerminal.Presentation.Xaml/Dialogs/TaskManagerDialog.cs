using iConsole.Data;
using iConsole.Services;
using iConsole.Tasks;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Tools > Tasks: the background tasks, read again on every idle pass. P pauses or resumes, Ctrl+Up/Down moves a queued task, Del asks
/// and y or Del cancels. Its layout is in <c>TaskManagerDialog.xaml</c>.
/// </summary>
public sealed partial class TaskManagerDialog : XamlDialog
{
    public TaskManagerDialog(IThemeService themeService, IServiceProvider services, TaskManager tasks)
        : base("Task Manager", themeService)
    {
        ViewModel = new TaskManagerModel(tasks);
        ViewModel.Refresh();
        InitializeComponent(services, ViewModel);
    }

    public TaskManagerModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => TaskList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width * 4 / 5, Parent.ViewSize.Height * 4 / 5);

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
            // Any key answers; only y or Del cancels.
            await ViewModel.AnswerAsync(plain && (keyEvent.ConsoleKey == ConsoleKey.Delete || char.ToLowerInvariant(keyEvent.KeyChar) == 'y'));
            StateHasChanged();
            return true;
        }
        if (ViewModel.Current is not null)
        {
            if (plain && keyEvent.ConsoleKey == ConsoleKey.P)
            {
                ViewModel.TogglePause();
                return true;
            }
            if (keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey is ConsoleKey.UpArrow or ConsoleKey.DownArrow)
            {
                ViewModel.Move(earlier: keyEvent.ConsoleKey == ConsoleKey.UpArrow);
                return true;
            }
            if (plain && keyEvent.ConsoleKey == ConsoleKey.Delete)
            {
                ViewModel.AskCancel();
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
