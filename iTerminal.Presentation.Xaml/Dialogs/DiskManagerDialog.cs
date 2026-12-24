using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Controls;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Alt+F9: the drives, and ejecting, formatting and disk images. Its layout is in <c>DiskManagerDialog.xaml</c>: the
/// table, a six-line details pane for the drive under the cursor, the count, and the five buttons with Close on the bottom row.
/// </summary>
public sealed partial class DiskManagerDialog : XamlDialog
{
    private const int DetailRows = DiskManagerModel.DetailRowCount;
    private const int ChromeRows = 3 + DetailRows;

    private readonly IServiceProvider _services;
    private readonly Action<string> _open;
    private readonly Func<DiskImageDialog> _imageDialog;

    /// <param name="open">Opens a drive's root in the panel; the dialog closes first.</param>
    /// <param name="imageDialog">The disk image dialog, M.</param>
    public DiskManagerDialog(IThemeService themeService, IServiceProvider services, DiskManagerModel model, Action<string> open, Func<DiskImageDialog> imageDialog)
        : base("Disk manager", themeService)
    {
        _services = services;
        _open = open;
        _imageDialog = imageDialog;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        FilterBox.Placeholder = "drive, label, type or file system";
        Scroll.ScrollBarOrientation = Orientation.Vertical;
        Scroll.ScrollableModel = DiskList.ScrollableModel;
        OpenButton.Title = "Open";
        OpenButton.Command = new DiskCommand("Open", () => Task.Run(OpenSelected), () => ViewModel.Current is not null, ThemeService);
        EjectButton.Title = "Eject";
        EjectButton.Command = new DiskCommand("Eject", () => Task.Run(ViewModel.AskEject), () => ViewModel.Current is not null, ThemeService);
        FormatButton.Title = "Format";
        FormatButton.Command = new DiskCommand("Format", FormatAsync, () => ViewModel.Current is not null, ThemeService);
        ImageButton.Title = "Disk image";
        ImageButton.Command = new DiskCommand("Disk image", ImageAsync, () => true, ThemeService);
        RefreshButton.Title = "Refresh";
        RefreshButton.Command = new DiskCommand("Refresh", () => Task.Run(ViewModel.Read), () => true, ThemeService);
        ViewModel.Read();
    }

    /// <summary>One of the buttons: it runs the same action as its key.</summary>
    private sealed class DiskCommand(string title, Func<Task> run, Func<bool> enabled, IThemeService themeService) : Command
    {
        public override string Title => title;

        public override bool CanExecute() => enabled();

        public override Task ExecuteAsync(object? args) => run();
    }

    private void OpenSelected()
    {
        if (ViewModel.Current is not { } row)
        {
            return;
        }
        Close();
        _open(row.Disk.Root);
    }

    private async Task FormatAsync()
    {
        if (ViewModel.Format() is { } form)
        {
            await ShowDialogAsync(new FormatDriveDialog(ThemeService, _services, form, ViewModel.Report));
        }
    }

    private async Task ImageAsync() => await ShowDialogAsync(_imageDialog());

    public DiskManagerModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => DiskList;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.8;

