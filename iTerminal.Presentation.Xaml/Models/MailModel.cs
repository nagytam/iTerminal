using iTerminal.Application.Services;
using iTerminal.Application.Services.Mail;
using iTerminal.Domain.Model.Mail;
using iTerminal.Domain.Model.Passwords;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A message of the inbox.</summary>
public sealed record MailRow(MailListing Listing)
{
    public override string ToString() => $"{Listing.From,-28} {Listing.Subject}";
}

/// <summary>The inbox of the first mail account. The server is only talked to from background tasks; deleting asks first.</summary>
public sealed class MailModel : ObservableModel, IDisposable
{
    public const string Keys = "Enter read  c write  r reply  d delete  f refresh  s account  Esc close";

    private readonly MailAccountStore _accounts;
    private readonly IMailService _mail;
    private readonly IPasswordManager _passwords;
    private readonly CancellationTokenSource _closed = new();
    private IReadOnlyList<MailRow> _rows = [];
    private MailRow? _current;
    private IReadOnlyList<string> _message = [];
    private MailItem? _item;
    private int _scroll;
    private string _status = string.Empty;
    private Task<IReadOnlyList<MailListing>>? _list;
    private Task<MailItem>? _read;
    private MailRow? _asked;

    public MailModel(MailAccountStore accounts, IMailService mail, IPasswordManager passwords)
    {
        _accounts = accounts;
        _mail = mail;
        _passwords = passwords;
        Refresh();
    }

    public MailAccount? Account => _accounts.Accounts.Count > 0 ? _accounts.Accounts[0] : null;

    public string PasswordOf(MailAccount account) => _passwords.GetSecret(account.SecretProfileId) ?? string.Empty;

    public IReadOnlyList<MailRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public MailRow? Current { get => _current; set => Set(ref _current, value); }

    public IReadOnlyList<string> Message
    {
        get => _message;
        private set
        {
            _message = value;
            OnPropertyChanged(nameof(Message));
        }
    }

    /// <summary>The message being read, which a reply answers.</summary>
    public MailItem? Item => _item;

    public string Status { get => _status; set => Set(ref _status, value); }

    public bool IsAsking => _asked is not null;

    public void Refresh()
    {
        if (Account is not { } account)
        {
            Status = "No account yet. Press s to set one up.";
            return;
        }
        if (account.PopHost.Length == 0)
        {
            Status = "The account has no incoming server.";
            return;
        }
        Status = "Reading the inbox…";
        var (password, token) = (PasswordOf(account), _closed.Token);
        _list = Task.Run(() => _mail.ListAsync(account, password, token), token);
    }

    public void Read()
    {
        if (Account is not { } account || _current is not { } row)
        {
            return;
        }
        Status = "Reading the message…";
        var (password, token) = (PasswordOf(account), _closed.Token);
        _read = Task.Run(() => _mail.ReadAsync(account, password, row.Listing.Number, token), token);
    }

    public void Delete()
    {
        if (_current is { } row)
        {
            _asked = row;
            Status = $"Delete \"{row.Listing.Subject}\" from the server? (y/n)";
        }
    }

    public void Answer(bool yes)
    {
        var row = _asked;
        _asked = null;
        if (!yes || row is null || Account is not { } account)
        {
            Status = "Nothing was deleted.";
            return;
        }
        Status = "Deleting…";
        var (password, token) = (PasswordOf(account), _closed.Token);
        _list = Task.Run(async () =>
        {
            await _mail.DeleteAsync(account, password, row.Listing.Number, token);
            return await _mail.ListAsync(account, password, token);
        }, token);
    }

    public void Scroll(int lines)
    {
        _scroll = Math.Clamp(_scroll + lines, 0, Math.Max(0, Text().Count - 1));
        Message = [.. Text().Skip(_scroll)];
    }

    public void Tick()
    {
        if (_list is { IsCompleted: true } listed)
        {
            _list = null;
            if (listed.IsCompletedSuccessfully)
            {
                var number = _current?.Listing.Number;
                Rows = [.. listed.Result.Select(listing => new MailRow(listing))];
                _current = Rows.FirstOrDefault(row => row.Listing.Number == number) ?? Rows.FirstOrDefault();
                OnPropertyChanged(nameof(Current));
                _item = null;
                Message = [];
                Status = $"{Rows.Count} message(s).";
            }
            else
            {
                Status = listed.Exception?.GetBaseException().Message ?? "Cancelled.";
            }
        }
        if (_read is { IsCompleted: true } read)
        {
            _read = null;
            if (read.IsCompletedSuccessfully)
            {
                _item = read.Result;
                _scroll = 0;
                Scroll(0);
                Status = string.Empty;
            }
            else
            {
                Status = read.Exception?.GetBaseException().Message ?? "Cancelled.";
            }
        }
    }

    public void Dispose()
    {
        _closed.Cancel();
        _closed.Dispose();
    }

    private List<string> Text() => _item is not { } item
        ? []
        : [$"From: {item.From}", $"To: {item.To}", $"Subject: {item.Subject}", $"Date: {item.Date}", string.Empty, .. item.Body.ReplaceLineEndings("\n").Split('\n')];
}

/// <summary>A message being written. Sending and the address book run on background tasks.</summary>
public sealed class ComposeModel(IMailService mail, MailAccount account, string password, string to = "", string subject = "") : ObservableModel
{
    public const string Keys = "Tab next field  Ctrl+S send  Ctrl+L look up the address  Esc cancel";

    private string _to = to;
    private string _subject = subject;
    private string _status = string.Empty;
    private Task? _send;
    private Task<IReadOnlyList<DirectoryPerson>>? _search;
    private IReadOnlyList<DirectoryPerson> _people = [];
    private int _person;

