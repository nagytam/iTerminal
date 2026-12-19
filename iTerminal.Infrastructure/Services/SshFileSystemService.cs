using iConsole.Data;
using iConsole.Helper;
using iConsole.Interfaces;
using iTerminal.Domain.Model.ContentModels;
using Renci.SshNet;
using Renci.SshNet.Common;
using Serilog;
using System.Globalization;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using iTerminal.Application.Services;

namespace iTerminal.Infrastructure.Services;

public sealed partial class SshFileSystemService : ISshFileSystemService, IDisposable
{
    [GeneratedRegex("[\\w-]{10}[ ]*[0-9]*[ ]*[\\w]*[ ]*[\\w]*[ ]*(?<size>[0-9]*)[ ]*(?<date>[\\w]{3}[ ]*[0-9]*)[ ]*(?<time>[0-9]*:[0-9]*)[ ]*(?<name>[\\w-?.]*)")]
    private static partial Regex RegexLs();
    [GeneratedRegex("(.*)  (.*)  (.*)  (?<free>.*)  (.*) \\/")]
    private static partial Regex RegexDf();

    /// <summary>
    /// How often a keep-alive request goes out on an idle session. A dead peer or a dropped network path then
    /// fails the session within about one interval, and the next command reconnects it (see <see cref="EnsureConnected"/>).
    /// </summary>
    public static readonly TimeSpan KeepAliveInterval = TimeSpan.FromSeconds(30);

    private ILogger _logger { get; set; }
    public bool IsReadOnly => false;
    private SshClient? _client { get; set; } = null;
    private Url _url { get; set; } = null!;
    private string _host { get; set; } = string.Empty;
    private string _username { get; set; } = string.Empty;
    private AuthenticationMethod[] _authMethods { get; set; } = [];
    public bool IsConnected => _client?.IsConnected ?? false;

    private readonly ITrustedHostStore _knownHosts;
    private readonly Func<IScpTransfer> _scpFactory;
    private string? _hostKeyProblem;

    public SshFileSystemService(ILogger logger, ITrustedHostStore? knownHosts = null) : this(logger, knownHosts, null)
    {
    }

    /// <summary>The seam for tests: <paramref name="scpFactory"/> replaces the SCP channel that the streaming copies open.</summary>
    internal SshFileSystemService(ILogger logger, ITrustedHostStore? knownHosts, Func<IScpTransfer>? scpFactory)
    {
        _logger = logger;
        _knownHosts = knownHosts ?? new TrustedHostStore();
        _scpFactory = scpFactory ?? CreateScpTransfer;
    }

    public void Connect(string host, string username, string? password, string? privateKeyFilePath)
    {
        _host = host;
        _username = username;
        _authMethods = BuildAuthenticationMethods(username, password, privateKeyFilePath);
        if (_client is null)
        {
            _client = new SshClient(new ConnectionInfo(host, username, _authMethods))
            {
                KeepAliveInterval = KeepAliveInterval,
            };
            _client.HostKeyReceived += OnHostKeyReceived;
        }
        if (!_client.IsConnected)
        {
            ConnectVerified(_client.Connect);
        }
        _url = new Url(Container.SSH + username + "@" + host + ":/");
    }

    /// <summary>Trust on first use: a new host key is remembered, a different one for a known host is refused.</summary>
    private void OnHostKeyReceived(object? sender, HostKeyEventArgs e)
    {
        var connection = sender is BaseClient client ? client.ConnectionInfo : null;
        var hostId = $"ssh:{connection?.Host ?? _host}:{connection?.Port ?? 22}";
        var fingerprint = $"{e.HostKeyName} SHA256:{e.FingerPrintSHA256.TrimEnd('=')}";
        switch (_knownHosts.Check(hostId, fingerprint, out var recorded))
        {
            case HostTrust.Changed:
                _hostKeyProblem = $"The SSH host key of {_host} has changed. Expected {recorded}, the server presented {fingerprint}. "
                    + $"This can mean the server was reinstalled, or that someone is intercepting the connection. Connection refused; forget {hostId} to accept the new key.";
                _logger.Warning("SSH host key mismatch for {Host}: expected {Expected}, got {Actual}", hostId, recorded, fingerprint);
                e.CanTrust = false;
                break;
            case HostTrust.New:
                _logger.Information("SSH host key of {Host} recorded: {Fingerprint}", hostId, fingerprint);
                e.CanTrust = true;
                break;
            default:
                e.CanTrust = true;
                break;
        }
    }

