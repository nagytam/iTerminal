using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Ctrl+Shift+E: encrypts or decrypts files with a passphrase. The passphrase is read from the masked boxes when the run starts and the
/// boxes are cleared at once; it is never bound to the model. Closing the dialog stops a run. Its layout is in <c>EncryptionDialog.xaml</c>.
/// </summary>
public sealed partial class EncryptionDialog : XamlDialog
{
    private readonly Func<IReadOnlyList<string>, Task> _deleteOriginals;
    private readonly Action<string> _finished;
    private bool _reported;

    public EncryptionDialog(IThemeService themeService, IServiceProvider services, EncryptionModel model, Func<IReadOnlyList<string>, Task> deleteOriginals, Action<string> finished)
        : base("Encryption", themeService)
    {
        ViewModel = model;
        _deleteOriginals = deleteOriginals;
        _finished = finished;
        InitializeComponent(services, ViewModel);
    }

    public EncryptionModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => PassBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(80, Parent.ViewSize.Width), Math.Min(9, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        if (!_reported && ViewModel.Stage is EncryptionStage.AskingOriginals or EncryptionStage.Over)
        {
            _reported = true;
            _finished(ViewModel.Status);
        }
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Cancel();
        PassBox.Text = string.Empty;
        ConfirmBox.Text = string.Empty;
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        if (ViewModel.Stage == EncryptionStage.AskingOriginals && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            if (ViewModel.Answer(plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'y') is { } originals)
            {
                ViewModel.Deleting(Task.Run(() => _deleteOriginals(originals)));
            }
            return true;
        }
        if (plain && keyEvent.ConsoleKey == ConsoleKey.Enter)
        {
            if (ViewModel.Stage == EncryptionStage.Typing && ViewModel.Start(PassBox.Text, ConfirmBox.Text))
            {
                PassBox.Text = string.Empty;
                ConfirmBox.Text = string.Empty;
            }
            return true;
        }
        if (ViewModel.Stage != EncryptionStage.Typing && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>Ctrl+Shift+F8: overwrites and deletes files; Enter twice. Its layout is in <c>WipeDialog.xaml</c>.</summary>
public sealed partial class WipeDialog : XamlDialog
{
    private readonly Action<string> _finished;

    public WipeDialog(IThemeService themeService, IServiceProvider services, WipeModel model, Action<string> finished)
        : base("Secure wipe", themeService)
    {
        ViewModel = model;
        _finished = finished;
        InitializeComponent(services, ViewModel);
    }

    public WipeModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => PatternBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(110, Parent.ViewSize.Width), Math.Min(10, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        if (ViewModel.Tick())
        {
            _finished(ViewModel.Status);
        }
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Cancel();
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.Enter && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            ViewModel.Confirm();
            return true;
        }
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            // Any other key withdraws an armed wipe, then does what it does (the pattern box still opens).
            ViewModel.Disarm();
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>Strips the metadata from pictures; Enter twice. Its layout is in <c>StripMetadataDialog.xaml</c>.</summary>
public sealed partial class StripMetadataDialog : XamlDialog
{
    private readonly Action<string> _finished;

    public StripMetadataDialog(IThemeService themeService, IServiceProvider services, StripMetadataModel model, Action<string> finished)
        : base("Strip metadata", themeService)
    {
        ViewModel = model;
        _finished = finished;
        InitializeComponent(services, ViewModel);
    }

    public StripMetadataModel ViewModel { get; }

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(100, Parent.ViewSize.Width), Math.Min(9, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        if (ViewModel.Tick())
        {
            _finished(ViewModel.Status);
        }
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.Enter && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            ViewModel.Confirm();
            return true;
        }
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            ViewModel.Disarm();
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
