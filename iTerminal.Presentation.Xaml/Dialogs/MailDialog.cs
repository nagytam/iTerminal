using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Mail;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+W: the mail. Its layout is in <c>MailDialog.xaml</c>.</summary>
public sealed partial class MailDialog : XamlDialog
{
    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;
    private readonly MailAccountStore _accounts;
    private readonly IMailService _mail;
    private readonly IPasswordManager _passwords;

    public MailDialog(IThemeService themeService, IServiceProvider services, MailAccountStore accounts, IMailService mail, IPasswordManager passwords)
        : base("Mail", themeService)
    {
        _theme = themeService;
        _services = services;
        _accounts = accounts;
        _mail = mail;
        _passwords = passwords;
        ViewModel = new MailModel(accounts, mail, passwords);
        InitializeComponent(services, ViewModel);
    }

    public MailModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => Inbox;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Dispose();
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            var key = char.ToLowerInvariant(keyEvent.KeyChar);
            if (ViewModel.IsAsking)
            {
                if (key is 'y' or 'n')
                {
                    ViewModel.Answer(key == 'y');
                }
                return true;
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter:
                    ViewModel.Read();
                    return true;
                case ConsoleKey.Delete:
                    ViewModel.Delete();
                    return true;
                case ConsoleKey.PageUp:
                    ViewModel.Scroll(-5);
                    return true;
                case ConsoleKey.PageDown:
                    ViewModel.Scroll(5);
                    return true;
            }
            switch (key)
            {
                case 'd':
                    ViewModel.Delete();
                    return true;
                case 'f':
                    ViewModel.Refresh();
                    return true;
                case 'c':
                    await ComposeAsync(string.Empty, string.Empty);
                    return true;
                case 'r' when ViewModel.Item is { } item:
                    await ComposeAsync(item.From, item.Subject.StartsWith("Re:", StringComparison.OrdinalIgnoreCase) ? item.Subject : $"Re: {item.Subject}");
                    return true;
                case 'r':
                    ViewModel.Status = "Read the message first (Enter), then reply.";
                    return true;
                case 's':
                    await ShowDialogAsync(new MailAccountDialog(_theme, _services,
                        new MailAccountModel(_accounts, _passwords, ViewModel.Account), ViewModel.Refresh));
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    private async Task ComposeAsync(string to, string subject)
    {
        if (ViewModel.Account is not { SmtpHost.Length: > 0 } account)
        {
            ViewModel.Status = "Set up an outgoing server first (s).";
            return;
        }
        var compose = new ComposeModel(_mail, account, ViewModel.PasswordOf(account), to, subject);
        await ShowDialogAsync(new ComposeDialog(_theme, _services, compose, () => ViewModel.Status = "Sent."));
    }
}

/// <summary>A message being written. Its layout is in <c>ComposeDialog.xaml</c>.</summary>
public sealed partial class ComposeDialog : XamlDialog
{
    private readonly Action _sent;

    public ComposeDialog(IThemeService themeService, IServiceProvider services, ComposeModel model, Action sent)
        : base("New message", themeService)
    {
        ViewModel = model;
        _sent = sent;
        InitializeComponent(services, ViewModel);
    }

    public ComposeModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => ViewModel.To.Length > 0 ? BodyBox : ToBox;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        if (ViewModel.Tick())
        {
            _sent();
            Close();
            return;
        }
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (TabCycle.Handle(keyEvent, ToBox, SubjectBox, BodyBox))
        {
            return true;
        }
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.Control && !keyEvent.Alt)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.S:
                    ViewModel.Send(string.Join('\n', BodyBox.TextModel.Lines.AsArray()));
                    return true;
                case ConsoleKey.L:
                    ViewModel.LookUp();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>The mail account. Its layout is in <c>MailAccountDialog.xaml</c>.</summary>
public sealed partial class MailAccountDialog : FormXamlDialog
{
    private readonly Action _saved;

    public MailAccountDialog(IThemeService themeService, IServiceProvider services, MailAccountModel model, Action saved)
        : base("Mail account", themeService)
    {
        ViewModel = model;
        _saved = saved;
        InitializeComponent(services, ViewModel);
    }

    public MailAccountModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => NameBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width, Math.Min(13, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (!ViewModel.Save(SecretBox.Text ?? string.Empty))
        {
            return false;
        }
        _saved();
        return true;
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent) =>
        TabCycle.Handle(keyEvent, NameBox, PopHostBox, PopPortBox, PopTlsBox, SmtpHostBox, SmtpPortBox, SmtpTlsBox, UserBox,
            SecretBox, FromBox, LdapHostBox, LdapPortBox, LdapTlsBox, BaseBox, BindBox)
        || await base.HandleKeyEventAsync(keyEvent);
}
