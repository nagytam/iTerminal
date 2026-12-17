using iConsole.Commands;
using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Alt+F9: the drives, and ejecting, formatting and disk images. Its layout is in <c>DiskManagerDialog.xaml</c>.</summary>
public sealed partial class DiskManagerDialog : XamlDialog
{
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
        base.OnIdle();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", "Open");
        yield return ("E", "Eject");
        yield return ("F", "Format");
        yield return ("M", "Disk image");
        yield return ("R", "Refresh");
        yield return ("/", "Filter");
        yield return ("Esc", "Close");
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
            return await base.HandleKeyEventAsync(keyEvent);
        }
        if (plain && keyEvent.KeyChar == '/')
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
