using System.Globalization;
using iConsole.Controls;
using iConsole.Helper;
using iConsole.Localization;
using iTerminal.Application.Helper;
using iTerminal.Presentation.Helper;
using iConsole.Buffers;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Display;
using iConsole.Services;
using iTerminal.Domain.Model.ToDo;
using iTerminal.Application.Services.ToDo;

namespace iTerminal.Presentation.Dialogs.ToDo;

/// <summary>
/// The task list, after Outlook's: subject, due date and priority, with done tasks kept below the open ones.
/// N (or Enter) types a new task (<c>!Subject @yyyy-MM-dd</c>); Space marks one done or open; P steps its
/// priority; D removes it; H hides or shows the done ones. A task that is open and past its due date is
/// drawn in the error colour. R sets a reminder time (<c>15:30</c> or <c>2026-11-01T09:00</c>; empty clears it), and
/// the reminder job posts a notification when it comes due. Completing a task clears its reminder. The highlight
/// follows the task itself, so it stays on it when it moves.
/// </summary>
public class ToDoListDialog : Dialog
{
    private const int DialogWidth = 80;
    private const int DialogHeight = 24;
    private const int MaxListRows = 16;

    /// <summary>16 rows when the dialog is tall; fewer on a short terminal, so the prompt, the error line and the hints stay inside the frame.</summary>
    private int ListRows => Math.Clamp((int)ViewSize.Height - 2 - 6, 3, MaxListRows);
    private const int MaxEntryLength = 120;
    // The four fixed columns and their gaps take the same 38 cells the list always did, so the subject keeps its room.
    private const int DoneWidth = 4;
    private const int PriorityWidth = 8;
    private const int DueWidth = 10;
    private const int RemindWidth = 12;

    private readonly IDateTimeProviderService _dateTimeProviderService;
    private readonly ToDoStore _store;

    // The visible tasks as the table shows them. The store is read on the UI thread only; SyncRows copies it across on each key, mouse and idle pass.
    private readonly ConcurrentObservableCollection<ToDoTask> _queue = [];
    private readonly Table<ToDoTask> _table;
    private IReadOnlyList<ToDoTask> _appliedRows = [];

    private DateOnly _today;
    private bool _showCompleted = true;

    /// <summary>The task the highlight is on. Kept by identity, not by row, so it survives a re-sort.</summary>
    private Guid? _selectedId;

    /// <summary>What is being typed for a new task, or null when no entry is open.</summary>
    private string? _entry;
    private string? _entryError;

    /// <summary>The task the entry line is changing, or null when it is typing a new one.</summary>
    private ToDoTask? _editing;

    /// <summary>The task whose reminder time the entry line is setting, or null. The entry then reads a time, not a task.</summary>
    private ToDoTask? _reminding;

    /// <summary>True while "Delete this task? (y/n)" is up: the next key answers it.</summary>
    private bool _confirmingDelete;

    public ToDoListDialog(IDateTimeProviderService dateTimeProviderService, ToDoStore store, IThemeService themeService)
        : base(nameof(ToDoListDialog), themeService)
    {
        Title = iConsole.Localization.UiText.Get("Dialog.Tasks", "Tasks");
        _dateTimeProviderService = dateTimeProviderService;
        _store = store;
        _today = Today();
        _table = new Table<ToDoTask>(_queue, themeService)
        {
            RowForeground = task =>
            {
                var colors = ThemeService.CurrentColorScheme;
                if (task.IsComplete) return colors.DisabledForeground;
                return IsOverdue(task) ? colors.Error : null;
            },
        };
        ConfigureColumns();
        AddControl(_table);
    }

    private bool IsOverdue(ToDoTask task) => !task.IsComplete && task.DueDate is { } due && due < _today;

