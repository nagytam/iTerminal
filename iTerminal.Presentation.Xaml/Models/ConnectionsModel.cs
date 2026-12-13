using iTerminal.Application.Services.Remote;
using iTerminal.Application.Services.Shell;
using iTerminal.Domain.Model.Remote;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A saved connection.</summary>
public sealed record ConnectionRow(RemoteConnection Connection)
{
    public override string ToString() => $"{Connection.Name,-24} {Connection.Protocol,-10} {Connection.Destination}";
}

/// <summary>
/// Alt+F2: the saved connections. Enter connects on the lent terminal (an FTP or WebDAV one opens as a drive), B browses it in the active
/// panel, N adds, E edits and Del asks and removes.
/// </summary>
public sealed class ConnectionsModel : ObservableModel
{
    public const string Footer = "Enter connect  B browse  N add  E edit  Del remove";

    private readonly IRemoteConnectionService _connections;
    private readonly IInteractiveShellService _shell;
    private IReadOnlyList<ConnectionRow> _rows = [];
    private ConnectionRow? _current;
    private string _status = string.Empty;
    private RemoteConnection? _deleting;
    private Task<ShellOutcome>? _session;
    private RemoteConnection? _connected;

    public ConnectionsModel(IRemoteConnectionService connections, IInteractiveShellService shell)
    {
        _connections = connections;
        _shell = shell;
        Load();
    }

    public IReadOnlyList<ConnectionRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public ConnectionRow? Current { get => _current; set => Set(ref _current, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsAsking => _deleting is not null;

    public void Load(string? choose = null)
    {
        var keep = choose ?? _current?.Connection.Id;
        Rows = [.. _connections.GetAll().Select(connection => new ConnectionRow(connection))];
        _current = Rows.FirstOrDefault(row => row.Connection.Id == keep) ?? Rows.FirstOrDefault();
        OnPropertyChanged(nameof(Current));
    }

    /// <summary>The drive URL of the highlighted connection, or null with the reason in <see cref="Status"/>.</summary>
    public string? Browse()
    {
        if (_current?.Connection is not { } connection)
        {
            return null;
        }
        string? url = null;
        if (connection.IsFileDrive)
        {
            if (connection.Validate() is { } problem)
            {
                Status = problem;
            }
            else
            {
                url = connection.DriveUrl;
            }
        }
        else if (connection.Protocol != RemoteProtocol.Ssh)
        {
            Status = "Only SSH, FTP and WebDAV connections can be browsed as a drive.";
        }
        else if (connection.Port is not null and not 22)
        {
            Status = "The panels' SSH drive connects on port 22 only.";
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
        if (_current?.Connection is not { } connection || _session is not null)
        {
            return;
        }
        if (!RemoteShellLaunch.TryCreate(connection, out var launch, out var error) || launch is null)
        {
            Status = error ?? "This connection cannot be started.";
            return;
        }
        if (_shell.IsRunning)
        {
            Status = "A shell is already running.";
            return;
        }
        Status = $"Connecting to {connection.Name}…";
        _connected = connection;
        _session = Task.Run(() => _shell.RunAsync(launch));
    }

    public void AskDelete()
    {
        if (_current?.Connection is { } connection)
        {
            _deleting = connection;
            Status = $"Remove {connection.Name}? (y/n)";
        }
    }

    public void Answer(bool yes)
    {
        if (_deleting is not { } connection)
        {
            return;
        }
        _deleting = null;
        Status = string.Empty;
        if (yes)
        {
            _connections.Delete(connection.Id);
            Load();
        }
    }

    public void Tick()
    {
        if (_session is not { IsCompleted: true } done || _connected is not { } connection)
        {
            return;
        }
        _session = null;
        if (done.IsFaulted || !done.Result.Started)
        {
            Status = done.IsFaulted ? done.Exception!.GetBaseException().Message : done.Result.Failure ?? "The session did not start.";
            return;
        }
        _connections.MarkConnected(connection.Id);
        Load();
        Status = $"Session with {connection.Name} ended (exit code {done.Result.ExitCode}).";
    }
}

/// <summary>A new connection or a saved one being changed. The password is read from its box and kept by the password manager.</summary>
public sealed class ConnectionFormModel(IRemoteConnectionService connections, RemoteConnection? existing) : ObservableModel
{
    public static readonly IReadOnlyList<RemoteProtocol> Protocols = Enum.GetValues<RemoteProtocol>();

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
