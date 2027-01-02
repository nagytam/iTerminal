using iTerminal.Domain.Model.PackageManager;
using iTerminal.Domain.Model.Network;
using iTerminal.Application.Services.RuntimeDependencies;
using iTerminal.Application.Services.PackageManager;
using iTerminal.Application.Services;
using System.Net;
using System.Runtime.CompilerServices;

namespace iTerminal.Test;

/// <summary>
/// Stand-ins for the services that reach outside the machine's own folders: the network scan, the
/// package manager, the stock quotes and the Docker daemon. The sandbox registers them for every
/// test, so no test ever probes the local network, runs WinGet, calls a quote server or lists the
/// machine's containers — and the dialogs built on them
/// can be driven like any other.
/// </summary>
public static class SandboxServices
{
    /// <summary>
    /// Path completion over the sandbox only: a folder under the sandbox root is listed from disk, any other lists as
    /// empty, so typing <c>C:\</c> or <c>/</c> in a path box never reads the machine's own folders.
    /// </summary>
    /// <summary>Reports no language server, so a test that opens a .cs file never starts csharp-ls.</summary>
    public sealed class LanguageServers : iTerminal.Application.DevelopmentStudio.Workloads.Services.Lsp.ILanguageServerLauncher
    {
        public string? Locate() => null;

        public iTerminal.Application.DevelopmentStudio.Workloads.Services.Lsp.ILanguageServerProcess? Launch(string fileName, string workingDirectory) => null;
    }

    /// <summary>Installs nothing and lists nothing: the Development studio's SDK manager never reaches the publishers or the runtimes folder from a test.</summary>
    public sealed class Sdks : iTerminal.Application.Services.Sdk.ISdkManager
    {
        public IReadOnlyList<iTerminal.Domain.Model.Dotnet.DotnetSdk> InstalledDotNetSdks() => [];

        public IReadOnlyList<iTerminal.Application.Services.Sdk.InstalledJdk> InstalledJdks() => [];

        public string? ActiveJavaHome => null;

        public void UseJavaHome(string? home)
        {
        }

        public Task<IReadOnlyList<iTerminal.Application.Services.Sdk.AvailableSdk>> ListAvailableAsync(iTerminal.Application.Services.Sdk.SdkKind kind, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<iTerminal.Application.Services.Sdk.AvailableSdk>>([]);

        public Task<string> InstallAsync(iTerminal.Application.Services.Sdk.AvailableSdk sdk, IProgress<string>? progress, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The end-to-end suite installs no SDK.");

        public void Uninstall(string versionFolder)
        {
        }
    }

    public sealed class DirectoryLister(string root) : IDirectoryLister
    {
        private readonly iTerminal.Application.Services.DirectoryLister _real = new();
        private readonly string _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));

        public IReadOnlyList<DirectoryChild> List(string folder, int max)
        {
            string full;
            try
            {
                full = Path.GetFullPath(folder);
            }
            catch (Exception)
            {
                return [];
            }

            string trimmed = Path.TrimEndingDirectorySeparator(full);
            bool inside = string.Equals(trimmed, _root, StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
            return inside ? _real.List(full, max) : [];
        }
    }

    /// <summary>The host the fake network scan finds.</summary>
    public static readonly IPAddress HostAddress = IPAddress.Parse("192.0.2.17");

    /// <summary>A network with one host offering SSH and an SMB share.</summary>
    public sealed class NetworkDiscovery : INetworkDiscoveryService
    {
        public async IAsyncEnumerable<DiscoveredHost> ScanAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            yield return new DiscoveredHost(HostAddress, SshAvailable: true, SmbAvailable: true, Shares: ["photos"]);
        }

        // No login reaches a real host from the sandbox: nothing is listed under any login.
        public Task<SmbListing?> ListSharesWithLoginAsync(string host, string username, string password, CancellationToken cancellationToken = default) =>
            Task.FromResult<SmbListing?>(null);

        // The sandbox sends no multicast: no Bonjour service is announced to it.
        public Task<IReadOnlyList<iTerminal.Application.Services.Mdns.BonjourService>> BrowseBonjourAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<iTerminal.Application.Services.Mdns.BonjourService>>([]);
    }

    /// <summary>
    /// A mail service with one inbox message and an address book of one person, and nothing reaching a server.
    /// The sandbox has no mail account, so the dialog opens on its setup form; a test that configures one gets
    /// these canned answers rather than a POP3, SMTP or LDAP server.
    /// </summary>
    public sealed class Mail : iTerminal.Application.Services.Mail.IMailService
    {
        private static readonly iTerminal.Domain.Model.Mail.MailListing Welcome =
            new(1, 420, "Ada <ada@example.test>", "Welcome", "Tue, 14 Oct 2026 09:00:00 +0200");