    /// <summary>Puts the visible tasks on the table, and the cursor on the selected one.</summary>
    private void SyncRows()
    {
        var visible = Visible.ToList();
        if (!visible.SequenceEqual(_appliedRows))
        {
            _appliedRows = visible;
            _queue.ReplaceAll(visible);
        }

        var selected = visible.FirstOrDefault(t => t.Id == _selectedId) ?? visible.FirstOrDefault();
        var model = _table.ScrollableModel;
        model.CursorPosition.Y = selected is null ? 0 : visible.IndexOf(selected);

        // Before the first layout the table has no height, and scrolling to a cursor in an empty view would hide row 0.
        if (model.ViewSize.Height > 0)
        {
            model.ScrollToVisible();
        }

        model.Update();
        _table.EmptyText = iConsole.Localization.UiText.Get("ToDo.NoTasks", "No tasks. Press N to add one, e.g. !Renew passport @2026-11-01");
    }

    private void ConfigureColumns()
    {
        int subjectWidth = Math.Max(10, (int)_table.ViewSize.Width - DoneWidth - PriorityWidth - DueWidth - RemindWidth - 4);
        _table.Columns.Clear();
        _table.Columns.Add(new ColumnDefinition<ToDoTask>(iConsole.Localization.UiText.Get("ToDo.Done", "Done"), DoneWidth, t => t.IsComplete ? "[x]" : "[ ]"));
        _table.Columns.Add(new ColumnDefinition<ToDoTask>(iConsole.Localization.UiText.Get("ToDo.Priority", "Priority"), PriorityWidth, PriorityText));
        _table.Columns.Add(new ColumnDefinition<ToDoTask>(iConsole.Localization.UiText.Get("ToDo.Due", "Due"), DueWidth,
            t => t.DueDate?.ToString("yyyy-MM-dd") ?? string.Empty));
        _table.Columns.Add(new ColumnDefinition<ToDoTask>(iConsole.Localization.UiText.Get("ToDo.Remind", "Remind"), RemindWidth, ReminderText));
        _table.Columns.Add(new ColumnDefinition<ToDoTask>(iConsole.Localization.UiText.Get("ToDo.Subject", "Subject"), subjectWidth, t => t.Subject));
    }

    private static string PriorityText(ToDoTask task) => task.Priority switch
    {
        ToDoPriority.High => iConsole.Localization.UiText.Get("ToDo.PriorityHigh", "High"),
        ToDoPriority.Low => iConsole.Localization.UiText.Get("ToDo.PriorityLow", "Low"),
        _ => string.Empty,
    };

    private DateOnly Today() => DateOnly.FromDateTime(_dateTimeProviderService.Now);

    /// <summary>The dialog is built once and opened many times, so the date is read again on each opening.</summary>
    public override async Task ShowAsync()
    {
        _today = Today();
        _entry = null;
        _entryError = null;
        _editing = null;
        _reminding = null;
        _confirmingDelete = false;
        SyncRows();
        await base.ShowAsync();
    }

    public override void OnInitializeLayout()
    {
        if (Parent is not null)
        {
            CenterInParent(new Size(DialogWidth, DialogHeight));
        }

        // The column titles are the first row of the table, under the counts line; the tasks follow them.
        _table.Position = new Position(1, 1);
        _table.ViewSize = new Size(Math.Max(0, ViewSize.Width - 2), ListRows + 1);
        _table.ScrollableModel.ViewSize = new Size(_table.ViewSize.Width, ListRows);
        ConfigureColumns();
        SyncRows();

        base.OnInitializeLayout();
    }

    public override void OnIdle()
    {
        base.OnIdle();
        SyncRows();
    }

    private IReadOnlyList<ToDoTask> Visible => _store.Visible(_showCompleted);

