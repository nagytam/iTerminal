using iConsole.Localization;
using iTerminal.Application.Services.Remote;
using iTerminal.Application.Services.Shell;
using iTerminal.Domain.Model.Network;
using iTerminal.Domain.Model.Remote;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>What the edit form holds, as it opens and as it is saved.</summary>
public sealed record ConnectionValues(string Name, int Type, string Host, string Port, string User, string KeyFile, int Transport, string Notes,
    string Password, string Folder, int Tls = 0, int Data = 0, string Region = "");

/// <summary>
/// Alt+F2: the saved connections and the state of the manager. Enter connects on the lent terminal (an FTP or WebDAV one opens as a drive),
/// B browses it in the active panel, N adds, E edits, D and Del ask and remove.
/// </summary>
public sealed class ConnectionsModel : ObservableModel
{
    /// <summary>The Type choices, in the order the segmented control shows them: WebDAV comes twice, over HTTP and over HTTPS.</summary>
    public static readonly IReadOnlyList<(RemoteProtocol Protocol, bool Secure, string Label)> Types =
    [
        (RemoteProtocol.Ssh, false, "SSH"),
        (RemoteProtocol.PowerShell, false, "PowerShell"),
        (RemoteProtocol.Ftp, false, "FTP"),
        (RemoteProtocol.WebDav, false, "WebDAV http"),
        (RemoteProtocol.WebDav, true, "WebDAV https"),
        (RemoteProtocol.Smb, false, "SMB"),
        (RemoteProtocol.S3, false, "S3"),
    ];

    /// <summary>The list rows the manager shows.</summary>
    public const int ListRows = 12;

    private readonly IRemoteConnectionService _connections;
    private readonly IInteractiveShellService _shell;
    private int _cursor;
    private string? _selectedId;
    private Task<ShellOutcome>? _session;
    private RemoteConnection? _connected;

    public ConnectionsModel(IRemoteConnectionService connections, IInteractiveShellService shell)
    {
        _connections = connections;
        _shell = shell;
        Load();
    }

    public IReadOnlyList<RemoteConnection> List { get; private set; } = [];

    public int Cursor => _cursor;

    public RemoteConnection? Selected => List.FirstOrDefault(c => c.Id == _selectedId) ?? (List.Count > 0 ? List[0] : null);

    public string Status { get; private set; } = string.Empty;

    public bool IsError { get; private set; }

    /// <summary>True while "delete?" is on the status line.</summary>
    public bool IsAsking { get; private set; }

    public void SetStatus(string text, bool isError)
    {
        Status = text;
        IsError = isError;
        OnPropertyChanged(nameof(Status));
    }

    public static string Say(string key, string english, params object[] args) => string.Format(UiText.Get(key, english), args);

    public void Load(string? choose = null)
    {
        _selectedId = choose ?? _selectedId;
        List = _connections.GetAll();
        var index = List.ToList().FindIndex(c => c.Id == _selectedId);
        _cursor = index >= 0 ? index : Math.Clamp(_cursor, 0, Math.Max(0, List.Count - 1));
        _selectedId = List.ElementAtOrDefault(_cursor)?.Id;
    }

    public void Move(int delta)
    {
        IsAsking = false;
        if (List.Count > 0)
        {
            _cursor = Math.Clamp(_cursor + delta, 0, List.Count - 1);
            _selectedId = List[_cursor].Id;
        }
    }

    /// <summary>The drive URL of the highlighted connection, or null with the reason on the status line.</summary>
    public string? Browse()
    {
        if (Selected is not { } connection)
        {
            return null;
        }
        string? url = null;
        if (connection.IsFileDrive)
        {
            if (connection.Validate() is { } problem)
            {
                SetStatus(problem, true);
            }
            else
            {
                url = connection.DriveUrl;
            }
        }
        else if (connection.Protocol != RemoteProtocol.Ssh)
        {
            SetStatus(Say("Remote.Status.BrowseProtocols", "A PowerShell connection cannot be browsed as a drive."), true);
        }
        else if (connection.Port is not null and not 22)
        {
            SetStatus(Say("Remote.Status.SshPort22", "The panels' SSH drive connects on port 22 only."), true);
        }
        else
        {
            url = iConsole.Data.Container.SSH + connection.Destination + ":/";
        }
        if (url is not null)
        {
            _connections.MarkConnected(connection.Id);
        }
        return url;
    }