    public string To { get => _to; set => Set(ref _to, value); }

    public string Subject { get => _subject; set => Set(ref _subject, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public void Send(string body)
    {
        if (_send is not null)
        {
            return;
        }
        if (To.Trim().Length == 0)
        {
            Status = "Say who the message is for.";
            return;
        }
        Status = "Sending…";
        var (recipient, title) = (To.Trim(), Subject);
        _send = Task.Run(() => mail.SendAsync(account, password, recipient, title, body));
    }

    /// <summary>Looks the To field up in the directory; pressed again, offers the next one found.</summary>
    public void LookUp()
    {
        if (_people.Count > 0 && To == _people[_person].AsRecipient)
        {
            _person = (_person + 1) % _people.Count;
            To = _people[_person].AsRecipient;
            return;
        }
        var term = To.Trim();
        if (term.Length == 0 || _search is not null)
        {
            return;
        }
        Status = "Looking up…";
        _search = Task.Run(() => mail.SearchDirectoryAsync(account, password, term));
    }

    /// <summary>True when the message has gone.</summary>
    public bool Tick()
    {
        if (_search is { IsCompleted: true } found)
        {
            _search = null;
            if (found.IsCompletedSuccessfully)
            {
                _people = found.Result;
                _person = 0;
                if (_people.Count > 0)
                {
                    To = _people[0].AsRecipient;
                }
                Status = $"{_people.Count} found.";
            }
            else
            {
                Status = found.Exception?.GetBaseException().Message ?? "Cancelled.";
            }
        }
        if (_send is not { IsCompleted: true } sent)
        {
            return false;
        }
        _send = null;
        if (sent.IsCompletedSuccessfully)
        {
            return true;
        }
        Status = sent.Exception?.GetBaseException().Message ?? "Cancelled.";
        return false;
    }
}

/// <summary>The mail account's servers and names. The password goes to the password manager, never into the settings.</summary>
public sealed class MailAccountModel : ObservableModel
{
    private readonly MailAccountStore _accounts;
    private readonly IPasswordManager _passwords;
    private readonly MailAccount _account;
    private string _name, _popHost, _popPort, _smtpHost, _smtpPort, _user, _from, _ldapHost, _ldapPort, _baseDn, _bindDn;
    private bool _popTls, _smtpTls, _ldapTls;
    private string _status = "Enter saves. Leave the password empty to keep it.";

    public MailAccountModel(MailAccountStore accounts, IPasswordManager passwords, MailAccount? account)
    {
        _accounts = accounts;
        _passwords = passwords;
        _account = account ?? new MailAccount();
        (_name, _popHost, _popPort, _popTls) = (_account.Name, _account.PopHost, $"{_account.PopPort}", _account.PopTls);
        (_smtpHost, _smtpPort, _smtpTls) = (_account.SmtpHost, $"{_account.SmtpPort}", _account.SmtpTls);
        (_user, _from) = (_account.UserName, _account.FromAddress);
        (_ldapHost, _ldapPort, _ldapTls) = (_account.LdapHost, $"{_account.LdapPort}", _account.LdapTls);
        (_baseDn, _bindDn) = (_account.LdapBaseDn, _account.LdapBindDn);
    }

    public string Name { get => _name; set => Set(ref _name, value); }

    public string PopHost { get => _popHost; set => Set(ref _popHost, value); }

    public string PopPort { get => _popPort; set => Set(ref _popPort, value); }

    public bool PopTls { get => _popTls; set => Set(ref _popTls, value); }

    public string SmtpHost { get => _smtpHost; set => Set(ref _smtpHost, value); }

    public string SmtpPort { get => _smtpPort; set => Set(ref _smtpPort, value); }

    public bool SmtpTls { get => _smtpTls; set => Set(ref _smtpTls, value); }

    public string User { get => _user; set => Set(ref _user, value); }

    public string From { get => _from; set => Set(ref _from, value); }

    public string LdapHost { get => _ldapHost; set => Set(ref _ldapHost, value); }

    public string LdapPort { get => _ldapPort; set => Set(ref _ldapPort, value); }

    public bool LdapTls { get => _ldapTls; set => Set(ref _ldapTls, value); }

    public string BaseDn { get => _baseDn; set => Set(ref _baseDn, value); }

    public string BindDn { get => _bindDn; set => Set(ref _bindDn, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool Save(string password)
    {
        if (!int.TryParse(PopPort, out var popPort) || !int.TryParse(SmtpPort, out var smtpPort) || !int.TryParse(LdapPort, out var ldapPort))
        {
            Status = "The ports must be numbers.";
            return false;
        }
        if (PopHost.Trim().Length == 0 && SmtpHost.Trim().Length == 0)
        {
            Status = "Give at least the incoming (POP3) or the outgoing (SMTP) server.";
            return false;
        }
        var account = _account with
        {
            Name = Name.Trim(), PopHost = PopHost.Trim(), PopPort = popPort, PopTls = PopTls,
            SmtpHost = SmtpHost.Trim(), SmtpPort = smtpPort, SmtpTls = SmtpTls, UserName = User.Trim(), FromAddress = From.Trim(),
            LdapHost = LdapHost.Trim(), LdapPort = ldapPort, LdapTls = LdapTls, LdapBaseDn = BaseDn.Trim(), LdapBindDn = BindDn.Trim(),
        };
        if (password.Length > 0)
        {
            _passwords.Save(new PasswordEntry
            {
                Id = account.SecretProfileId,
                Title = $"Mail: {account.Name}",
                Username = account.UserName,
                Category = PasswordCategory.Mail,
                Password = password,
            });
        }
        _accounts.Save(account);
        return true;
    }
}