    private ToDoTask? Selected
    {
        get
        {
            var visible = Visible;
            return visible.FirstOrDefault(t => t.Id == _selectedId) ?? visible.FirstOrDefault();
        }
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (_entry is not null)
        {
            yield return ("Enter", _reminding is null
                ? UiText.Get("DialogHint.SaveTask", "Save the task")
                : UiText.Get("DialogHint.SetReminder", "Set the reminder"));
            yield return ("Esc", UiText.Get("DialogHint.DiscardEntry", "Discard the entry"));
            yield break;
        }

        if (_confirmingDelete)
        {
            yield return ("Y", UiText.Get("DialogHint.DeleteTask", "Delete the task"));
            yield return ("Any other key", UiText.Get("DialogHint.KeepTask", "Keep the task"));
            yield break;
        }

        yield return ("Up/Down", UiText.Get("DialogHint.MoveOverTasks", "Move over the tasks"));
        yield return ("PageUp/PageDown", UiText.Get("Hint.MovePageAtATime", "Move a page at a time"));
        yield return ("Home/End", UiText.Get("DialogHint.JumpFirstLastTask", "Jump to the first or last task"));
        yield return ("Enter/Insert", UiText.Get("DialogHint.AddTask", "Add a task"));
        yield return ("F2", UiText.Get("DialogHint.EditTask", "Edit the task"));
        yield return ("R", UiText.Get("DialogHint.RemindTask", "Set a reminder for the task"));
        yield return ("Space", UiText.Get("DialogHint.MarkTaskDoneOrOpen", "Mark the task done or open"));
        yield return ("Delete", UiText.Get("DialogHint.DeleteTaskAsks", "Delete the task (asks first)"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        // A key acts on the tasks as they are now, not as the table drew them at the last idle pass.
        SyncRows();
        if (_entry is not null)
        {
            return HandleEntryKey(keyEvent);
        }

        if (_confirmingDelete)
        {
            // Esc is the dialog's own: it leaves the question as it closes the list. Any other key but y withdraws it.
            if (keyEvent.ConsoleKey != ConsoleKey.Escape)
            {
                _confirmingDelete = false;
                if (keyEvent.ConsoleKey == ConsoleKey.Y && !keyEvent.Control && !keyEvent.Alt)
                {
                    DeleteSelected();
                }

                StateHasChanged();
                return true;
            }

            _confirmingDelete = false;
        }

        var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.PageUp when plain:
                return MoveSelection(-ListRows);
            case ConsoleKey.PageDown when plain:
                return MoveSelection(ListRows);
            case ConsoleKey.UpArrow when plain:
                return MoveSelection(-1);
            case ConsoleKey.DownArrow when plain:
                return MoveSelection(1);
            case ConsoleKey.Home when plain:
                return SelectAt(0);
            case ConsoleKey.End when plain:
                return SelectAt(Visible.Count - 1);
            case ConsoleKey.Enter when plain:
            case ConsoleKey.Insert when plain:
                OpenEntry();
                return true;
            case ConsoleKey.Delete when plain:
                AskToDelete();
                return true;
            case ConsoleKey.F2 when plain:
                EditSelected();
                return true;
            case ConsoleKey.Spacebar when plain:
                ToggleSelected();
                return true;
        }

        if (plain)
        {
            switch (char.ToLowerInvariant(keyEvent.KeyChar))
            {
                case 'n':
                    OpenEntry();
                    return true;
                case 'd':
                    AskToDelete();
                    return true;
                case 'e':
                    EditSelected();
                    return true;
                case 'r':
                    OpenReminder();
                    return true;
                case 'p':
                    CyclePriority();
                    return true;
                case 'h':
                    _showCompleted = !_showCompleted;
                    StateHasChanged();
                    return true;
                case ' ':
                    ToggleSelected();
                    return true;
            }
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>While a task is being typed every key belongs to the entry; Esc abandons it rather than closing the list.</summary>
    private bool HandleEntryKey(KeyEvent keyEvent)
    {
        if (PasteHelper.IsDeleteWordKey(keyEvent))
        {
            _entry = PasteHelper.DeleteLastWord(_entry ?? string.Empty);
            _entryError = null;
            StateHasChanged();
            return true;
        }

        if (PasteHelper.IsPasteKey(keyEvent))
        {
            PasteHelper.Paste(text =>
            {
                _entry = ((_entry ?? string.Empty) + PasteHelper.SingleLine(text)) is { Length: > MaxEntryLength } longer ? longer[..MaxEntryLength] : (_entry ?? string.Empty) + PasteHelper.SingleLine(text);
                _entryError = null;
            }, StateHasChanged);
            return true;
        }

        if (keyEvent.Control && keyEvent.ConsoleKey == ConsoleKey.U)
        {
            _entry = string.Empty;
            _entryError = null;
            StateHasChanged();
            return true;
        }

        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.Escape:
                _entry = null;
                _entryError = null;
                _editing = null;
                _reminding = null;
                break;
            case ConsoleKey.Enter:
                CommitEntry();
                break;
            case ConsoleKey.Backspace when _entry is { Length: > 0 }:
                _entry = _entry[..^1];
                _entryError = null;
                break;
            default:
                var printable = keyEvent.KeyChar != '\0' && !char.IsControl(keyEvent.KeyChar) && !keyEvent.Control && !keyEvent.Alt;
                if (printable && _entry!.Length < MaxEntryLength)
                {
                    _entry += keyEvent.KeyChar;
                    _entryError = null;
                }
                break;
        }

        StateHasChanged();
        return true;
    }

    /// <summary>
    /// The wheel moves the highlight three tasks. A click highlights the task under the pointer, and a click on its
    /// [ ] box marks it done or open, as Space does. Nothing answers the mouse while a task is being typed or a
    /// deletion is being asked.
    /// </summary>
    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        SyncRows();
        if (_entry is null && !_confirmingDelete)
        {
            if (mouseEvent.WheelDelta != 0 && AbsoluteBoundRect.Contains(mouseEvent.Position))
            {
                return MoveSelection(mouseEvent.WheelDelta > 0 ? -3 : 3);
            }

            if (mouseEvent.LeftClicked && TaskAt(mouseEvent.Position, out ToDoTask? task, out bool onBox))
            {
                _selectedId = task!.Id;
                if (onBox)
                {
                    ToggleSelected();
                }
                else
                {
                    StateHasChanged();
                }

                return true;
            }
        }

        return await base.HandleMouseEventAsync(mouseEvent);
    }

    private bool TaskAt(Position position, out ToDoTask? task, out bool onBox)
    {
        task = null;
        onBox = false;
        long row = position.Y - (AbsolutePosition.Y + 3);
        long column = position.X - (AbsolutePosition.X + 2);
        var visible = Visible;
        if (row < 0 || row >= ListRows || column < 0 || column >= ViewSize.Width - 4)
        {
            return false;
        }

        int index = (int)_table.ScrollableModel.ScrollPosition.Y + (int)row;
        if (index >= visible.Count)
        {
            return false;
        }

        task = visible[index];
        onBox = column <= 2;
        return true;
    }

    /// <summary>E or F2: the highlighted task goes into the entry line as it would be typed, to be changed.</summary>
    private void EditSelected()
    {
        if (Selected is not { } task)
        {
            return;
        }

        _editing = task;
        _reminding = null;
        _entry = (task.Priority == ToDoPriority.High ? "!" : string.Empty)
            + task.Subject
            + (task.DueDate is { } due ? " @" + due.ToString("yyyy-MM-dd") : string.Empty)
            + (task.RemindAt is { } at ? " ~" + at.ToString(ToDoTask.ReminderFormat, CultureInfo.InvariantCulture) : string.Empty);
        _entryError = null;
        StateHasChanged();
    }

    /// <summary>R: the entry line takes a reminder time for the highlighted task, pre-filled with the one it has, if any.</summary>
    private void OpenReminder()
    {
        if (Selected is not { } task)
        {
            return;
        }

        _reminding = task;
        _editing = null;
        _entry = task.RemindAt is { } at ? at.ToString(ToDoTask.ReminderFormat, CultureInfo.InvariantCulture) : string.Empty;
        _entryError = task.IsComplete ? UiText.Get("ToDo.ReminderNeedsOpenTask", "Mark the task open to remind you of it") : null;
        StateHasChanged();
    }

    /// <summary>Sets, or with an empty entry clears, the reminder of the task <see cref="OpenReminder"/> was opened for.</summary>
    private void CommitReminder(ToDoTask reminded)
    {
        var current = _store.Visible(true).FirstOrDefault(t => t.Id == reminded.Id);
        if (current is null)
        {
            _reminding = null;
            _entry = null;
            StateHasChanged();
            return;
        }

        if (current.IsComplete)
        {
            _entryError = UiText.Get("ToDo.ReminderNeedsOpenTask", "Mark the task open to remind you of it");
        }
        else if (ToDoTask.TryParseReminder(_entry!, _dateTimeProviderService.Now, out var remindAt, out var error))
        {
            _store.Update(current with { RemindAt = remindAt });
            _selectedId = current.Id;
            _reminding = null;
            _entry = null;
            _entryError = null;
        }
        else
        {
            _entryError = error;
        }

        StateHasChanged();
    }

    /// <summary>When the task's reminder is, as the list shows it: the time alone when it is today, else the date and time.</summary>
    private string ReminderText(ToDoTask task)
    {
        if (task.RemindAt is not { } at) return string.Empty;
        return DateOnly.FromDateTime(at) == _today ? at.ToString("HH:mm", CultureInfo.InvariantCulture) : at.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture);
    }