    /// <summary>
    /// Re-opens the session when it was lost (a keep-alive failure or a dropped network path), before a command is sent.
    /// A command already sent is never retried here, so a copy or a delete cannot run twice.
    /// </summary>
    private void EnsureConnected()
    {
        if (_client is not null && !_client.IsConnected)
        {
            _logger.Information("SSH session to {Host} was lost; reconnecting", _host);
            ConnectVerified(_client.Connect);
        }
    }

    /// <summary>
    /// Runs a read-only command. When the session was lost under it (SSH.NET only notices a dead connection when a
    /// command fails), it reconnects and runs the command once more. Read-only only: a copy, move or delete that was
    /// sent before the loss may already have happened, so those reconnect at the next command instead.
    /// </summary>
    private T Read<T>(Func<SshClient, T> command)
    {
        EnsureConnected();
        try
        {
            return command(_client!);
        }
        catch (Exception exception) when (exception is SshConnectionException or SocketException or IOException)
        {
            _logger.Information(exception, "SSH session to {Host} was lost during a read; reconnecting", _host);
            _client!.Disconnect();
            ConnectVerified(_client.Connect);
            return command(_client);
        }
    }

    /// <summary>Runs a connect and, when the host key was the reason it failed, says so instead of SSH.NET's generic message.</summary>
    private void ConnectVerified(Action connect)
    {
        _hostKeyProblem = null;
        try
        {
            connect();
        }
        catch (Exception) when (_hostKeyProblem is not null)
        {
            throw new IOException(_hostKeyProblem);
        }
    }

    private static AuthenticationMethod[] BuildAuthenticationMethods(string username, string? password, string? privateKeyFilePath)
    {
        List<AuthenticationMethod> authMethods = [];
        if (!string.IsNullOrEmpty(privateKeyFilePath) && File.Exists(privateKeyFilePath))
        {
            authMethods.Add(new PrivateKeyAuthenticationMethod(username, new PrivateKeyFile(privateKeyFilePath)));
        }
        if (!string.IsNullOrEmpty(password))
        {
            authMethods.Add(new PasswordAuthenticationMethod(username, password));
        }
        if (authMethods.Count == 0)
        {
            throw new IOException("No SSH credentials supplied: both password and private-key path were empty (or the key file does not exist).");
        }
        return [.. authMethods];
    }

    private IScpTransfer CreateScpTransfer() =>
        new ScpTransfer(new ScpClient(new ConnectionInfo(_host, _username, _authMethods), RemotePathTransformation.ShellQuote)
        {
            KeepAliveInterval = KeepAliveInterval,
        });

    internal IScpTransfer ScpConnect()
    {
        var scpClient = _scpFactory();
        scpClient.HostKeyReceived += OnHostKeyReceived;
        if (!scpClient.IsConnected)
        {
            ConnectVerified(scpClient.Connect);
        }
        return scpClient;
    }

    public Task CopyAsync(Url sourceUrl, Url targetUrl, bool overwrite)
    {
        EnsureConnected();
        if (_client is not null)
        {
            using SshCommand cmd = _client.RunCommand(SshCommands.Copy(sourceUrl.Path, targetUrl.Path, !overwrite));
            if (cmd.ExitStatus != 0)
            {
                throw new IOException($"SSH copy failed: {cmd.Error}");
            }
        }
        return Task.CompletedTask;
    }

    public bool DeleteFile(Url url, bool moveToRecycleBin)
    {
        EnsureConnected();
        if (_client is not null)
        {
            using SshCommand cmd = _client.RunCommand(SshCommands.RemoveFile(url.Path));
            return cmd.ExitStatus == 0;
        }
        return false;
    }