    /// <summary>Starts the session of the highlighted connection; it has the terminal until it ends.</summary>
    public void Connect()
    {
        if (Selected is not { } connection)
        {
            SetStatus(Say("Remote.Status.NoConnection", "Nothing to connect to yet. N adds a connection."), true);
            return;
        }
        if (!RemoteShellLaunch.TryCreate(connection, out var launch, out var error) || launch is null)
        {
            SetStatus(error ?? Say("Remote.Status.CannotStart", "This connection cannot be started."), true);
            return;
        }
        if (_shell.IsRunning || _session is not null)
        {
            SetStatus(Say("Remote.Status.ShellRunning", "A shell is already running."), true);
            return;
        }
        SetStatus(Say("Remote.Status.Connecting", "Connecting to {0}…", connection.Name), false);
        _connected = connection;
        _session = Task.Run(() => _shell.RunAsync(launch));
    }

    public void AskDelete()
    {
        if (Selected is { } connection)
        {
            IsAsking = true;
            SetStatus(Say("Remote.Status.ConfirmDelete", "Delete \"{0}\"? Press y to delete, anything else cancels.", connection.Name), true);
        }
    }

    public void CancelDelete() => IsAsking = false;

    public void Delete()
    {
        var connection = Selected;
        IsAsking = false;
        if (connection is null)
        {
            return;
        }
        _connections.Delete(connection.Id);
        Load();
        SetStatus(Say("Remote.Status.Deleted", "Deleted \"{0}\".", connection.Name), false);
    }

    /// <summary>The idle pass: true when a session ended and the list has changed.</summary>
    public bool Tick()
    {
        if (_session is not { IsCompleted: true } done || _connected is not { } connection)
        {
            return false;
        }
        _session = null;
        if (done.IsFaulted || !done.Result.Started)
        {
            SetStatus(done.IsFaulted ? done.Exception!.GetBaseException().Message
                : done.Result.Failure ?? UiText.Get("Remote.SessionFailed", "The session did not start."), true);
            return true;
        }
        _connections.MarkConnected(connection.Id);
        Load();
        SetStatus(Say("Remote.Status.SessionEnded", "Session with {0} ended (exit code {1}).", connection.Name, done.Result.ExitCode), done.Result.ExitCode != 0);
        return true;
    }

    /// <summary>The values the form opens with for <paramref name="connection"/>, or blank ones for a new one.</summary>
    public static ConnectionValues ValuesOf(RemoteConnection? connection)
    {
        var source = connection ?? new RemoteConnection();
        var type = 0;
        for (var i = 0; i < Types.Count; i++)
        {
            if (Types[i].Protocol == source.Protocol && Types[i].Secure == (source.Protocol == RemoteProtocol.WebDav && source.Secure))
            {
                type = i;
                break;
            }
        }
        return new ConnectionValues(source.Name, type, source.Host, source.Port?.ToString() ?? string.Empty, source.Username,
            source.PrivateKeyPath ?? string.Empty, source.Transport == PowerShellTransport.WinRm ? 0 : 1, source.Notes ?? string.Empty,
            string.Empty, source.RemotePath ?? string.Empty, (int)source.FtpTls, (int)source.FtpData, source.Region ?? string.Empty);
    }