    private void AskToDelete()
    {
        if (Selected is not null)
        {
            _confirmingDelete = true;
            StateHasChanged();
        }
    }

    private void OpenEntry()
    {
        _entry = string.Empty;
        _entryError = null;
        StateHasChanged();
    }

    private void CommitEntry()
    {
        if (_reminding is { } reminded)
        {
            CommitReminder(reminded);
            return;
        }

        var id = _editing?.Id ?? Guid.NewGuid();
        if (ToDoTask.TryParse(_entry!, id, _dateTimeProviderService.Now, out var task, out var error) && task is not null)
        {
            if (_editing is { } original)
            {
                // Done stays done. The line can only say "!" (high): without it a high task becomes normal, and a low one stays low.
                var priority = original.Priority;
                if (task.Priority == ToDoPriority.High) priority = ToDoPriority.High;
                else if (original.Priority == ToDoPriority.High) priority = ToDoPriority.Normal;
                _store.Update(task with { IsComplete = original.IsComplete, Priority = priority });
                _editing = null;
            }
            else
            {
                _store.Add(task);
            }

            _selectedId = id;
            _entry = null;
            _entryError = null;
        }
        else
        {
            _entryError = error;
        }

        StateHasChanged();
    }

    private void ToggleSelected()
    {
        var task = Selected;
        if (task is null)
        {
            return;
        }

        // A done task is not reminded of anything, so completing one clears its reminder; reopening it leaves none behind.
        _store.Update(task with { IsComplete = !task.IsComplete, RemindAt = task.IsComplete ? task.RemindAt : null });
        _selectedId = task.Id;
        StateHasChanged();
    }

