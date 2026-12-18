using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.Wipe;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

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
        : base("Encrypt / decrypt files", themeService)
    {
        ViewModel = model;
        _deleteOriginals = deleteOriginals;
        _finished = finished;
        InitializeComponent(services, ViewModel);
        RunButton.Title = "Run";
        RunButton.Command = new ButtonCommand("Run", RunAsync);
        CancelButton.Title = "Cancel";
        CancelButton.Command = new ButtonCommand("Cancel", () => { Close(); return Task.CompletedTask; });
    }

    /// <summary>One of the buttons: it runs the same action as its key.</summary>
    private sealed class ButtonCommand(string title, Func<Task> run) : Command
    {
        public override string Title => title;

        public override Task ExecuteAsync(object? args) => run();
    }

    /// <summary>Run: starts the encryption with the passphrase in the boxes, as Enter does.</summary>
    private Task RunAsync()
    {
        if (ViewModel.Stage == EncryptionStage.Typing && ViewModel.Start(PassBox.Text, ConfirmBox.Text))
        {
            PassBox.Text = string.Empty;
            ConfirmBox.Text = string.Empty;
        }
        return Task.CompletedTask;
    }

    public EncryptionModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => PassBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(72, Parent.ViewSize.Width), Math.Min(14, Parent.ViewSize.Height));

    public override IEnumerable<(string Key, string Description)> GetKeyHints() => EncryptionModel.KeyHints;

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

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(78, Parent.ViewSize.Width), Math.Min(16, Parent.ViewSize.Height));

    /// <summary>The footer sits in the border, as the original draws it; the key bar keeps only the keys every dialog answers.</summary>
    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var colorScheme = ThemeService.CurrentColorScheme;
        GetColor(colorScheme, GetVisualState(), out var foreground, out _);
        var width = (int)ViewSize.Width;
        var footer = ViewModel.Footer.FitHints(Math.Max(0, width - 4));
        var bottom = Border.BottomLeft + Border.Horizontal.Repeat(width - 2) + Border.BottomRight;
        var bottomLine = new ConxelString(StringHelper.AlignCenter(bottom, footer), foreground, colorScheme.Background);
        buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + ViewSize.Height - 1), new Size(bottomLine.Count, 1), bottomLine);
    }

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
            // The footer says Enter:close once the wipe is over; before that Enter arms it, then runs it.
            if (ViewModel.IsOver)
            {
                Close();
                return true;
            }
            ViewModel.Confirm();
            return true;
        }
        if (keyEvent.KeyPressType == KeyPressType.Down && ViewModel.IsChoosing && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.D1 or ConsoleKey.NumPad1:
                    ViewModel.Choose(WipePattern.Random);
                    return true;
                case ConsoleKey.D3 or ConsoleKey.NumPad3:
                    ViewModel.Choose(WipePattern.ThreePass);
                    return true;
                case ConsoleKey.D7 or ConsoleKey.NumPad7:
                    ViewModel.Choose(WipePattern.SevenPass);
                    return true;
                case ConsoleKey.UpArrow or ConsoleKey.LeftArrow:
                    ViewModel.Step(-1);
                    return true;
                case ConsoleKey.DownArrow or ConsoleKey.RightArrow:
                    ViewModel.Step(1);
                    return true;
            }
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

/// <summary>Ctrl+Shift+F7: the file's signatures, and signing it. Its layout is in <c>SignatureDialog.xaml</c>.</summary>
public sealed partial class SignatureDialog : XamlDialog
{
    private readonly Action<string> _finished;
    private readonly INotificationService? _notifications;
    private bool _wasBusy;

    public SignatureDialog(IThemeService themeService, IServiceProvider services, SignatureModel model, Action<string> finished)
        : base("Signatures", themeService)
    {
        ViewModel = model;
        _finished = finished;
        _notifications = services.GetService<INotificationService>();
        InitializeComponent(services, ViewModel);
        ViewModel.Start();
    }

    public SignatureModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => KeyBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(80, Parent.ViewSize.Width), Math.Min(18, Parent.ViewSize.Height));

    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var colorScheme = ThemeService.CurrentColorScheme;
        GetColor(colorScheme, GetVisualState(), out var foreground, out _);
        BorderFooter.Draw(buffer, ZOrder, AbsolutePosition, ViewSize, colorScheme, foreground, SignatureModel.Footer((int)ViewSize.Width - 4));
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints() => SignatureModel.KeyHints;

    public override void OnIdle()
    {
        ViewModel.Tick();
        if (ViewModel.TakeNotice() is { } notice)
        {
            // A signing's outcome and a refused request are notifications, as the original reports them; the box keeps the verdicts.
            _notifications?.Notify(notice.Title, notice.Body, notice.Failed ? NotificationSeverity.Error : NotificationSeverity.Success);
        }
        if (_wasBusy && !ViewModel.IsBusy)
        {
            _finished(ViewModel.Status);
        }
        _wasBusy = ViewModel.IsBusy;
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.F2:
                    ViewModel.Sign(iTerminal.Security.Signing.SignatureMethod.Gpg);
                    return true;
                case ConsoleKey.F3:
                    ViewModel.Sign(iTerminal.Security.Signing.SignatureMethod.Authenticode);
                    return true;
                case ConsoleKey.F4:
                    ViewModel.Sign(iTerminal.Security.Signing.SignatureMethod.Pem);
                    return true;
                case ConsoleKey.F5:
                    ViewModel.Verify(withPublicKey: true);
                    return true;
                case ConsoleKey.R when !KeyBox.IsFocused:
                    ViewModel.Verify(withPublicKey: false);
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>Security > Streams: alternate data streams or extended attributes. Its layout is in <c>StreamsDialog.xaml</c>.</summary>
public sealed partial class StreamsDialog : XamlDialog
{
    public StreamsDialog(IThemeService themeService, IServiceProvider services, StreamsModel model)
        : base("Streams and attributes", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        ViewModel.Read();
    }

    public StreamsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => StreamList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width * 9 / 10, Math.Min(20, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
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
        if (plain)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.H:
                    ViewModel.ToggleHex();
                    return true;
                case ConsoleKey.Delete:
                    ViewModel.AskDelete();
                    return true;
                case ConsoleKey.R:
                    ViewModel.Read();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