        public Task<IReadOnlyList<iTerminal.Domain.Model.Mail.MailListing>> ListAsync(iTerminal.Domain.Model.Mail.MailAccount account, string password, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<iTerminal.Domain.Model.Mail.MailListing>>([Welcome]);

        public Task<iTerminal.Domain.Model.Mail.MailItem> ReadAsync(iTerminal.Domain.Model.Mail.MailAccount account, string password, int number, CancellationToken cancellationToken = default) =>
            Task.FromResult(new iTerminal.Domain.Model.Mail.MailItem(number, Welcome.From, "you@example.test", Welcome.Subject, Welcome.Date, "Hello from the sandbox."));

        public Task DeleteAsync(iTerminal.Domain.Model.Mail.MailAccount account, string password, int number, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendAsync(iTerminal.Domain.Model.Mail.MailAccount account, string password, string to, string subject, string body, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<IReadOnlyList<iTerminal.Domain.Model.Mail.DirectoryPerson>> SearchDirectoryAsync(iTerminal.Domain.Model.Mail.MailAccount account, string password, string term, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<iTerminal.Domain.Model.Mail.DirectoryPerson>>([new("Ada Lovelace", "ada@example.test", string.Empty)]);
    }

    /// <summary>
    /// A web fetcher that answers every address from memory, so the Web Browser can be driven without a network:
    /// the page names the address it was asked for.
    /// </summary>
    public sealed class Web : iTerminal.Application.Services.Web.IWebFetcher
    {
        public List<string> Requested { get; } = [];

        public Task<iTerminal.Application.Services.Web.WebFetchResponse> FetchAsync(iTerminal.Application.Services.Web.WebFetchRequest request, CancellationToken cancellationToken = default)
        {
            Requested.Add(request.Url);
            var html = $"<html><head><title>Sandbox page</title></head><body><h1>Sandbox page</h1><p>You asked for {request.Url}</p><a href=\"/next\">next page</a></body></html>";
            return Task.FromResult(new iTerminal.Application.Services.Web.WebFetchResponse(request.Url, 200, "OK", "text/html; charset=utf-8", System.Text.Encoding.UTF8.GetBytes(html)));
        }
    }

    /// <summary>The running process's environment, in memory: a test that edits the session scope never changes the test host's own.</summary>
    public sealed class SessionEnvironment : iTerminal.Application.Services.SystemSettings.ISessionEnvironment
    {
        private readonly SortedDictionary<string, string> _values = new(StringComparer.Ordinal) { ["SANDBOX_SESSION"] = "yes" };

        public IReadOnlyList<iTerminal.Application.Services.SystemSettings.SystemEnvironmentVariable> Read() =>
            [.. _values.Select(p => new iTerminal.Application.Services.SystemSettings.SystemEnvironmentVariable(p.Key, p.Value))];

        public iTerminal.Application.Services.SystemSettings.SystemSettingResult Set(string name, string value)
        {
            _values[name] = value;
            return iTerminal.Application.Services.SystemSettings.SystemSettingResult.Ok($"{name} was set.");
        }

        public iTerminal.Application.Services.SystemSettings.SystemSettingResult Remove(string name)
        {
            _values.Remove(name);
            return iTerminal.Application.Services.SystemSettings.SystemSettingResult.Ok($"{name} was removed.");
        }
    }

    /// <summary>
    /// A machine called SANDBOX in the workgroup TESTGROUP, with two variables in each scope and three
    /// time zones, all in memory — recording nothing but keeping what it was told, so a test can read it back.
    /// </summary>
    public sealed class SystemSettings : iTerminal.Application.Services.SystemSettings.ISystemSettingsService
    {
        private readonly Dictionary<iTerminal.Application.Services.SystemSettings.EnvironmentScope, SortedDictionary<string, string>> _environment = new()
        {
            [iTerminal.Application.Services.SystemSettings.EnvironmentScope.User] = new(StringComparer.Ordinal) { ["EDITOR"] = "vim", ["SANDBOX_USER"] = "yes" },
            [iTerminal.Application.Services.SystemSettings.EnvironmentScope.Machine] = new(StringComparer.Ordinal) { ["SANDBOX_MACHINE"] = "yes", ["TEMP_ROOT"] = "/tmp" },
        };

        private iTerminal.Application.Services.SystemSettings.ComputerIdentity _identity =
            new("SANDBOX", "TESTGROUP", false, "The test machine", true, true);

        public bool IsElevated => true;

        public bool SupportsTimeZone => true;

        public string CurrentTimeZoneId { get; private set; } = "Test/Zone-A";

        public bool SupportsEnvironment(iTerminal.Application.Services.SystemSettings.EnvironmentScope scope) => true;

        public Task<iTerminal.Application.Services.SystemSettings.ComputerIdentity> GetComputerAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(_identity);

        public Task<iTerminal.Application.Services.SystemSettings.SystemSettingResult> SetComputerNameAsync(string name, CancellationToken cancellationToken = default)
        {
            _identity = _identity with { ComputerName = name };
            return Task.FromResult(iTerminal.Application.Services.SystemSettings.SystemSettingResult.Ok("Renamed.", restartRequired: true));
        }

        public Task<iTerminal.Application.Services.SystemSettings.SystemSettingResult> SetMembershipAsync(string workgroup, CancellationToken cancellationToken = default)
        {
            _identity = _identity with { Membership = workgroup };
            return Task.FromResult(iTerminal.Application.Services.SystemSettings.SystemSettingResult.Ok("Workgroup changed.", restartRequired: true));
        }

        public Task<iTerminal.Application.Services.SystemSettings.SystemSettingResult> SetDescriptionAsync(string description, CancellationToken cancellationToken = default)
        {
            _identity = _identity with { Description = description };
            return Task.FromResult(iTerminal.Application.Services.SystemSettings.SystemSettingResult.Ok("Description saved."));
        }

        public Task<IReadOnlyList<iTerminal.Application.Services.SystemSettings.SystemEnvironmentVariable>> GetEnvironmentAsync(
            iTerminal.Application.Services.SystemSettings.EnvironmentScope scope, CancellationToken cancellationToken = default)
        {
            lock (_environment)
            {
                return Task.FromResult<IReadOnlyList<iTerminal.Application.Services.SystemSettings.SystemEnvironmentVariable>>(
                    [.. _environment[scope].Select(pair => new iTerminal.Application.Services.SystemSettings.SystemEnvironmentVariable(pair.Key, pair.Value))]);
            }
        }

        /// <summary>Local accounts owned entirely by the test sandbox; every management action stays in memory.</summary>
        public sealed class UsersAndGroups : iTerminal.Application.Services.UsersAndGroups.IUserGroupService
        {
            private readonly SortedDictionary<string, string> _users = new(StringComparer.OrdinalIgnoreCase)
            {
                ["sandbox-user"] = "Sandbox User",
            };
            private readonly SortedSet<string> _groups = new(StringComparer.OrdinalIgnoreCase) { "sandbox-group" };
            private readonly HashSet<(string User, string Group)> _memberships = [];
            private readonly List<string> _calls = [];

            public IReadOnlyList<string> Calls
            {
                get
                {
                    lock (_users)
                    {
                        return [.. _calls];
                    }
                }
            }

            public bool HasUser(string name)
            {
                lock (_users)
                {
                    return _users.ContainsKey(name);
                }
            }

            public bool HasGroup(string name)
            {
                lock (_users)
                {
                    return _groups.Contains(name);
                }
            }

            public Task<IReadOnlyList<iTerminal.Application.Services.UsersAndGroups.LocalUser>> ListUsersAsync(CancellationToken cancellationToken = default)
            {
                lock (_users)
                {
                    return Task.FromResult<IReadOnlyList<iTerminal.Application.Services.UsersAndGroups.LocalUser>>(
                        [.. _users.Select(pair => new iTerminal.Application.Services.UsersAndGroups.LocalUser(pair.Key, pair.Value))]);
                }
            }

            public Task<IReadOnlyList<iTerminal.Application.Services.UsersAndGroups.LocalGroup>> ListGroupsAsync(CancellationToken cancellationToken = default)
            {
                lock (_users)
                {
                    return Task.FromResult<IReadOnlyList<iTerminal.Application.Services.UsersAndGroups.LocalGroup>>(
                        [.. _groups.Select(name => new iTerminal.Application.Services.UsersAndGroups.LocalGroup(name))]);
                }
            }

            public Task<iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult> CreateUserAsync(string name, string fullName, string password, CancellationToken cancellationToken = default)
            {
                lock (_users)
                {
                    _calls.Add("create-user");
                    if (!_users.TryAdd(name, fullName))
                    {
                        return Task.FromResult(new iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult(false, "That user already exists."));
                    }
                    return Task.FromResult(new iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult(true, $"{name} was created."));
                }
            }

            public Task<iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult> UpdateUserAsync(string name, string fullName, CancellationToken cancellationToken = default)
            {
                lock (_users)
                {
                    _calls.Add("update-user");
                    if (!_users.ContainsKey(name))
                    {
                        return Task.FromResult(new iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult(false, "That user does not exist."));
                    }
                    _users[name] = fullName;
                    return Task.FromResult(new iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult(true, $"{name} was updated."));
                }
            }

            public Task<iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult> DeleteUserAsync(string name, CancellationToken cancellationToken = default)
            {
                lock (_users)
                {
                    _calls.Add("delete-user");
                    _users.Remove(name);
                    _memberships.RemoveWhere(item => item.User.Equals(name, StringComparison.OrdinalIgnoreCase));
                    return Task.FromResult(new iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult(true, $"{name} was deleted."));
                }
            }

            public Task<iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult> SetPasswordAsync(string name, string password, CancellationToken cancellationToken = default)
            {
                lock (_users)
                {
                    _calls.Add("set-password");
                    return Task.FromResult(new iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult(
                        _users.ContainsKey(name), _users.ContainsKey(name) ? $"The password for {name} was changed." : "That user does not exist."));
                }
            }

            public Task<iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult> CreateGroupAsync(string name, CancellationToken cancellationToken = default)
            {
                lock (_users)
                {
                    _calls.Add("create-group");
                    bool added = _groups.Add(name);
                    return Task.FromResult(new iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult(added, added ? $"{name} was created." : "That group already exists."));
                }
            }

            public Task<iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult> DeleteGroupAsync(string name, CancellationToken cancellationToken = default)
            {
                lock (_users)
                {
                    _calls.Add("delete-group");
                    _groups.Remove(name);
                    _memberships.RemoveWhere(item => item.Group.Equals(name, StringComparison.OrdinalIgnoreCase));
                    return Task.FromResult(new iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult(true, $"{name} was deleted."));
                }
            }

            public Task<iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult> RenameGroupAsync(string oldName, string newName, CancellationToken cancellationToken = default)
            {
                lock (_users)
                {
                    _calls.Add("rename-group");
                    if (!_groups.Contains(oldName) || _groups.Contains(newName))
                    {
                        return Task.FromResult(new iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult(false, "The group could not be renamed."));
                    }

                    (string User, string Group)[] members = _memberships
                        .Where(item => item.Group.Equals(oldName, StringComparison.OrdinalIgnoreCase))
                        .ToArray();
                    _memberships.RemoveWhere(item => item.Group.Equals(oldName, StringComparison.OrdinalIgnoreCase));
                    _groups.Remove(oldName);
                    _groups.Add(newName);
                    foreach ((string user, _) in members)
                    {
                        _memberships.Add((user, newName));
                    }

                    return Task.FromResult(new iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult(true, $"{oldName} was renamed to {newName}."));
                }
            }

            public Task<iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult> AddMemberAsync(string userName, string groupName, CancellationToken cancellationToken = default) =>
                ChangeMembership(userName, groupName, add: true);

            public Task<iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult> RemoveMemberAsync(string userName, string groupName, CancellationToken cancellationToken = default) =>
                ChangeMembership(userName, groupName, add: false);

            private Task<iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult> ChangeMembership(string userName, string groupName, bool add)
            {
                lock (_users)
                {
                    _calls.Add(add ? "add-member" : "remove-member");
                    bool valid = _users.ContainsKey(userName) && _groups.Contains(groupName);
                    if (valid)
                    {
                        if (add) _memberships.Add((userName, groupName));
                        else _memberships.Remove((userName, groupName));
                    }
                    return Task.FromResult(new iTerminal.Application.Services.UsersAndGroups.UserGroupActionResult(valid, valid ? "Membership changed." : "The user or group does not exist."));
                }
            }
        }

        public Task<iTerminal.Application.Services.SystemSettings.SystemSettingResult> SetEnvironmentVariableAsync(
            iTerminal.Application.Services.SystemSettings.EnvironmentScope scope, string name, string value, CancellationToken cancellationToken = default)
        {
            lock (_environment)
            {
                _environment[scope][name] = value;
            }

            return Task.FromResult(iTerminal.Application.Services.SystemSettings.SystemSettingResult.Ok(name + " was saved."));
        }

        public Task<iTerminal.Application.Services.SystemSettings.SystemSettingResult> RemoveEnvironmentVariableAsync(
            iTerminal.Application.Services.SystemSettings.EnvironmentScope scope, string name, CancellationToken cancellationToken = default)
        {
            lock (_environment)
            {
                _environment[scope].Remove(name);
            }

            return Task.FromResult(iTerminal.Application.Services.SystemSettings.SystemSettingResult.Ok(name + " was removed."));
        }

        public IReadOnlyList<iTerminal.Application.Services.SystemSettings.TimeZoneChoice> GetTimeZones() =>
            [new("Test/Zone-A", "(UTC+00:00) Zone A"), new("Test/Zone-B", "(UTC+01:00) Zone B"), new("Test/Zone-C", "(UTC+02:00) Zone C")];

        public Task<iTerminal.Application.Services.SystemSettings.SystemSettingResult> SetTimeZoneAsync(string id, CancellationToken cancellationToken = default)
        {
            CurrentTimeZoneId = id;
            return Task.FromResult(iTerminal.Application.Services.SystemSettings.SystemSettingResult.Ok("The time zone is now " + id + "."));
        }
    }

    /// <summary>A malware scanner that is always installed, scans nothing and finds nothing — recording what it was asked to scan.</summary>
    public sealed class MalwareScanner : iTerminal.Application.Services.Defender.IMalwareScanService
    {
        private readonly List<string> _scanned = [];

        public bool IsAvailable => true;

        /// <summary>The paths scanned so far, in order.</summary>
        public IReadOnlyList<string> Scanned
        {
            get
            {
                lock (_scanned)
                {
                    return [.. _scanned];
                }
            }
        }

        public Task<iTerminal.Application.Services.Defender.ScanResult> ScanAsync(string path, CancellationToken cancellationToken = default)
        {
            lock (_scanned)
            {
                _scanned.Add(path);
            }

            return Task.FromResult(new iTerminal.Application.Services.Defender.ScanResult(iTerminal.Application.Services.Defender.ScanOutcome.Clean, "No threats found."));
        }
    }

    /// <summary>Two packages installed, two to be found, and an install that reports and succeeds.</summary>
    public sealed class PackageManager : IPackageManagerService
    {
        private readonly List<PackageInfo> _installed =
        [
            new("Git", "Git.Git", "2.45.0", "2.46.0", "winget"),
            new("Node.js", "OpenJS.NodeJS", "20.11.0", null, "winget"),
        ];

        private readonly PackageInfo[] _available =
        [
            new("Python 3.12", "Python.Python.3.12", "3.12.4", null, "winget"),
            new("Python Launcher", "Python.Launcher", "3.12.4", null, "winget"),
        ];

        public string DisplayName => "FakePM";

        public Task<PackageQueryResult> GetInstalledPackagesAsync(CancellationToken cancellationToken = default)
        {
            lock (_installed)
            {
                return Task.FromResult(PackageQueryResult.Ok([.. _installed]));
            }
        }

        public Task<PackageQueryResult> SearchPackagesAsync(string query, CancellationToken cancellationToken = default) =>
            Task.FromResult(PackageQueryResult.Ok(
                _available.Where(p => p.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList()));

        public Task<int> InstallAsync(string packageId, Action<string> onOutputLine, CancellationToken cancellationToken = default)
        {
            onOutputLine($"Installing {packageId}…");
            onOutputLine("Successfully installed");
            lock (_installed)
            {
                _installed.AddRange(_available.Where(p => p.Id == packageId));
            }
            return Task.FromResult(0);
        }

        public Task<int> UninstallAsync(string packageId, Action<string> onOutputLine, CancellationToken cancellationToken = default)
        {
            onOutputLine($"Removing {packageId}…");
            lock (_installed)
            {
                _installed.RemoveAll(p => p.Id == packageId);
            }
            return Task.FromResult(0);
        }
    }

    /// <summary>
    /// The virsh client, answering from a script: one domain, <c>sandbox-vm</c>, whose state follows the
    /// actions sent to it. Every action is recorded instead of reaching a hypervisor, and virt-viewer is recorded
    /// instead of started, so a test run never changes a guest or opens a window on the machine.
    /// </summary>
    public sealed class VirtCli : iTerminal.Application.Services.Processes.IExternalProcessRunner
    {
        public const string Machine = "sandbox-vm";

        private static readonly Dictionary<string, string> StateAfter = new()
        {
            ["start"] = "running",
            ["reboot"] = "running",
            ["resume"] = "running",
            ["suspend"] = "paused",
            ["shutdown"] = "shut off",
            ["destroy"] = "shut off",
            ["managedsave"] = "shut off",
        };

        private volatile string _state = "running";

        /// <summary>Every action and console launch, in order, as the dialog asked for it.</summary>
        public System.Collections.Concurrent.ConcurrentQueue<string> Actions { get; } = new();

        public Task<iTerminal.Application.Services.Processes.ProcessOutput> RunAsync(string fileName, IReadOnlyList<string> arguments, string? workingDirectory = null, CancellationToken cancellationToken = default)
        {
            var line = string.Join(' ', arguments);
            if (line == "-c qemu:///system list --all")
            {
                return Task.FromResult(new iTerminal.Application.Services.Processes.ProcessOutput(0,
                    " Id   Name        State\n--------------------------\n" +
                    $" {(_state == "shut off" ? "-" : "1")}    {Machine}   {_state}\n",
                    string.Empty));
            }

            if (arguments.Count == 4 && arguments[0] == "-c" && arguments[3] == Machine && StateAfter.TryGetValue(arguments[2], out var next))
            {
                Actions.Enqueue(arguments[2]);
                _state = next;
                return Task.FromResult(new iTerminal.Application.Services.Processes.ProcessOutput(0, string.Empty, string.Empty));
            }

            return Task.FromResult(new iTerminal.Application.Services.Processes.ProcessOutput(1, string.Empty, $"unexpected: virsh {line}"));
        }

        /// <summary>Stands in for launching virt-viewer: records the console and reports that it started.</summary>
        public bool LaunchViewer(string fileName, IReadOnlyList<string> arguments)
        {
            Actions.Enqueue($"console {arguments[^1]}");
            return true;
        }

        public Task<iTerminal.Application.Services.Processes.ProcessOutput> RunToStreamAsync(string fileName, IReadOnlyList<string> arguments, Stream destination, string? workingDirectory = null, Func<Stream, Task>? writeStandardInput = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(new iTerminal.Application.Services.Processes.ProcessOutput(1, string.Empty, "virsh does not stream in the sandbox."));
    }

    /// <summary>
    /// The docker CLI, answering from a script: one running container, <c>web</c>, holding
    /// <c>/etc/motd</c>. The real <see cref="iTerminal.Infrastructure.Services.Docker.DockerDriveService"/> runs on top of it,
    /// so what the panels show is the drive's own parsing of real-shaped output — only the daemon is
    /// missing, which is also what keeps a test run from touching the machine's containers.
    /// </summary>
    public sealed class DockerCli : iTerminal.Application.Services.Processes.IExternalProcessRunner
    {
        public const string Motd = "Welcome to the web container.";
        public const string LastLogLine = "GET /index.html 200";

        private volatile bool _running = true;

        /// <summary>Every start, stop and restart, in order — what the keys actually asked docker for.</summary>
        public System.Collections.Concurrent.ConcurrentQueue<string> Actions { get; } = new();

        public Task<iTerminal.Application.Services.Processes.ProcessOutput> RunAsync(string fileName, IReadOnlyList<string> arguments, string? workingDirectory = null, CancellationToken cancellationToken = default)
        {
            var line = string.Join(' ', arguments);
            if (line is "start web" or "stop web" or "restart web")
            {
                Actions.Enqueue(line);
                _running = !line.StartsWith("stop", StringComparison.Ordinal);
            }

            var stdout = line switch
            {
                _ when line.StartsWith("ps ", StringComparison.Ordinal) => _running
                    ? "web\trunning\tUp 2 hours\tnginx:latest\t2026-10-04 08:00:00 +0200 CEST\n"
                    : "web\texited\tExited (0) 1 second ago\tnginx:latest\t2026-10-04 08:00:00 +0200 CEST\n",
                "start web" or "stop web" or "restart web" => "web\n",
                "logs --tail 200 --timestamps web" =>
                    "2026-10-05T08:00:00.000000000Z nginx started\n" +
                    $"2026-10-05T08:00:01.000000000Z {LastLogLine}\n",
                "exec web ls -lAnL -- /" =>
                    "drwxr-xr-x 2 0 0 4096 Oct  4 08:00 etc\n",
                "exec web ls -lAnL -- /etc" =>
                    $"-rw-r--r-- 1 0 0 {Motd.Length} Oct  4 08:00 motd\n",
                _ => null,
            };
            return Task.FromResult(stdout is null
                ? new iTerminal.Application.Services.Processes.ProcessOutput(1, string.Empty, $"unexpected: docker {line}")
                : new iTerminal.Application.Services.Processes.ProcessOutput(0, stdout, string.Empty));
        }

        public async Task<iTerminal.Application.Services.Processes.ProcessOutput> RunToStreamAsync(string fileName, IReadOnlyList<string> arguments, Stream destination, string? workingDirectory = null, Func<Stream, Task>? writeStandardInput = null, CancellationToken cancellationToken = default)
        {
            var line = string.Join(' ', arguments);
            if (line.StartsWith("exec -w /etc web sh -c ", StringComparison.Ordinal))
            {
                // A shell inside the container that knows one command.
                var output = line.EndsWith("sh -c cat motd", StringComparison.Ordinal) ? Motd + "\n" : string.Empty;
                await destination.WriteAsync(System.Text.Encoding.UTF8.GetBytes(output), cancellationToken);
                return new iTerminal.Application.Services.Processes.ProcessOutput(output.Length > 0 ? 0 : 127, string.Empty, output.Length > 0 ? string.Empty : "sh: not found");
            }

            if (line != "cp web:/etc/motd -")
            {
                return new iTerminal.Application.Services.Processes.ProcessOutput(1, string.Empty, "unexpected");
            }

            using var tar = new MemoryStream();
            using (var writer = new System.Formats.Tar.TarWriter(tar, System.Formats.Tar.TarEntryFormat.Pax, leaveOpen: true))
            {
                writer.WriteEntry(new System.Formats.Tar.PaxTarEntry(System.Formats.Tar.TarEntryType.RegularFile, "motd")
                {
                    DataStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(Motd)),
                });
            }

            await destination.WriteAsync(tar.ToArray(), cancellationToken);
            return new iTerminal.Application.Services.Processes.ProcessOutput(0, string.Empty, string.Empty);
        }
    }

    /// <summary>
    /// Ctrl+O's shell without a shell: it borrows the app's terminal through the real
    /// <see cref="iConsole.Services.ConsoleOwnership"/> — so the renderer and the input loop really
    /// stand still and really take the terminal back — writes a prompt onto the virtual screen as a
    /// shell would, and "exits" when the test says so.
    /// </summary>
    /// <summary>
    /// The command log's shell session. It answers "sandbox: &lt;command&gt;" in the folder it is given, so no test
    /// starts sh or bash. Both kinds are offered, and a switch is remembered.
    /// </summary>
    public sealed class LocalShellSessions : iTerminal.Application.Services.Shell.ILocalShellSessionService
    {
        private iTerminal.Application.Services.Shell.ShellKind _selected = iTerminal.Application.Services.Shell.ShellKind.Sh;

        public IReadOnlyList<iTerminal.Application.Services.Shell.ShellKind> Available() => iTerminal.Application.Services.Shell.ShellKinds.All;

        public bool IsAvailable => true;

        public iTerminal.Application.Services.Shell.ShellKind Selected => _selected;

        public bool IsBusy => false;

        public bool Switch(iTerminal.Application.Services.Shell.ShellKind kind)
        {
            _selected = kind;
            return true;
        }

        public IReadOnlyList<string> AvailableSandboxes() => ["none"];

        public string SelectedSandbox => "none";

        public bool SwitchSandbox(string name) => name == "none";

        public Task<iTerminal.Application.Services.Shell.ShellCommandResult> RunAsync(string folder, string command, CancellationToken cancellationToken = default) =>
            Task.FromResult(new iTerminal.Application.Services.Shell.ShellCommandResult("sandbox: " + command, string.Empty, 0, folder, iTerminal.Application.Services.Shell.ShellRunState.Completed));

        public void Interrupt()
        {
        }

        public void Dispose()
        {
        }
    }

    public sealed class Shell(iConsole.Services.ConsoleOwnership consoleOwnership, iConsole.Drivers.IConsoleDriver consoleDriver)
        : iTerminal.Application.Services.Shell.IInteractiveShellService
    {
        public const string Prompt = "sandbox-shell$ ";

        private TaskCompletionSource _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _running;

        /// <summary>What the last Ctrl+O asked to run.</summary>
        public iTerminal.Application.Services.Shell.ShellLaunch? LastLaunch { get; private set; }

        public bool IsRunning => Volatile.Read(ref _running) != 0;

        /// <summary>Ends the running shell, as typing <c>exit</c> would.</summary>
        public void Exit() => _exit.TrySetResult();

        public async Task<iTerminal.Application.Services.Shell.ShellOutcome> RunAsync(iTerminal.Application.Services.Shell.ShellLaunch launch, CancellationToken cancellationToken = default)
        {
            LastLaunch = launch;
            _exit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Volatile.Write(ref _running, 1);
            try
            {
                return await consoleOwnership.LendAsync(() =>
                {
                    consoleDriver.Write(0, 0, new iConsole.Display.ConxelString(Prompt + launch.Location, iConsole.Display.Color.White, iConsole.Display.Color.Black));
                    _exit.Task.Wait(TimeSpan.FromSeconds(30));
                    return new iTerminal.Application.Services.Shell.ShellOutcome(0, null);
                }, cancellationToken);
            }
            finally
            {
                Volatile.Write(ref _running, 0);
            }
        }
    }

    /// <summary>
    /// A reputation service that never reaches VirusTotal: it records the hashes (and keys) it was asked
    /// about and answers with a canned result, so a test can assert that only a hash was sent, and when.
    /// </summary>
    public sealed class HashReputation : iTerminal.Application.Services.Reputation.IHashReputationService
    {
        private readonly Lock _lock = new();
        private readonly List<string> _hashes = [];

        /// <summary>What every look-up answers with.</summary>
        public iTerminal.Application.Services.Reputation.ReputationResult Answer { get; set; } = new(
            iTerminal.Application.Services.Reputation.ReputationStatus.Found, Malicious: 2, Suspicious: 1, Total: 70,
            FirstSeen: new DateTimeOffset(2020, 1, 2, 12, 0, 0, TimeSpan.Zero), LastSeen: new DateTimeOffset(2026, 3, 4, 12, 0, 0, TimeSpan.Zero));

        /// <summary>The key of the last look-up.</summary>
        public string? LastKey { get; private set; }

        /// <summary>Every hash asked about, in order.</summary>
        public IReadOnlyList<string> Hashes
        {
            get
            {
                lock (_lock)
                {
                    return [.. _hashes];
                }
            }
        }

        public Task<iTerminal.Application.Services.Reputation.ReputationResult> LookUpAsync(string sha256, string apiKey, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                _hashes.Add(sha256);
                LastKey = apiKey;
            }

            return Task.FromResult(Answer with { Link = iTerminal.Application.Services.Reputation.VirusTotalReputationService.GuiLink(sha256) });
        }
    }

    /// <summary>
    /// Starts nothing: records which program was asked to open which file. A test that pressed Enter
    /// on a file would otherwise start a real program on the machine running the suite.
    /// </summary>
    public sealed class Launcher : iTerminal.Application.Services.FileAssociations.IFileLauncher
    {
        private readonly Lock _lock = new();
        private readonly List<(iTerminal.Application.Services.FileAssociations.FileAssociation? Association, string FilePath)> _launches = [];

        /// <summary>What the next launch answers with; null for success.</summary>
        public string? NextFailure { get; set; }

        /// <summary>Every launch so far, in order; a null association is the system default.</summary>
        public IReadOnlyList<(iTerminal.Application.Services.FileAssociations.FileAssociation? Association, string FilePath)> Launches
        {
            get
            {
                lock (_lock)
                {
                    return [.. _launches];
                }
            }
        }

        public Task<iTerminal.Application.Services.FileAssociations.LaunchOutcome> LaunchAsync(
            iTerminal.Application.Services.FileAssociations.FileAssociation association, string filePath, CancellationToken cancellationToken = default) =>
            Record(association, filePath);

        public Task<iTerminal.Application.Services.FileAssociations.LaunchOutcome> OpenWithSystemDefaultAsync(string filePath, CancellationToken cancellationToken = default) =>
            Record(null, filePath);

        public Task<iTerminal.Application.Services.FileAssociations.LaunchOutcome> OpenUrlAsync(string url, CancellationToken cancellationToken = default) =>
            Record(null, url);

        private Task<iTerminal.Application.Services.FileAssociations.LaunchOutcome> Record(iTerminal.Application.Services.FileAssociations.FileAssociation? association, string filePath)
        {
            lock (_lock)
            {
                _launches.Add((association, filePath));
            }

            var failure = NextFailure;
            NextFailure = null;
            return Task.FromResult(failure is null
                ? iTerminal.Application.Services.FileAssociations.LaunchOutcome.Success
                : iTerminal.Application.Services.FileAssociations.LaunchOutcome.Failed(failure));
        }
    }

    /// <summary>A time server that agrees with the clock: the calendar's sync never reaches the network.</summary>
    public sealed class NetworkTime : iTerminal.Application.Services.NetworkTime.INetworkTimeService
    {
        public Task<iTerminal.Application.Services.NetworkTime.NetworkTimeSample> QueryAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new iTerminal.Application.Services.NetworkTime.NetworkTimeSample("sandbox", DateTime.UtcNow, TimeSpan.Zero, TimeSpan.FromMilliseconds(20), 2));
    }

    /// <summary>
    /// The time-stamp authority with no network: no token is ever obtained, so entries are kept without one and the
    /// panel and Verify say so. Token handling itself is covered by the unit tests, which answer from memory.
    /// </summary>
    public sealed class TimestampAuthority : iTerminal.Application.Services.Timestamps.ITimestampAuthority
    {
        public Task<iTerminal.Application.Services.Timestamps.Rfc3161Timestamp?> TimestampAsync(byte[] sha256, CancellationToken cancellationToken = default) =>
            Task.FromResult<iTerminal.Application.Services.Timestamps.Rfc3161Timestamp?>(null);
    }

    /// <summary>
    /// The stock quote source with no network: every symbol trades at 100.00 after closing at 99.00 on the
    /// "Sandbox" exchange, except <see cref="Unknown"/> ones, and a search finds two fixed hits.
    /// </summary>
    public sealed class StockQuotes : Presentation.Widgets.Services.Stocks.IStockQuoteProvider
    {
        public HashSet<string> Unknown { get; } = new(StringComparer.OrdinalIgnoreCase) { "NOPE" };

        public Task<IReadOnlyDictionary<string, Presentation.Widgets.Services.Stocks.StockQuote>> GetQuotesAsync(IReadOnlyList<string> symbols, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<string, Presentation.Widgets.Services.Stocks.StockQuote>>(
                symbols.Where(s => !Unknown.Contains(s)).ToDictionary(
                    s => s,
                    s => new Presentation.Widgets.Services.Stocks.StockQuote(s, s + " Inc.", 100.00m, 99.00m, "USD", "Sandbox", DateTime.Now),
                    StringComparer.OrdinalIgnoreCase));

        public Task<IReadOnlyList<Presentation.Widgets.Services.Stocks.StockSearchHit>> SearchAsync(string query, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Presentation.Widgets.Services.Stocks.StockSearchHit>>(
                [new Presentation.Widgets.Services.Stocks.StockSearchHit("ACME.L", "Acme Holdings plc", "London", "EQUITY"),
                 new Presentation.Widgets.Services.Stocks.StockSearchHit("ACME", "Acme Holdings Inc", "NASDAQ", "EQUITY")]);

        public Task<IReadOnlyList<Presentation.Widgets.Services.Stocks.StockBar>> GetHistoryAsync(string symbol, Presentation.Widgets.Services.Stocks.StockHistoryRange range, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Presentation.Widgets.Services.Stocks.StockBar>>(
                [.. Enumerable.Range(0, 30).Select(day => new Presentation.Widgets.Services.Stocks.StockBar(DateTime.Today.AddDays(day - 29), 90m + day))]);
    }

    /// <summary>
    /// The translation engines with no network and no model: the one provider says it is the translation API,
    /// "translates" by putting the target language in front of the text, and finds every text to be German.
    /// </summary>
    public sealed class Translation : Presentation.Widgets.Services.Translation.ITranslationProvider
    {
        public string Id => "api";

        public string Name => "Translation API";

        public int MaxChunkLength => 4000;

        public string? UnavailableReason => null;

        public Task<Presentation.Widgets.Services.Translation.TranslationResult> TranslateAsync(string text, string? sourceCode, string targetCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(new Presentation.Widgets.Services.Translation.TranslationResult($"[{targetCode}] {text}", "de", Name));

        public Task<Presentation.Widgets.Services.Translation.LanguageDetection?> DetectAsync(string text, CancellationToken cancellationToken = default) =>
            Task.FromResult<Presentation.Widgets.Services.Translation.LanguageDetection?>(new Presentation.Widgets.Services.Translation.LanguageDetection("de", 0.99));
    }

    /// <summary>Exchange rates with no network: one euro is exactly two dollars, so a conversion is easy to read.</summary>
    /// <summary>
    /// YouTube with no yt-dlp and no network: one fixed video for any search, and a stream address that does not resolve, so a
    /// play attempt ends in the viewer's own error rather than in a download.
    /// </summary>
    public sealed class YouTube : Presentation.Widgets.Services.YouTube.IYouTubeService
    {
        public Task<IReadOnlyList<Presentation.Widgets.Services.YouTube.YouTubeVideo>> SearchAsync(string query, int count, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Presentation.Widgets.Services.YouTube.YouTubeVideo>>(
            [
                new("sandbox0001", $"{query} (sandbox)", "Sandbox channel", TimeSpan.FromMinutes(3), 1234, new DateTime(2026, 1, 2)),
            ]);

        public Task<string> ResolvePlaybackUrlAsync(string videoId, CancellationToken cancellationToken = default) =>
            Task.FromResult($"https://sandbox.invalid/{videoId}.mp4");
    }

    /// <summary>Two results for any term and a short article for each: no test reaches Wikipedia.</summary>
    public sealed class Encyclopedia : Presentation.Widgets.Services.Encyclopedia.IEncyclopediaProvider
    {
        public Task<IReadOnlyList<Presentation.Widgets.Services.Encyclopedia.EncyclopediaHit>> SearchAsync(
            Presentation.Widgets.Services.Encyclopedia.EncyclopediaSource source, string query, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Presentation.Widgets.Services.Encyclopedia.EncyclopediaHit>>(
            [
                new($"{query} (sandbox)", $"All about {query}"),
                new($"History of {query}", $"How {query} came about"),
            ]);

        public Task<Presentation.Widgets.Services.Encyclopedia.EncyclopediaArticle> GetArticleAsync(
            Presentation.Widgets.Services.Encyclopedia.EncyclopediaSource source, string title, bool full, CancellationToken cancellationToken = default) =>
            Task.FromResult(new Presentation.Widgets.Services.Encyclopedia.EncyclopediaArticle(
                title,
                full ? $"The whole sandbox article on {title}." : $"The sandbox introduction to {title}.",
                $"https://{source.Address}/wiki/{Uri.EscapeDataString(title.Replace(' ', '_'))}",
                full));
    }

    /// <summary>The network tools with fixed answers: the same lines a run prints, but nothing is pinged, resolved or queried.</summary>
    /// <summary>
    /// The file transfer share, answered without a socket: a start shows one fixed address and its code, and nothing
    /// is served, so no run listens on the LAN.
    /// </summary>
    public sealed class FileShareStub : iTerminal.Application.Services.Sharing.IFileShareService
    {
        public const string Address = "https://192.168.1.20:8080/sandbox/";

        public iTerminal.Application.Services.Sharing.FileShareState State { get; private set; } = iTerminal.Application.Services.Sharing.FileShareState.Stopped;

        public Task<iTerminal.Application.Services.Sharing.FileShareStartResult> StartAsync(IReadOnlyList<string> selectedPaths, CancellationToken cancellationToken = default)
        {
            State = new iTerminal.Application.Services.Sharing.FileShareState(
                iTerminal.Application.Services.Sharing.FileShareStatus.Running,
                Address,
                iConsole.Qr.QrEncoder.Encode(System.Text.Encoding.UTF8.GetBytes(Address)),
                0,
                null);
            return Task.FromResult(new iTerminal.Application.Services.Sharing.FileShareStartResult(true, Address, null));
        }

        public Task StopAsync()
        {
            State = iTerminal.Application.Services.Sharing.FileShareState.Stopped;
            return Task.CompletedTask;
        }

        public void Dispose()
        {
        }
    }

    public sealed class NetworkToolRunner : iTerminal.Application.Services.NetworkTools.INetworkToolService
    {
        public Task RunAsync(iTerminal.Application.Services.NetworkTools.NetworkToolKind kind, string target, Action<string> writeLine, CancellationToken cancellationToken = default)
        {
            foreach (string line in Lines(kind, target))
            {
                writeLine(line);
            }

            return Task.CompletedTask;
        }

        private static IEnumerable<string> Lines(iTerminal.Application.Services.NetworkTools.NetworkToolKind kind, string target) => kind switch
        {
            iTerminal.Application.Services.NetworkTools.NetworkToolKind.Ping =>
            [
                $"Pinging {target} with 4 echo requests:",
                "Reply from 192.0.2.10: time=12 ms TTL=64",
                "Sent 4, received 4, lost 0 (0%).",
            ],
            iTerminal.Application.Services.NetworkTools.NetworkToolKind.Scan =>
            [
                "192.0.2.10     time=12 ms",
                "Scanned 254 addresses, 1 hosts answered. Hosts that block ping do not appear.",
            ],
            iTerminal.Application.Services.NetworkTools.NetworkToolKind.Whois => [$"Sandbox whois answer for {target}."],
            _ => [$"Sandbox answer for {target}."],
        };
    }

    /// <summary>The benchmark's probes with fixed figures: the same ids, names and categories, but nothing is measured.</summary>
    public static class BenchmarkProbes
    {
        public static IEnumerable<iTerminal.Application.Services.Benchmark.IBenchmarkProbe> All =>
        [
            new BenchmarkProbe("cpu.single", "Single thread", iTerminal.Application.Services.Benchmark.BenchmarkCategory.Cpu, 1000, "Mops/s", 500),
            new BenchmarkProbe("cpu.multi", "All threads", iTerminal.Application.Services.Benchmark.BenchmarkCategory.Cpu, 2000, "Mops/s", 2000),
            new BenchmarkProbe("memory.copy", "Copy bandwidth", iTerminal.Application.Services.Benchmark.BenchmarkCategory.Memory, 10, "GB/s", 10),
            new BenchmarkProbe("memory.alloc", "Allocation rate", iTerminal.Application.Services.Benchmark.BenchmarkCategory.Memory, 50, "M allocs/s", 50),
            new BenchmarkProbe("disk.sequential", "Sequential read", iTerminal.Application.Services.Benchmark.BenchmarkCategory.Disk, 500, "MB/s", 500),
            new BenchmarkProbe("disk.random", "Random read, 4 KiB", iTerminal.Application.Services.Benchmark.BenchmarkCategory.Disk, 20000, "IOPS", 20000),
            new BenchmarkProbe("disk.listing", "Directory listing", iTerminal.Application.Services.Benchmark.BenchmarkCategory.Disk, 200, "k entries/s", 200),
            new BenchmarkProbe("network.loopback", "Loopback throughput", iTerminal.Application.Services.Benchmark.BenchmarkCategory.Network, 1000, "MB/s", 1000),
            new BenchmarkProbe("network.latency", "Internet latency", iTerminal.Application.Services.Benchmark.BenchmarkCategory.Network, 30, "ms", 30, higherIsBetter: false),
            new BenchmarkProbe("network.download", "Internet download", iTerminal.Application.Services.Benchmark.BenchmarkCategory.Network, 12.5, "MB/s", 12.5),
            new BenchmarkProbe("latency.timer", "Timer wake-up", iTerminal.Application.Services.Benchmark.BenchmarkCategory.Latency, 1.1, "ms", 1.1, higherIsBetter: false),
        ];

        private sealed class BenchmarkProbe(string id, string name, iTerminal.Application.Services.Benchmark.BenchmarkCategory category, double value, string unit, double reference, bool higherIsBetter = true)
            : iTerminal.Application.Services.Benchmark.IBenchmarkProbe
        {
            public string Id => id;

            public string Name => name;

            public iTerminal.Application.Services.Benchmark.BenchmarkCategory Category => category;

            public Task<iTerminal.Application.Services.Benchmark.BenchmarkMeasurement> MeasureAsync(CancellationToken cancellationToken) =>
                Task.FromResult(new iTerminal.Application.Services.Benchmark.BenchmarkMeasurement(value, unit, reference, higherIsBetter));
        }
    }

    /// <summary>
    /// The terminal's OSC 9;4 progress: nothing is written, so a run never changes the tab or the taskbar of the developer's
    /// own terminal.
    /// </summary>
    public sealed class TerminalProgress : iConsole.Services.ITerminalProgressService
    {
        public void Update(iConsole.Services.TerminalProgressState state, long percentage)
        {
        }
    }

    /// <summary>
    /// The network of the machine a run is on is never reached: every request an HTTP-backed drive makes is
    /// answered with a refusal, so a drive that was reached by mistake fails in its footer and does nothing else.
    /// </summary>
    public sealed class RefusedNetwork : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden)
            {
                ReasonPhrase = "No network in the test sandbox",
                RequestMessage = request,
            });
    }

    /// <summary>
    /// The Bluetooth stack of the machine a run is on is never asked: no test scans, pairs, connects or forgets a
    /// device of the person's own. Two made-up devices are listed, so the dialog has rows to act on.
    /// </summary>

    public sealed class Bluetooth : iTerminal.Application.Services.Bluetooth.IBluetoothService
    {
        public bool IsSupported => true;

        public Task<iTerminal.Application.Services.Bluetooth.BluetoothListing> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new iTerminal.Application.Services.Bluetooth.BluetoothListing(
                [
                    new iTerminal.Application.Services.Bluetooth.BluetoothDevice("00:11:22:33:44:55", "Sandbox Headphones", IsPaired: true, IsConnected: false),
                    new iTerminal.Application.Services.Bluetooth.BluetoothDevice("66:77:88:99:AA:BB", "Sandbox Keyboard", IsPaired: false, IsConnected: false),
                ],
                null));

        public Task<iTerminal.Application.Services.Bluetooth.BluetoothOutcome> ScanAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new iTerminal.Application.Services.Bluetooth.BluetoothOutcome(true, string.Empty));

        public Task<iTerminal.Application.Services.Bluetooth.BluetoothOutcome> ConnectAsync(string address, CancellationToken cancellationToken = default) =>
            Task.FromResult(new iTerminal.Application.Services.Bluetooth.BluetoothOutcome(true, string.Empty));

        public Task<iTerminal.Application.Services.Bluetooth.BluetoothOutcome> DisconnectAsync(string address, CancellationToken cancellationToken = default) =>
            Task.FromResult(new iTerminal.Application.Services.Bluetooth.BluetoothOutcome(true, string.Empty));

        public Task<iTerminal.Application.Services.Bluetooth.BluetoothOutcome> PairAsync(string address, CancellationToken cancellationToken = default) =>
            Task.FromResult(new iTerminal.Application.Services.Bluetooth.BluetoothOutcome(true, string.Empty));

        public Task<iTerminal.Application.Services.Bluetooth.BluetoothOutcome> RemoveAsync(string address, CancellationToken cancellationToken = default) =>
            Task.FromResult(new iTerminal.Application.Services.Bluetooth.BluetoothOutcome(true, string.Empty));
    }

    /// <summary>
    /// The timetable download: refused, so the Travel dialog reports that the timetable could not be imported and no run reaches the network.
    /// </summary>
    public sealed class TravelDownloader : Presentation.Widgets.Services.Travel.IGtfsDownloader
    {
        public Task DownloadAsync(string source, string destination, IProgress<Presentation.Widgets.Services.Travel.GtfsImportProgress>? progress = null, CancellationToken cancellationToken = default) =>
            Task.FromException(new InvalidOperationException("timetable downloads are off in the test sandbox"));
    }

    /// <summary>
    /// The weather forecast and place search: one place, Budapest, with a fixed day, so the dialog's views are the same in every run. The header's 'updated' time is the moment of the fetch, as in the real app, so it differs from run to run.
    /// The forecast starts at 10:00 on 18 November 2026 and rains at 15:00.
    /// </summary>
    public sealed class WeatherForecasts : Presentation.Widgets.Services.Weather.IForecastProvider
    {
        private static readonly Presentation.Widgets.Services.Weather.PlaceHit Budapest = new("Budapest", "Budapest", "Hungary", 47.4979, 19.0402, "Europe/Budapest");

        public Task<Presentation.Widgets.Services.Weather.Forecast> FetchAsync(Presentation.Widgets.Services.Weather.SavedPlace place, CancellationToken cancellationToken = default)
        {
            var start = new DateTime(2026, 11, 18, 10, 0, 0);
            var hours = Enumerable.Range(0, 24).Select(hour => new Presentation.Widgets.Services.Weather.HourlyPoint(
                start.AddHours(hour),
                8 + 4 * Math.Sin(hour / 4.0),
                hour == 15 ? 1.2 : 0,
                hour == 15 ? 70 : 10,
                hour == 15 ? 61 : 3)).ToList();
            var days = Enumerable.Range(0, 7).Select(day => new Presentation.Widgets.Services.Weather.DailyPoint(
                new DateOnly(2026, 11, 18).AddDays(day),
                2 + day,
                10 + day,
                day == 1 ? 4.5 : 0,
                day == 1 ? 80 : 5,
                day == 1 ? 63 : 2)).ToList();
            var current = new Presentation.Widgets.Services.Weather.CurrentConditions(start, 9.5, 2, true);
            return Task.FromResult(new Presentation.Widgets.Services.Weather.Forecast(current, hours, days, DateTimeOffset.UtcNow));
        }

        public Task<IReadOnlyList<Presentation.Widgets.Services.Weather.PlaceHit>> SearchAsync(string query, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Presentation.Widgets.Services.Weather.PlaceHit>>(
                Budapest.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ? [Budapest] : []);
    }

    public sealed class CurrencyRates : Presentation.Widgets.Services.Currency.ICurrencyRateProvider
    {
        public string Name => "Sandbox";

        public Task<Presentation.Widgets.Services.Currency.CurrencyRates> FetchAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new Presentation.Widgets.Services.Currency.CurrencyRates(
                new DateOnly(2026, 10, 16),
                new Dictionary<string, decimal> { ["USD"] = 2m, ["GBP"] = 0.5m, ["JPY"] = 100m }));
    }

    /// <summary>
    /// The llama.cpp server: never started and never reached. No router answers, so the dialog's gates keep a llama.cpp model
    /// from being downloaded, loaded or deleted, and no test starts a process or opens the port.
    /// </summary>
    public sealed class LlamaCppServer : iTerminal.Application.AI.ILlamaCppServer
    {
        public string Address => "http://127.0.0.1:9931";

        public string BaseUrl => "http://127.0.0.1:9931/v1/";

        public bool IsLocal => false;

        public bool StartedByUs => false;

        public bool InUse => false;

        public IDisposable Use() => new NoLease();

        private sealed class NoLease : IDisposable
        {
            public void Dispose()
            {
            }
        }

        public Task<IReadOnlyList<iTerminal.Application.AI.LlamaCppRouterModel>?> GetModelsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<iTerminal.Application.AI.LlamaCppRouterModel>?>(null);

        public Task<bool> EnsureRunningAsync(string binaryPath, string modelsDirectory, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The end-to-end suite does not start llama.cpp.");

        public Task LoadAsync(string model, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The end-to-end suite does not load llama.cpp models.");

        public Task UnloadAsync(string model, CancellationToken cancellationToken) => Task.CompletedTask;

        public void Stop()
        {
        }

        public bool StopIfIdle() => true;

        public Task RestartIfStartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    /// <summary>
    /// The llama.cpp runtime: nothing is installed and nothing is downloaded or offered. Its models folder is one that
    /// does not exist, so the model source lists nothing.
    /// </summary>
    public sealed class LlamaCppRuntime : iTerminal.Application.Services.RuntimeDependencies.ILlamaCppRuntimeDependency
    {
        public string Id => "llamacpp";

        public string Name => "llama.cpp";

        public string Purpose => "Local server for the llama.cpp models";

        public string ExpectedVersion => "0.0.0";

        public string ModelsDirectory { get; } = Path.Combine(Path.GetTempPath(), "iTerminal-sandbox", "llamacpp", "models");

        public bool IsCompatible(Version version) => false;

        public bool OfferAtStartup => false;

        public string? InstalledVersion() => null;

        public string? BinaryPath() => null;

        public Task<IReadOnlyList<string>> ListVersionsAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<string>>([]);

        public Task InstallAsync(string version, IProgress<string> progress, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The end-to-end suite does not install llama.cpp.");

        public void Activate()
        {
        }

        public void Invalidate()
        {
        }
    }

    /// <summary>MCP servers that answer with no tools: no program is started and nothing is sent.</summary>
    public sealed class McpServers : iTerminal.Application.AI.IAiMcpConnector
    {
        public Task<iTerminal.Application.AI.IAiMcpConnection> ConnectAsync(iTerminal.Application.AI.AiMcpServer server, string? token, CancellationToken cancellationToken) =>
            Task.FromResult<iTerminal.Application.AI.IAiMcpConnection>(new Connection());

        private sealed class Connection : iTerminal.Application.AI.IAiMcpConnection
        {
            public IReadOnlyList<Microsoft.Extensions.AI.AITool> Tools => [];

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    /// <summary>
    /// The llama.cpp model source: the same name and provider as the real one, with no model listed, nothing downloaded and
    /// nothing deleted. It is never reachable, so the dialog offers no action on it.
    /// </summary>
    public sealed class LlamaCppModels : iTerminal.Application.AI.IAiModelSource
    {
        public string Name => iTerminal.Application.AI.LlamaCppSource.Name;

        public string Address => "http://127.0.0.1:9931";

        public string BaseUrl => "http://127.0.0.1:9931/v1/";

        public string ApiKeyEnvVar => string.Empty;

        public iTerminal.Application.AI.AiProvider Provider => iTerminal.Application.AI.AiProvider.OpenAI;

        public bool CanManageModels => true;

        public IReadOnlyList<string> SuggestedModels { get; } = [];

        public Task<iTerminal.Application.AI.AiModelSourceStatus> GetStatusAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new iTerminal.Application.AI.AiModelSourceStatus(false, null));

        public Task<IReadOnlyList<iTerminal.Application.AI.AiLocalModel>> ListModelsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<iTerminal.Application.AI.AiLocalModel>>([]);

        public Task PullModelAsync(string model, IProgress<string>? progress, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The end-to-end suite does not download llama.cpp models.");

        public Task DeleteModelAsync(string model, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The end-to-end suite does not delete llama.cpp models.");

        public Task LoadModelAsync(string model, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The end-to-end suite does not load llama.cpp models.");

        public Task UnloadModelAsync(string model, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    /// <summary>
    /// A local platform's model source with the same name and provider as the real one, with no model listed, nothing downloaded
    /// and nothing deleted. It is never reachable, so the dialog offers no action on it and no server is started.
    /// </summary>
    public sealed class UnreachableLocalModels(string name, iTerminal.Application.AI.AiProvider provider, string address, string baseUrl) : iTerminal.Application.AI.IAiModelSource
    {
        public string Name => name;

        public string Address => address;

        public string BaseUrl => baseUrl;

        public string ApiKeyEnvVar => string.Empty;

        public iTerminal.Application.AI.AiProvider Provider => provider;

        public bool CanManageModels => true;

        public IReadOnlyList<string> SuggestedModels { get; } = [];

        public Task<iTerminal.Application.AI.AiModelSourceStatus> GetStatusAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new iTerminal.Application.AI.AiModelSourceStatus(false, null));

        public Task<IReadOnlyList<iTerminal.Application.AI.AiLocalModel>> ListModelsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<iTerminal.Application.AI.AiLocalModel>>([]);

        public Task PullModelAsync(string model, IProgress<string>? progress, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The end-to-end suite does not download models.");

        public Task DeleteModelAsync(string model, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The end-to-end suite does not delete models.");

        public Task LoadModelAsync(string model, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The end-to-end suite does not load models.");

        public Task UnloadModelAsync(string model, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    /// <summary>
    /// No provider is installed or started: the AI model dialog's I key is refused for every source, so no run downloads
    /// Ollama or llama.cpp or starts a server on the machine.
    /// </summary>
    public sealed class AiProviderInstaller : iTerminal.Application.AI.IAiProviderInstaller
    {
        public bool CanInstall(string sourceName) => false;

        public Task<bool> IsInstalledAsync(string sourceName, CancellationToken cancellationToken) => Task.FromResult(false);

        public Task InstallAsync(string sourceName, IProgress<string> progress, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The end-to-end suite does not install AI providers.");
    }

    /// <summary>
    /// Nothing to install and nothing to check: no test downloads Chrome, and the start-up offer never
    /// opens over the panels. The dialog itself is still reachable from the Tools menu, with nothing in it.
    /// </summary>
    public sealed class Dependencies : IRuntimeDependencyService
    {
        public IReadOnlyList<RuntimeDependencyStatus> Statuses { get; } = [];

        public bool IsReady => true;

        public IReadOnlyList<string> Log { get; } = [];

        public bool IsBusy => false;

        public bool ShouldOfferAtStartup => false;

        public void DismissStartupOffer()
        {
        }

        public bool IsInstalled(string id) => false;

        public Task CheckAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public void StartInstall()
        {
        }

        public void StartInstall(IReadOnlyCollection<string>? ids)
        {
        }

        public Task InstallAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task InstallAsync(CancellationToken cancellationToken, IReadOnlyCollection<string>? ids) => Task.CompletedTask;

        public void SkipOffers()
        {
        }

        public void SkipOffers(IReadOnlyCollection<string>? ids)
        {
        }

        public bool IsPermanentlySkipped(string id) => false;

        public void SetPermanentlySkipped(string id, bool skipped)
        {
        }

        public void InvalidateInstalled(string id)
        {
        }
    }
    /// <summary>
    /// An access control list kept in memory: no test changes who may open a file of the machine running the suite.
    /// It starts every entry with the owner and Users, and keeps what the dialog writes for the rest of the run.
    /// </summary>
    public sealed class AccessControl : iTerminal.Application.Services.AccessControl.IAccessControlService
    {
        private static readonly string[] PresetNames = ["Full control", "Modify", "Read & execute", "Read", "Write"];
        private readonly Lock _lock = new();
        private readonly Dictionary<string, List<iTerminal.Application.Services.AccessControl.AclEntry>> _lists = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _owners = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, bool> _inherit = new(StringComparer.OrdinalIgnoreCase);

        public iTerminal.Application.Services.AccessControl.AclInfo Read(string path)
        {
            lock (_lock)
            {
                var full = Path.GetFullPath(path);
                if (!_lists.TryGetValue(full, out var list))
                {
                    list =
                    [
                        new("SANDBOX\\Users", iTerminal.Application.Services.AccessControl.AclKind.Allow, "Read & execute", true, true),
                        new("SANDBOX\\Owner", iTerminal.Application.Services.AccessControl.AclKind.Allow, "Full control", true, false),
                    ];
                    _lists[full] = list;
                }

                return new iTerminal.Application.Services.AccessControl.AclInfo(full, Directory.Exists(full), _owners.GetValueOrDefault(full, "SANDBOX\\Owner"), null,
                    [.. list], _inherit.GetValueOrDefault(full, true), true, true, true, PresetNames);
            }
        }

        public void Set(string path, string principal, iTerminal.Application.Services.AccessControl.AclKind kind, string preset, bool inheritToChildren)
        {
            lock (_lock)
            {
                Read(path);
                var list = _lists[Path.GetFullPath(path)];
                list.RemoveAll(e => !e.Inherited && e.Kind == kind && string.Equals(e.Principal, principal, StringComparison.OrdinalIgnoreCase));
                list.Insert(0, new iTerminal.Application.Services.AccessControl.AclEntry(principal, kind, preset, true, false));
            }
        }

        public void Remove(string path, string principal, iTerminal.Application.Services.AccessControl.AclKind kind)
        {
            lock (_lock)
            {
                Read(path);
                _lists[Path.GetFullPath(path)].RemoveAll(e => !e.Inherited && e.Kind == kind && string.Equals(e.Principal, principal, StringComparison.OrdinalIgnoreCase));
            }
        }

        public void SetInheritance(string path, bool inherit)
        {
            lock (_lock)
            {
                _inherit[Path.GetFullPath(path)] = inherit;
            }
        }

        public void SetOwner(string path, string? owner, string? group)
        {
            lock (_lock)
            {
                if (!string.IsNullOrWhiteSpace(owner))
                {
                    _owners[Path.GetFullPath(path)] = owner;
                }
            }
        }
    }

    /// <summary>
    /// Streams and extended attributes kept in memory, by path: a test seeds them and reads back what is left. The real service
    /// reads and deletes the alternate data streams of actual files, which no test may do to a file it did not create itself.
    /// </summary>
    public sealed class StreamAttributes : iTerminal.Application.Services.Streams.IStreamAttributeService
    {
        private readonly Lock _lock = new();
        private readonly Dictionary<string, List<(string Name, byte[] Data)>> _streams = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _calls = [];

        public string Kind => "Streams";

        /// <summary>Every call so far, in order, as <c>list path</c>, <c>read path name</c>, <c>delete path name</c>.</summary>
        public IReadOnlyList<string> Calls
        {
            get
            {
                lock (_lock)
                {
                    return [.. _calls];
                }
            }
        }

        public void Set(string path, string name, string text)
        {
            lock (_lock)
            {
                if (!_streams.TryGetValue(path, out var list))
                {
                    _streams[path] = list = [];
                }

                list.RemoveAll(s => s.Name == name);
                list.Add((name, System.Text.Encoding.UTF8.GetBytes(text)));
            }
        }

        public IReadOnlyList<string> NamesOf(string path)
        {
            lock (_lock)
            {
                return _streams.TryGetValue(path, out var list) ? [.. list.Select(s => s.Name)] : [];
            }
        }

        public Task<iTerminal.Application.Services.Streams.StreamListing> ListAsync(string path, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                _calls.Add("list " + path);
                return Task.FromResult(new iTerminal.Application.Services.Streams.StreamListing(
                    _streams.TryGetValue(path, out var list) ? [.. list.Select(s => new iTerminal.Application.Services.Streams.StreamItem(s.Name, s.Data.Length))] : []));
            }
        }

        public Task<iTerminal.Application.Services.Streams.StreamData> ReadAsync(string path, string name, int maxBytes, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                _calls.Add($"read {path} {name}");
                var data = _streams.TryGetValue(path, out var list) ? list.FirstOrDefault(s => s.Name == name).Data : null;
                return Task.FromResult(data is null
                    ? new iTerminal.Application.Services.Streams.StreamData([], 0, name + " no longer exists.")
                    : new iTerminal.Application.Services.Streams.StreamData(data.Take(maxBytes).ToArray(), data.Length));
            }
        }

        public Task<iTerminal.Application.Services.Streams.StreamResult> DeleteAsync(string path, string name, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                _calls.Add($"delete {path} {name}");
                bool removed = _streams.TryGetValue(path, out var list) && list.RemoveAll(s => s.Name == name) > 0;
                return Task.FromResult(new iTerminal.Application.Services.Streams.StreamResult(removed, removed ? $"Deleted {name}." : $"{name} no longer exists."));
            }
        }
    }

    /// <summary>
    /// One scanner, in memory. A scan returns generated sheets (a white page with a black bar): one for the flatbed, two
    /// for the feeder. A test that pressed Scan in the scan dialog would otherwise drive a real scanner. Saving writes the
    /// encoded page to the path it is given, which is always inside the test's own data folder.
    /// </summary>
    public sealed class Scanning : iTerminal.Application.Services.Scanning.IScanService
    {
        public static readonly iTerminal.Application.Services.Scanning.ScannerDevice Device = new("sandbox-scanner", "Sandbox Scanner");

        private readonly List<string> _calls = [];

        /// <summary>Every call so far, in order, as <c>list</c>, <c>scan Source Dpi</c>, <c>save file</c>.</summary>
        public IReadOnlyList<string> Calls
        {
            get { lock (_calls) return [.. _calls]; }
        }

        public Task<iTerminal.Application.Services.Scanning.ScannerListing> ListScannersAsync(CancellationToken cancellationToken = default)
        {
            Record("list");
            return Task.FromResult(new iTerminal.Application.Services.Scanning.ScannerListing(true, [Device], null));
        }

        public Task<iTerminal.Application.Services.Scanning.ScanResult> ScanAsync(iTerminal.Application.Services.Scanning.ScannerDevice scanner, iTerminal.Application.Services.Scanning.ScanOptions options, CancellationToken cancellationToken = default)
        {
            Record($"scan {options.Source} {options.Dpi}");
            int count = options.Source == iTerminal.Application.Services.Scanning.ScanSource.Feeder ? 2 : 1;
            var pages = Enumerable.Range(0, count).Select(_ => new iTerminal.Application.Services.Scanning.ScanPage(Sheet())).ToList();
            return Task.FromResult(new iTerminal.Application.Services.Scanning.ScanResult(pages, $"Scanned {count} page(s) from {scanner.Name}."));
        }

        public Task<iTerminal.Application.Services.Scanning.SaveResult> SaveAsync(iTerminal.Application.Services.Scanning.ScanPage page, string filePath, iTerminal.Application.Services.Scanning.ScanFileFormat format, CancellationToken cancellationToken = default)
        {
            Record($"save {Path.GetFileName(filePath)}");
            File.WriteAllBytes(filePath, iTerminal.Infrastructure.Services.Scanning.ScanImageCodec.Encode(page, format));
            return Task.FromResult(new iTerminal.Application.Services.Scanning.SaveResult(true, $"Saved {Path.GetFileName(filePath)}."));
        }

        private void Record(string call)
        {
            lock (_calls) _calls.Add(call);
        }

        private static byte[] Sheet()
        {
            using var bitmap = new SkiaSharp.SKBitmap(200, 300);
            using (var canvas = new SkiaSharp.SKCanvas(bitmap))
            {
                canvas.Clear(SkiaSharp.SKColors.White);
                using var ink = new SkiaSharp.SKPaint { Color = SkiaSharp.SKColors.Black };
                canvas.DrawRect(40, 60, 120, 20, ink);
            }

            using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }
    }

    /// <summary>
    /// Two printers and a queue, all in memory: printing adds a job, hold, resume and cancel change it, and every call is
    /// recorded. A test that pressed Enter in the print dialog would otherwise send a page to a real printer.
    /// </summary>
    public sealed class Printing : iTerminal.Application.Services.Printing.IPrintService
    {
        public static readonly string[] PrinterNames = ["Sandbox Office", "Sandbox Lab"];

        private readonly Lock _lock = new();
        private readonly List<string> _calls = [];
        private readonly List<iTerminal.Application.Services.Printing.PrintJob> _jobs = [];
        private int _nextId = 100;

        /// <summary>Every call so far, in order, as <c>print Printer path copies</c>, <c>hold Printer id</c>…</summary>
        public IReadOnlyList<string> Calls
        {
            get
            {
                lock (_lock)
                {
                    return [.. _calls];
                }
            }
        }

        public IReadOnlyList<iTerminal.Application.Services.Printing.PrintJob> Jobs
        {
            get
            {
                lock (_lock)
                {
                    return [.. _jobs];
                }
            }
        }

        public Task<iTerminal.Application.Services.Printing.PrinterListing> ListPrintersAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new iTerminal.Application.Services.Printing.PrinterListing(
                [new(PrinterNames[0], true, "idle"), new(PrinterNames[1], false, "idle")]));

        public Task<iTerminal.Application.Services.Printing.QueueListing> GetQueueAsync(string printer, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                return Task.FromResult(new iTerminal.Application.Services.Printing.QueueListing([.. _jobs.Where(j => j.Printer == printer)]));
            }
        }

        public Task<iTerminal.Application.Services.Printing.PrintResult> PrintFileAsync(string printer, string filePath, int copies, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                _calls.Add($"print {printer} {filePath} {copies}");
                _jobs.Add(new(printer, _nextId++, Path.GetFileName(filePath), "sandbox", new FileInfo(filePath).Length, iTerminal.Application.Services.Printing.PrintJobState.Queued));
            }

            return Task.FromResult(new iTerminal.Application.Services.Printing.PrintResult(true, $"{Path.GetFileName(filePath)} was sent to {printer}."));
        }

        public Task<iTerminal.Application.Services.Printing.PrintResult> HoldJobAsync(string printer, int jobId, CancellationToken cancellationToken = default) =>
            Change("hold", printer, jobId, job => job with { State = iTerminal.Application.Services.Printing.PrintJobState.Held }, "is held");

        public Task<iTerminal.Application.Services.Printing.PrintResult> ResumeJobAsync(string printer, int jobId, CancellationToken cancellationToken = default) =>
            Change("resume", printer, jobId, job => job with { State = iTerminal.Application.Services.Printing.PrintJobState.Queued }, "goes on");

        public Task<iTerminal.Application.Services.Printing.PrintResult> CancelJobAsync(string printer, int jobId, CancellationToken cancellationToken = default) =>
            Change("cancel", printer, jobId, null, "was cancelled");

        private Task<iTerminal.Application.Services.Printing.PrintResult> Change(
            string call, string printer, int jobId, Func<iTerminal.Application.Services.Printing.PrintJob, iTerminal.Application.Services.Printing.PrintJob>? change, string outcome)
        {
            lock (_lock)
            {
                _calls.Add($"{call} {printer} {jobId}");
                var index = _jobs.FindIndex(j => j.Printer == printer && j.Id == jobId);
                if (index < 0)
                {
                    return Task.FromResult(new iTerminal.Application.Services.Printing.PrintResult(false, $"There is no job {jobId}."));
                }

                if (change is null)
                {
                    _jobs.RemoveAt(index);
                }
                else
                {
                    _jobs[index] = change(_jobs[index]);
                }
            }

            return Task.FromResult(new iTerminal.Application.Services.Printing.PrintResult(true, $"Job {jobId} {outcome}."));
        }
    }

    /// <summary>
    /// Does nothing to a drive: records what was asked. A test that pressed E in the disk manager
    /// would otherwise eject a real drive of the machine running the suite.
    /// </summary>
    public sealed class DriveActions : iTerminal.Application.Services.Drives.IDriveActionsService
    {
        private readonly Lock _lock = new();
        private readonly List<string> _calls = [];

        public bool IsSupported => true;

        public bool CanFormat => true;

        /// <summary>When set, <see cref="WhyCannotFormat"/> answers with it.</summary>
        public string? FormatRefusal { get; set; }

        public IReadOnlyList<string> Calls
        {
            get
            {
                lock (_lock)
                {
                    return [.. _calls];
                }
            }
        }

        private Task<iTerminal.Application.Services.Drives.DriveActionResult> Record(string call, string message)
        {
            lock (_lock)
            {
                _calls.Add(call);
            }

            return Task.FromResult(new iTerminal.Application.Services.Drives.DriveActionResult(true, message));
        }

        public Task<iTerminal.Application.Services.Drives.DriveActionResult> EjectAsync(string root, CancellationToken cancellationToken = default) =>
            Record($"eject {root}", $"{root} can be removed safely.");

        public Task<iTerminal.Application.Services.Drives.DriveActionResult> FormatAsync(string root, iTerminal.Application.Services.Drives.DriveFormatOptions options, CancellationToken cancellationToken = default) =>
            Record($"format {root} {options.FileSystem} '{options.Label}' quick={options.Quick}", $"{root} was formatted as {options.FileSystem}.");

        public Task<iTerminal.Application.Services.Drives.DriveActionResult> MountImageAsync(string imagePath, CancellationToken cancellationToken = default) =>
            Record($"mount {imagePath}", $"{Path.GetFileName(imagePath)} is mounted as Z:");

        public Task<iTerminal.Application.Services.Drives.DriveActionResult> UnmountImageAsync(string imagePath, CancellationToken cancellationToken = default) =>
            Record($"unmount {imagePath}", $"{Path.GetFileName(imagePath)} is unmounted.");

        public Task<iTerminal.Application.Services.Drives.BitLockerStatus> GetBitLockerStatusAsync(string root, CancellationToken cancellationToken = default) =>
            Task.FromResult(new iTerminal.Application.Services.Drives.BitLockerStatus(iTerminal.Application.Services.Drives.BitLockerState.Off, "Off (sandbox)"));

        public string? WhyCannotFormat(string root, IEnumerable<string> foldersInUse) => FormatRefusal;
    }

    /// <summary>
    /// Download marks kept in memory: no test reads or removes the Zone.Identifier stream or extended attributes of a file of the
    /// machine running the suite. <see cref="Mark"/> gives a path a mark; <see cref="RemoveAsync"/> forgets it.
    /// </summary>
    /// <summary>Reports no YubiKey and no ykman: the end-to-end suite never runs the real command against a key plugged into the machine.</summary>
    public sealed class YubiKeys : iTerminal.Application.Services.YubiKey.IYubiKeyService
    {
        private const string NoTool = "YubiKey Manager is not used in the sandbox.";

        public string? SelectedSerial { get; set; }

        public Task<bool> IsToolInstalledAsync(CancellationToken cancellationToken = default) => Task.FromResult(false);

        public Task<IReadOnlyList<string>> ListSerialsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<string>>([]);

        public Task<string> DescribeSlotsAsync(CancellationToken cancellationToken = default) => Task.FromResult(string.Empty);

        public Task<byte[]> ChallengeResponseAsync(byte[] challenge, CancellationToken cancellationToken = default) =>
            Task.FromException<byte[]>(new iTerminal.Application.Services.YubiKey.YubiKeyException(iTerminal.Application.Services.YubiKey.YubiKeyFailure.ToolMissing, NoTool));

        public Task<IReadOnlyList<string>> ListOathAccountsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<string>>([]);

        public Task<string> OathCodeAsync(string account, CancellationToken cancellationToken = default) =>
            Task.FromException<string>(new iTerminal.Application.Services.YubiKey.YubiKeyException(iTerminal.Application.Services.YubiKey.YubiKeyFailure.ToolMissing, NoTool));
    }

    public sealed class FileOrigins : iTerminal.Application.Services.Origin.IFileOriginService
    {
        private readonly Lock _lock = new();
        private readonly Dictionary<string, iTerminal.Application.Services.Origin.FileOrigin> _marks = new(StringComparer.OrdinalIgnoreCase);

        public void Mark(string path, iTerminal.Application.Services.Origin.FileOrigin origin)
        {
            lock (_lock)
            {
                _marks[Path.GetFullPath(path)] = origin;
            }
        }

        public Task<iTerminal.Application.Services.Origin.FileOrigin?> ReadAsync(string path, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                return Task.FromResult(_marks.GetValueOrDefault(Path.GetFullPath(path)));
            }
        }

        public Task<bool> RemoveAsync(string path, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                _marks.Remove(Path.GetFullPath(path));
                return Task.FromResult(true);
            }
        }
    }

    /// <summary>The Whisper model as if it were installed, and a recogniser that answers with a fixed sentence at once: no model is read, no engine loaded.</summary>
    /// <summary>The AI query draft in the file viewers: a fixed query that every table can answer, so no run asks the model.</summary>
    public sealed class GridQueryAssistant : iConsole.Tabular.IGridQueryAssistant
    {
        public const string Draft = "SELECT * LIMIT 3";

        public string? UnavailableReason => null;

        public Task<string> DraftAsync(string question, iConsole.Tabular.GridSchema schema, CancellationToken cancellationToken) =>
            Task.FromResult(Draft);
    }

    public sealed class SpeechRecognizer : iTerminal.Application.Media.Speech.ISpeechRecognizer
    {
        public const string Sentence = "what is the weather in Budapest";

        public bool IsModelInstalled => true;

        public Task<string> TranscribeAsync(float[] samples, CancellationToken cancellationToken) => Task.FromResult(Sentence);
    }

    /// <summary>A microphone that records one second of a tone: no device is opened and no recorder program started.</summary>
    public sealed class Microphone : iTerminal.Application.Media.Speech.IMicrophoneCaptureFactory
    {
        public iTerminal.Application.Media.Speech.IMicrophoneCapture Create() => new Tone();

        private sealed class Tone : iTerminal.Application.Media.Speech.IMicrophoneCapture
        {
            public void Start()
            {
            }

            public byte[] Stop()
            {
                byte[] pcm = new byte[iTerminal.Application.Media.Speech.Pcm.BytesPerSecond];
                for (int i = 0; i < pcm.Length; i += 2)
                {
                    pcm[i] = 0x10;
                    pcm[i + 1] = 0x10;
                }

                return pcm;
            }

            public void Dispose()
            {
            }
        }
    }
}