    /// <summary>Saves the form; null when saved, else the field at fault, with the reason on the status line.</summary>
    public string? Save(RemoteConnection? editing, ConnectionValues values)
    {
        var (protocol, secure, _) = Types[Math.Clamp(values.Type, 0, Types.Count - 1)];
        var connection = editing?.Clone() ?? new RemoteConnection();
        connection.Name = values.Name.Trim();
        connection.Protocol = protocol;
        connection.Host = values.Host.Trim();
        connection.Username = values.User.Trim();
        connection.PrivateKeyPath = NullIfEmpty(values.KeyFile);
        connection.Transport = values.Transport == 0 ? PowerShellTransport.WinRm : PowerShellTransport.Ssh;
        connection.Notes = NullIfEmpty(values.Notes);
        connection.Secure = protocol == RemoteProtocol.WebDav && secure;
        connection.RemotePath = NullIfEmpty(values.Folder);
        connection.FtpTls = (FtpTlsMode)values.Tls;
        connection.FtpData = (FtpDataMode)values.Data;
        connection.Region = NullIfEmpty(values.Region);
        // Only a file drive has somewhere to keep a password; the others are asked on the terminal.
        var password = RemoteConnection.IsFileProtocol(protocol) && values.Password.Length > 0 ? values.Password : null;
        var port = protocol is RemoteProtocol.Smb or RemoteProtocol.S3 ? string.Empty : values.Port.Trim();
        if (port.Length == 0)
        {
            connection.Port = null;
        }
        else if (int.TryParse(port, out var number))
        {
            connection.Port = number;
        }
        else
        {
            SetStatus(Say("Remote.Status.PortRange", "The port must be between 1 and 65535."), true);
            return nameof(values.Port);
        }
        try
        {
            _connections.Save(connection, password);
        }
        catch (InvalidOperationException problem)
        {
            SetStatus(problem.Message, true);
            return connection.Name.Length == 0 ? nameof(values.Name)
                : !connection.HasValidHost ? nameof(values.Host)
                : connection.Port is < 1 or > 65535 ? nameof(values.Port)
                : protocol == RemoteProtocol.Smb && string.IsNullOrEmpty(connection.RemotePath?.Trim('/', '\\')) ? nameof(values.Folder)
                : protocol == RemoteProtocol.S3 && connection.Region?.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-') == true ? nameof(values.Region)
                : protocol == RemoteProtocol.S3 && connection.Username.Length > 0 ? nameof(values.Password)
                : nameof(values.User);
        }
        Load(connection.Id);
        SetStatus(Say("Remote.Status.Saved", "Saved \"{0}\".", connection.Name), false);
        return null;
    }

    private static string? NullIfEmpty(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}

/// <summary>A new connection or a saved one being changed. The password is read from its box and kept by the password manager.</summary>
public sealed class ConnectionFormModel(IRemoteConnectionService connections, RemoteConnection? existing) : ObservableModel
{
    /// <summary>The short form's choices. SMB and S3 need fields it does not have; they are added in Remote connections.</summary>
    public static readonly IReadOnlyList<RemoteProtocol> Protocols =
        [RemoteProtocol.Ssh, RemoteProtocol.PowerShell, RemoteProtocol.Ftp, RemoteProtocol.WebDav];

    private RemoteProtocol _protocol = existing?.Protocol ?? RemoteProtocol.Ssh;
    private string _name = existing?.Name ?? string.Empty;
    private string _host = existing?.Host ?? string.Empty;
    private string _port = existing?.Port?.ToString() ?? string.Empty;
    private string _user = existing?.Username ?? string.Empty;
    private string _key = existing?.PrivateKeyPath ?? string.Empty;
    private string _path = existing?.RemotePath ?? string.Empty;
    private string _status = string.Empty;

    public RemoteProtocol Protocol { get => _protocol; set => Set(ref _protocol, value); }

    public string Name { get => _name; set => Set(ref _name, value); }

    public string Host { get => _host; set => Set(ref _host, value); }

    public string Port { get => _port; set => Set(ref _port, value); }

    public string User { get => _user; set => Set(ref _user, value); }

    public string KeyFile { get => _key; set => Set(ref _key, value); }

    public string RemotePath { get => _path; set => Set(ref _path, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    /// <summary>Saves the form and answers the connection's id, or null with the reason in <see cref="Status"/>.</summary>
    public string? Save(string password)
    {
        int? port = null;
        if (_port.Trim().Length > 0)
        {
            if (!int.TryParse(_port.Trim(), out var number) || number is < 1 or > 65535)
            {
                Status = "The port is a number from 1 to 65535, or blank.";
                return null;
            }
            port = number;
        }
        var connection = existing?.Clone() ?? new RemoteConnection();
        connection.Protocol = _protocol;
        connection.Name = _name.Trim();
        connection.Host = _host.Trim();
        connection.Port = port;
        connection.Username = _user.Trim();
        connection.PrivateKeyPath = _key.Trim().Length > 0 ? _key.Trim() : null;
        connection.RemotePath = _path.Trim().Length > 0 ? _path.Trim() : null;
        try
        {
            connections.Save(connection, password.Length > 0 ? password : null);
        }
        catch (InvalidOperationException problem)
        {
            Status = problem.Message;
            return null;
        }
        return connection.Id;
    }
}
