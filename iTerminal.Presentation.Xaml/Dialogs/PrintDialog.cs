using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.Printing;
using iTerminal.Presentation.Xaml.Controls;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Ctrl+P: print and the printer's queue. The file, printer and copies lines, the queue as a table with its columns, then the status
/// and the keys, as the original lays them out. Its layout is in <c>PrintDialog.xaml</c>.
/// </summary>
public sealed partial class PrintDialog : XamlDialog
{
    private const int DialogWidth = 84;
    private const int DialogHeight = 22;
    private const int MaxListRows = 12;
    private const int IdWidth = 5;
    private const int OwnerWidth = 10;
    private const int StateWidth = 8;

    // The queue shows what the height leaves: the frame, the three lines, the column titles, a gap, then the status and the keys.
    private int ListRows => Math.Clamp((int)ViewSize.Height - 10, 1, MaxListRows);

    // The rows the table shows, so a change of the queue is copied across only when it is one.
    private IReadOnlyList<PrintRow> _appliedRows = [];

    public PrintDialog(IThemeService themeService, IServiceProvider services, PrintModel model)
        : base("Print", themeService)
    {
        ViewModel = model;
        InitializeComponent(services);
        Queue.RowForeground = row => row.Job.State == PrintJobState.Error ? ThemeService.CurrentColorScheme.Error : null;
        // The table takes Enter while it has rows, so the key arrives as a row activation rather than through the keys below.
        Queue.RowActivated += (_, _) => OnEnterOnRow();
        ConfigureColumns();
    }