    public bool DeleteFolder(Url url, bool recursive, bool moveToRecycleBin)
    {
        EnsureConnected();
        if (_client is not null)
        {
            using SshCommand cmd = _client.RunCommand(recursive
                ? SshCommands.RemoveTree(url.Path)
                : SshCommands.RemoveEmptyFolder(url.Path));
            return cmd.ExitStatus == 0;
        }
        return false;
    }

    public void Disconnect()
    {
        _client?.Disconnect();
        _client?.Dispose();
        _client = null;
    }

    public void Dispose()
    {
        if (_client is not null)
        {
            Disconnect();
        }
    }

    public string GetAvailableDiskSpace()
    {
        if (_client is not null)
        {
            try
            {
                using SshCommand cmd = Read(c => c.RunCommand("df -h"));
                var diskSpace = cmd.Result.Split("\n").First(l => l.EndsWith('/'));
                var regex = RegexDf();
                var match = regex.Match(diskSpace);
                if (match.Success)
                {
                    var freeDiskSpace = match.Groups["free"].Value;
                    return freeDiskSpace;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "GetAvailableDiskSpace error");
            }
        }
        return string.Empty;
    }

    public IEnumerable<IEntry> List(Url url)
    {
        List<FileSystemEntry> entries = [];
        if (_client is not null)
        {
            try
            {
                using SshCommand cmd = Read(c => c.RunCommand(SshCommands.List(url.Path)));
                var listEntries = cmd.Result.Split("\n");
                var regex = RegexLs();
                foreach (var listEntry in listEntries)
                {
                    var match = regex.Match(listEntry);
                    if (match.Success)
                    {
                        var name = match.Groups[4].Value;
                        if (url.Path == "/" && name == "..")
                        {
                            continue;
                        }
                        if (name != ".")
                        {
                            var folderPostFix = listEntry.StartsWith('d') ? "/" : string.Empty;
                            var size = match.Groups[1].Value.ToFileSize();
                            var date = match.Groups[2].Value.Replace("  ", " ");
                            var time = match.Groups[3].Value;
                            var dateTime = DateTime.ParseExact(
                                date + " " + time,
                                "MMM d HH:mm",
                                CultureInfo.InvariantCulture,
                                DateTimeStyles.None);
                            var displayName = name;

                            Url childUrl;
                            if (displayName == ".." && _url.Path == "/")
                            {
                                childUrl = new Url(url.ParentUrl, displayName);
                            }
                            else
                            {
                                childUrl = new Url(url.FullUrl + name + folderPostFix, displayName);
                            }
                            var entry = new FileSystemEntry(childUrl)
                            {
                                FileSize = (childUrl.PathType == PathType.File) ? size : Url.Folder,
                                Date = dateTime.ToString("yyyy-MM-dd"),
                                Time = dateTime.ToString("HH:mm")
                            };
                            entries.Add(entry);
                        }
                    }
                }

                entries = [.. entries
                        .OrderBy(a => a.Url.PathType)
                        .ThenBy(a => a.Url.DisplayName)
                    ];
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "List error");
            }
        }
        return entries;
    }

    public Task MoveAsync(Url sourceUrl, Url targetUrl, bool overwrite)
    {
        EnsureConnected();
        if (_client is not null)
        {
            using SshCommand cmd = _client.RunCommand(SshCommands.Move(sourceUrl.Path, targetUrl.Path, !overwrite));
            if (cmd.ExitStatus != 0)
            {
                throw new IOException($"SSH move failed: {cmd.Error}");
            }
        }
        return Task.CompletedTask;
    }

    public Task<IMemoryFile?> ReadFileAsync(Url url)
    {
        using var scpClient = ScpConnect();
        using MemoryStream memoryStream = new(); 
        scpClient.Download(url.Path, memoryStream);
        var memoryFile = new MemoryFile(url, memoryStream.ToArray());
        return Task.FromResult<IMemoryFile?>(memoryFile);
    }

    public Task WriteFileAsync(Url url, MemoryStream inputStream)
    {
        using var scpClient = ScpConnect();
        scpClient.Upload(inputStream, url.Path);
        return Task.CompletedTask;
    }

    public bool ExistsFile(Url url)
    {
        if (_client is null)
        {
            return false;
        }
        using SshCommand cmd = Read(c => c.RunCommand(SshCommands.TestFile(url.Path)));
        return cmd.Result.Trim() == "1";
    }

    public bool ExistsFolder(Url url)
    {
        if (_client is null)
        {
            return false;
        }
        using SshCommand cmd = Read(c => c.RunCommand(SshCommands.TestFolder(url.Path)));
        return cmd.Result.Trim() == "1";
    }

    public async Task CreateFolderAsync(Url url)
    {
        EnsureConnected();
        using SshCommand command = _client!.CreateCommand(SshCommands.MakeFolder(url.Path));
        await command.ExecuteAsync(CancellationToken.None);
    }

    public Task StreamToAsync(Url url, Stream destination, IProgress<long>? progress, CancellationToken cancellationToken)
    {
        return Task.Run(() =>
        {
            using var scpClient = ScpConnect();
            void OnDownloading(object? sender, ScpDownloadEventArgs e)
            {
                // The transfer runs inside SSH.NET's blocking call, so a cancel is honoured between its chunks here.
                cancellationToken.ThrowIfCancellationRequested();
                progress?.Report(e.Downloaded);
            }
            scpClient.Downloading += OnDownloading;
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                scpClient.Download(url.Path, destination);
            }
            finally
            {
                scpClient.Downloading -= OnDownloading;
            }
        }, cancellationToken);
    }

    public Task StreamFromAsync(Url url, Stream source, IProgress<long>? progress, CancellationToken cancellationToken)
    {
        return Task.Run(() =>
        {
            using var scpClient = ScpConnect();
            void OnUploading(object? sender, ScpUploadEventArgs e)
            {
                // Mirrors OnDownloading: a cancel stops the upload between its chunks.
                cancellationToken.ThrowIfCancellationRequested();
                progress?.Report(e.Uploaded);
            }
            scpClient.Uploading += OnUploading;
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                scpClient.Upload(source, url.Path);
            }
            finally
            {
                scpClient.Uploading -= OnUploading;
            }
        }, cancellationToken);
    }

    public void Execute(ITerminalCommand command)
    {
        if (_client is not null)
        {
            EnsureConnected();
            using SshCommand cmdEnv = _client.RunCommand($"env");
            command.EnvironmentVariables = cmdEnv.Result.Replace("\n", Environment.NewLine);

            using SshCommand cmd = _client.RunCommand(SshCommands.ChangeDirectory(command.WorkingDirectoryUrl.Path)
                + command.Command);
            command.Output = cmd.Result.Replace("\n", Environment.NewLine);
            command.Error = cmd.Error.Replace("\n", Environment.NewLine);
            command.ExitCode = cmd.ExitStatus ?? int.MinValue;
            command.Host = _host;
            command.Username = _username;
        }
    }
}