    private void CyclePriority()
    {
        var task = Selected;
        if (task is null)
        {
            return;
        }

        _store.Update(task with { Priority = ToDoTask.NextPriority(task.Priority) });
        _selectedId = task.Id;
        StateHasChanged();
    }

    /// <summary>Removes the highlighted task and moves the highlight to the one that took its row.</summary>
    private void DeleteSelected()
    {
        var visible = Visible;
        var task = Selected;
        if (task is null)
        {
            return;
        }

        var index = visible.ToList().FindIndex(t => t.Id == task.Id);
        _store.Remove(task.Id);
        var remaining = Visible;
        var next = remaining.ElementAtOrDefault(index) ?? remaining.ElementAtOrDefault(index - 1);
        _selectedId = next?.Id;
        StateHasChanged();
    }

    private bool MoveSelection(int delta)
    {
        var visible = Visible;
        var index = visible.ToList().FindIndex(t => t.Id == Selected?.Id);
        return SelectAt(index + delta);
    }

    private bool SelectAt(int index)
    {
        var visible = Visible;
        if (visible.Count == 0)
        {
            return true;
        }

        _selectedId = visible[Math.Clamp(index, 0, visible.Count - 1)].Id;
        StateHasChanged();
        return true;
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);

        if (ViewSize.IsEmpty)
        {
            return;
        }