    public PrintModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => Queue;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(DialogWidth, Parent.ViewSize.Width), Math.Min(DialogHeight, Parent.ViewSize.Height));

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (ViewModel.IsAsking)
        {
            yield return ("Y", UiText.Get("DialogHint.CancelJobYes", "Cancel the print job"));
            yield return ("Any other key", UiText.Get("DialogHint.KeepJob", "Keep the print job"));
            yield break;
        }

        yield return ("Enter", UiText.Get("DialogHint.PrintFile", "Print the file"));
        yield return ("Left/Right", UiText.Get("DialogHint.ChoosePrinter", "Choose the printer"));
        yield return ("+ / -", UiText.Get("DialogHint.Copies", "More or fewer copies"));
        yield return ("Up/Down", UiText.Get("DialogHint.ChooseJob", "Choose a print job"));
        yield return ("P", UiText.Get("DialogHint.HoldOrResumeJob", "Hold or resume the job"));
        yield return ("Delete", UiText.Get("DialogHint.CancelJobAsks", "Cancel the job (asks first)"));
        yield return ("F5", UiText.Get("DialogHint.RefreshQueue", "Read the queue again"));
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        var inner = Math.Max(0, ViewSize.Width - 2);
        Surface.Place(FileLine, 1, 1, inner, 1);
        Surface.Place(PrinterLine, 1, 2, inner, 1);
        Surface.Place(CopiesLine, 1, 3, inner, 1);
        // The column titles are the first row of the table; the queue shows ListRows rows under them.
        Surface.Place(Queue, 1, 4, inner, ListRows + 1);
        Queue.ScrollableModel.ViewSize = new Size(Queue.ViewSize.Width, ListRows);
        Surface.Place(StatusLine, 2, ListRows + 7, Math.Max(0, ViewSize.Width - 4), 1);
        Surface.Place(HintLine, 2, ListRows + 8, Math.Max(0, ViewSize.Width - 4), 1);
        ConfigureColumns();
        SyncRows();
        SyncLines();
    }

    public override async Task ShowAsync()
    {
        SyncRows();
        SyncLines();
        await base.ShowAsync();
    }

    public override void OnIdle()
    {
        // The table's cursor is taken first, so the Tick that may replace the queue keeps the row the user chose.
        TakeCursorFromTable();
        ViewModel.Tick();
        base.OnIdle();
        SyncRows();
        SyncLines();
    }

    public override void Close()
    {
        ViewModel.Dispose();
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        TakeCursorFromTable();
        bool handled = HandlePrintKey(keyEvent) || await base.HandleKeyEventAsync(keyEvent);
        SyncLines();
        return handled;
    }

    private bool HandlePrintKey(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down || keyEvent.Control || keyEvent.Alt)
        {
            return false;
        }

        // The question is answered by y; any other key, Esc included, only withdraws it.
        if (ViewModel.IsAsking)
        {
            ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
            return true;
        }

        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.Enter:
                ViewModel.Print();
                return true;
            case ConsoleKey.LeftArrow:
                ViewModel.ChoosePrinter(-1);
                return true;
            case ConsoleKey.RightArrow:
                ViewModel.ChoosePrinter(1);
                return true;
            case ConsoleKey.Delete:
                ViewModel.AskCancel();
                return true;
            case ConsoleKey.F5:
                ViewModel.ReadQueue();
                return true;
        }

        switch (keyEvent.KeyChar)
        {
            case '+':
                ViewModel.ChangeCopies(1);
                return true;
            case '-':
                ViewModel.ChangeCopies(-1);
                return true;
            case 'p' or 'P':
                ViewModel.HoldOrResume();
                return true;
        }

        return false;
    }

    /// <summary>Enter on the queue prints, as it does on an empty one; while a cancel is asked, Enter keeps the job.</summary>
    private void OnEnterOnRow()
    {
        if (ViewModel.IsAsking)
        {
            ViewModel.Answer(false);
        }
        else
        {
            ViewModel.Print();
        }

        SyncLines();
    }

    /// <summary>The row the table's cursor is on becomes the model's current job.</summary>
    private void TakeCursorFromTable()
    {
        if (Queue.SelectedRow is { } row && _appliedRows.Contains(row))
        {
            ViewModel.Current = row;
        }
    }

    /// <summary>Copies the queue and the cursor from the model to the table.</summary>
    private void SyncRows()
    {
        var jobs = ViewModel.Jobs;
        if (!jobs.SequenceEqual(_appliedRows))
        {
            _appliedRows = jobs;
            Queue.Rows.ReplaceAll(jobs.ToList());
        }

        var index = ViewModel.Current is { } current ? jobs.ToList().IndexOf(current) : -1;
        var model = Queue.ScrollableModel;
        model.CursorPosition.Y = Math.Max(0, index);

        // Before the first layout the table has no height, and scrolling to a cursor in an empty view would hide row 0.
        if (model.ViewSize.Height > 0)
        {
            model.ScrollToVisible();
        }

        model.Update();
        Queue.EmptyText = ViewModel.PrintersLoaded
            ? UiText.Get("Print.QueueEmpty", "The queue is empty.")
            : UiText.Get("Print.Reading", "Reading the printers…");
    }

    private void SyncLines()
    {
        FileLine.Text = ViewModel.FileLine;
        PrinterLine.Text = ViewModel.PrinterLine;
        CopiesLine.Text = ViewModel.CopiesLine;
        StatusLine.Text = ViewModel.Status;
        HintLine.Text = (ViewModel.IsAsking
            ? UiText.Get("Print.Hint.Confirm", "y cancels the job  any other key keeps it")
            : UiText.Get("Print.Hint.List", "Enter print  ←→ printer  +/- copies  P hold/resume  Del cancel  F5 refresh  Esc close"))
            .FitHints(Math.Max(0, (int)ViewSize.Width - 4));
    }

    /// <summary>Id, Document, Owner and State. The document takes the width that is left.</summary>
    private void ConfigureColumns()
    {
        int documentWidth = Math.Max(8, (int)Queue.ViewSize.Width - IdWidth - OwnerWidth - StateWidth - 3);
        Queue.Columns.Clear();
        Queue.Columns.Add(new ColumnDefinition<PrintRow>("Id", IdWidth, row => row.Job.Id.ToString(), TextAlignment.Right));
        Queue.Columns.Add(new ColumnDefinition<PrintRow>("Document", documentWidth, row => row.Job.Document));
        Queue.Columns.Add(new ColumnDefinition<PrintRow>("Owner", OwnerWidth, row => row.Job.Owner));
        Queue.Columns.Add(new ColumnDefinition<PrintRow>("State", StateWidth, row => StateLabel(row.Job.State)));
    }

    private static string StateLabel(PrintJobState state) => state switch
    {
        PrintJobState.Printing => UiText.Get("Print.State.Printing", "Printing"),
        PrintJobState.Held => UiText.Get("Print.State.Held", "Held"),
        PrintJobState.Error => UiText.Get("Print.State.Error", "Error"),
        _ => UiText.Get("Print.State.Queued", "Queued"),
    };
}