/// <summary>
/// The part of an SSH.NET <see cref="ScpClient"/> that the streaming copies use. It exists so a test can stand in for
/// the SCP channel; <see cref="ScpTransfer"/> is the production adapter.
/// </summary>
internal interface IScpTransfer : IDisposable
{
    event EventHandler<HostKeyEventArgs>? HostKeyReceived;
    event EventHandler<ScpDownloadEventArgs>? Downloading;
    event EventHandler<ScpUploadEventArgs>? Uploading;
    bool IsConnected { get; }
    void Connect();
    void Download(string path, Stream destination);
    void Upload(Stream source, string path);
}

internal sealed class ScpTransfer(ScpClient client) : IScpTransfer
{
    public event EventHandler<HostKeyEventArgs>? HostKeyReceived
    {
        add => client.HostKeyReceived += value;
        remove => client.HostKeyReceived -= value;
    }

    public event EventHandler<ScpDownloadEventArgs>? Downloading
    {
        add => client.Downloading += value;
        remove => client.Downloading -= value;
    }

    public event EventHandler<ScpUploadEventArgs>? Uploading
    {
        add => client.Uploading += value;
        remove => client.Uploading -= value;
    }

    public bool IsConnected => client.IsConnected;

    public void Connect() => client.Connect();

    public void Download(string path, Stream destination) => client.Download(path, destination);

    public void Upload(Stream source, string path) => client.Upload(source, path);

    public void Dispose() => client.Dispose();
}