        var iw = (int)ViewSize.Width - 2;
        var ih = (int)ViewSize.Height - 2;
        if (iw <= 0 || ih <= 0)
        {
            return;
        }

        var colorScheme = ThemeService.CurrentColorScheme;
        for (var row = 0; row < ih; row++)
        {
            Put(buffer, 0, row, iw, string.Empty, colorScheme.Foreground, colorScheme.Background);
        }

        DrawHeader(buffer, iw, colorScheme);
        DrawEntry(buffer, iw, colorScheme);
        Put(buffer, 1, ih - 1, iw - 2, iConsole.Localization.UiText.Get("ToDo.Hint", "Space done  N new  E edit  R remind  P priority  D delete  H done  Esc close").FitHints(iw - 2), colorScheme.Foreground, colorScheme.Background);
    }

    private void DrawHeader(IBuffer buffer, int iw, ColorScheme colorScheme)
    {
        // The counts sit at the right edge of the first row, where the table's titles are not.
        var open = _store.Visible(false).Count;
        var title = $"{open} open  ·  {_store.Visible(true).Count - open} done";
        if (title.Length > iw - 2)
        {
            title = $"{open} open";
        }

        Put(buffer, iw - title.Length - 1, 0, title.Length, title, colorScheme.DisabledForeground, colorScheme.Background);
    }

    private void DrawEntry(IBuffer buffer, int iw, ColorScheme colorScheme)
    {
        var y = 2 + ListRows + 1;
        if (_confirmingDelete && Selected is { } doomed)
        {
            Put(buffer, 1, y, iw - 2, string.Format(iConsole.Localization.UiText.Get("Prompt.DeleteNamed", "Delete \"{0}\"? (y/n)"), doomed.Subject), colorScheme.Error, colorScheme.Background);
        }
        else if (_reminding is not null)
        {
            Put(buffer, 1, y, iw - 2, string.Format(iConsole.Localization.UiText.Get("ToDo.ReminderEntry", "Remind me at: {0}_"), _entry), colorScheme.SelectedFocusedForeground, colorScheme.Background);
            if (_entryError is not null)
            {
                Put(buffer, 1, y + 1, iw - 2, _entryError, colorScheme.Error, colorScheme.Background);
            }
        }
        else if (_entry is not null)
        {
            Put(buffer, 1, y, iw - 2, $"{(_editing is null ? "New" : "Change")} task: {_entry}_", colorScheme.SelectedFocusedForeground, colorScheme.Background);
            if (_entryError is not null)
            {
                Put(buffer, 1, y + 1, iw - 2, _entryError, colorScheme.Error, colorScheme.Background);
            }
        }
        else
        {
            Put(buffer, 1, y, iw - 2, "N: new task, e.g. !Renew passport @2026-11-01  (! = high priority)", colorScheme.DisabledForeground, colorScheme.Background);
        }
    }

    private void Put(IBuffer buffer, int x, int y, int width, string text, Color foreground, Color background)
    {
        if (width <= 0)
        {
            return;
        }

        var clipped = text.Length > width ? text[..width] : text.PadRight(width);
        buffer.Write(
            ZOrder,
            new Position(AbsolutePosition.X + 1 + x, AbsolutePosition.Y + 1 + y),
            new Size(width, 1),
            new ConxelString(clipped, foreground, background));
    }

    #region Test seams

    internal string? EntryForTest => _entry;
    internal bool ConfirmingDeleteForTest => _confirmingDelete;
    internal string? EntryErrorForTest => _entryError;
    internal ToDoTask? SelectedForTest => Selected;

    #endregion
}