    public override void OnIdle()
    {
        ViewModel.Tick();
        DiskList.EmptyText = ViewModel.EmptyText;
        StatusLabel.Text = ViewModel.StatusLine;
        var details = ViewModel.DetailLines;
        Detail0.Text = details[0];
        Detail1.Text = details[1];
        Detail2.Text = details[2];
        Detail3.Text = details[3];
        Detail4.Text = details[4];
        Detail5.Text = details[5];
        base.OnIdle();
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        if (Parent != null)
        {
            CenterInParent(Parent.ViewSize * 0.8);
        }

        var width = (int)ViewSize.Width;
        var height = (int)ViewSize.Height;
        var statusRow = height - 3;
        var buttonRow = height - 2;
        var detailsTop = statusRow - DetailRows;
        // Row 2 is the table's header; the rows go down to the row above the details, which stays blank.
        var tableHeight = Math.Max(3, detailsTop - 3);

        Surface.Place(FilterBox, 1, 1, Math.Max(1, width - 2), 1);
        FilterBox.ScrollableModel.ViewSize = FilterBox.ViewSize;

        Surface.Place(HeaderLine, 1, 2, Math.Max(1, width - 4), 1);
        Surface.Place(DiskList, 1, 3, Math.Max(1, width - 4), tableHeight - 1);
        DiskList.ScrollableModel.ViewSize = DiskList.ViewSize;
        ViewModel.Resize(Math.Max(1, width - 4));
        Surface.Place(Scroll, width - 2, 2, 1, tableHeight);

        var details = new[] { Detail0, Detail1, Detail2, Detail3, Detail4, Detail5 };
        for (var line = 0; line < DetailRows; line++)
        {
            Surface.Place(details[line], 2, detailsTop + line, Math.Max(1, width - 4), 1);
        }

        Surface.Place(StatusLabel, 2, statusRow, Math.Max(1, width - 4), 1);

        // A button that would push Close out of the frame is left out on a narrow terminal, the last one first; Close keeps its place.
        const int CloseMinWidth = 8;
        var x = 2;
        var buttonsFit = true;
        foreach (var button in new[] { OpenButton, EjectButton, FormatButton, ImageButton, RefreshButton })
        {
            var buttonWidth = button.Title.Length + 2;
            buttonsFit = buttonsFit && x + buttonWidth + 1 + CloseMinWidth <= width - 2;
            button.IsVisible = buttonsFit;
            if (buttonsFit)
            {
                Surface.Place(button, x, buttonRow, buttonWidth, 1);
                x += buttonWidth + 1;
            }
        }

        var closeX = Math.Min(x, Math.Max(2, width - 2 - CloseMinWidth));
        Surface.Place(Done, closeX, buttonRow, Math.Max(CloseMinWidth, width - closeX - 2), 1);
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", "Open the drive in the panel");
        yield return ("/", "Filter the drives (Esc clears the filter)");
        yield return ("T", "Show one kind of drive, then all again");
        yield return ("Ctrl+Left/Right", "Choose the column to sort by (table focused)");
        yield return ("Ctrl+Down", "Reverse the sort order");
        yield return ("R", "Read the drive under the cursor again");
        yield return ("E", "Eject the drive");
        yield return ("F", "Format the drive");
        yield return ("M", "Mount a disk image");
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
        // In the filter the letters are typed; Enter or Down leaves it for the list.
        if (FilterBox.IsFocused)
        {
            if (keyEvent.ConsoleKey is ConsoleKey.Enter or ConsoleKey.DownArrow)
            {
                DiskList.SetFocus();
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.Escape && ViewModel.TakeBackOneLayer())
            {
                return true;
            }
            return await base.HandleKeyEventAsync(keyEvent);
        }
        if (keyEvent.ConsoleKey == ConsoleKey.Escape && ViewModel.TakeBackOneLayer())
        {
            return true;
        }
        // Ctrl+Left and Ctrl+Right choose the sort column while the table has focus; Ctrl+Down reverses the order.
        if (DiskList.IsFocused && keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey is ConsoleKey.LeftArrow or ConsoleKey.RightArrow)
        {
            ViewModel.StepSort(keyEvent.ConsoleKey == ConsoleKey.RightArrow ? 1 : -1);
            return true;
        }
        if (keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey == ConsoleKey.DownArrow)
        {
            ViewModel.ReverseSort();
            return true;
        }
        if (keyEvent.KeyChar == '/' && plain)
        {
            FilterBox.SetFocus();
            return true;
        }
        if (plain)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter when ViewModel.Current is not null:
                    OpenSelected();
                    return true;
                case ConsoleKey.T:
                    ViewModel.CycleKind();
                    return true;
                case ConsoleKey.E:
                    ViewModel.AskEject();
                    return true;
                case ConsoleKey.F:
                    await FormatAsync();
                    return true;
                case ConsoleKey.M:
                    await ImageAsync();
                    return true;
                case ConsoleKey.R:
                    ViewModel.Read();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>The frame's bottom line names the keys; the key bar shows the rest.</summary>
    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var colorScheme = ThemeService.CurrentColorScheme;
        GetColor(colorScheme, GetVisualState(), out var foreground, out _);
        var width = (int)ViewSize.Width;
        var footer = (" " + DiskManagerModel.Footer + " ").FitHints(Math.Max(0, width - 4));
        var bottom = Border.BottomLeft + Border.Horizontal.Repeat(width - 2) + Border.BottomRight;
        var bottomLine = new ConxelString(StringHelper.AlignCenter(bottom, footer), foreground, colorScheme.Background);
        buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + ViewSize.Height - 1), new Size(bottomLine.Count, 1), bottomLine);
    }
}

/// <summary>Formats a drive once its letter is typed back. Its layout is in <c>FormatDriveDialog.xaml</c>.</summary>
public sealed partial class FormatDriveDialog : XamlDialog
{
    private readonly Action<string> _formatted;

    public FormatDriveDialog(IThemeService themeService, IServiceProvider services, FormatDriveModel model, Action<string> formatted)
        : base("Format drive", themeService)
    {
        ViewModel = model;
        _formatted = formatted;
        InitializeComponent(services, ViewModel);
    }

    public FormatDriveModel ViewModel { get; }

    /// <summary>What the last format said once it worked.</summary>
    public string? Done => ViewModel.Done;

    protected override iConsole.Controls.IControl? InitialFocus => ConfirmBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(80, Parent.ViewSize.Width), Math.Min(11, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        if (ViewModel.Done is { } done)
        {
            Close();
            _formatted(done);
        }
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.Enter && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            ViewModel.Start();
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
