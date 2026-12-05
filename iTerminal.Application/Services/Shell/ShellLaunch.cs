using System.Diagnostics;

namespace iTerminal.Application.Services.Shell;

/// <summary>
/// An interactive shell to hand the terminal to with Ctrl+O: the program, its arguments, the local
/// folder it starts in, and a few words for where it runs ("web:/etc", "C:\src").
/// </summary>
public sealed record ShellLaunch(string FileName, IReadOnlyList<string> Arguments, string? WorkingDirectory, string Location)
{
    /// <summary>The settings key naming the program Ctrl+O starts on the local disk; empty for the default.</summary>
    public const string ShellSettingKey = "Shell";

    /// <summary>
    /// The line written before the program starts. Null for the shell's own ("shell in … — type exit
    /// to return"); empty for none, which is what a full-screen program such as an editor wants —
    /// it has no <c>exit</c> to type, and paints over the line anyway.
    /// </summary>
    public string? Banner { get; init; }

    public ProcessStartInfo ToStartInfo()
    {
        var startInfo = new ProcessStartInfo(FileName) { UseShellExecute = false };
        foreach (var argument in Arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        if (!string.IsNullOrEmpty(WorkingDirectory) && Directory.Exists(WorkingDirectory))
        {
            startInfo.WorkingDirectory = WorkingDirectory;
        }

        return startInfo;
    }

    /// <summary>
    /// The user's shell in <paramref name="folder"/>: <paramref name="configuredShell"/> when one is
    /// set; otherwise PowerShell 7 when it is on PATH and <c>%ComSpec%</c> (cmd) when not, on
    /// Windows — Windows PowerShell 5 takes seconds to start, and a key that hands over the terminal
    /// should feel instant — and <c>$SHELL</c> elsewhere.
    /// </summary>
    public static ShellLaunch Local(string folder, string? configuredShell = null)
    {
        if (!string.IsNullOrWhiteSpace(configuredShell))
        {
            return new ShellLaunch(configuredShell.Trim(), [], folder, folder);
        }

        if (OperatingSystem.IsWindows())
        {
            if (FindOnPath("pwsh.exe") is { } pwsh) return new ShellLaunch(pwsh, ["-NoLogo"], folder, folder);
            var comSpecShell = Environment.GetEnvironmentVariable("ComSpec") is { Length: > 0 } comSpec ? comSpec : "cmd.exe";
            return new ShellLaunch(comSpecShell, [], folder, folder);
        }

        var shell = Environment.GetEnvironmentVariable("SHELL");
        return new ShellLaunch(string.IsNullOrEmpty(shell) ? "/bin/sh" : shell, [], folder, folder);
    }

    /// <summary>
    /// The same local place run by another program: <paramref name="choice"/>'s, in this launch's folder. Null for a launch that
    /// runs somewhere else (a container, a remote host), because its shell is the one the place has.
    /// </summary>
    public ShellLaunch? WithShell(ShellChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        return WorkingDirectory is null
            ? null
            : this with { FileName = choice.FileName, Arguments = choice.Arguments, Banner = null };
    }

    /// <summary>
    /// The shells installed on this machine that a pane can start, each once and in a fixed order: on Windows PowerShell 7,
    /// Windows PowerShell, cmd and WSL; elsewhere the user's <c>$SHELL</c>, then bash, zsh, fish, sh and PowerShell 7.
    /// </summary>
    public static IReadOnlyList<ShellChoice> InstalledLocalShells()
    {
        var choices = new List<ShellChoice>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Add(string? path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return;
            var full = Path.GetFullPath(path);
            if (!seen.Add(full)) return;
            choices.Add(new ShellChoice(DisplayNameOf(full), full, ArgumentsFor(full)));
        }

        if (OperatingSystem.IsWindows())
        {
            Add(FindOnPath("pwsh.exe"));
            Add(FindOnPath("powershell.exe"));
            Add(Environment.GetEnvironmentVariable("ComSpec") ?? FindOnPath("cmd.exe"));
            Add(FindOnPath("wsl.exe"));
        }
        else
        {
            Add(Environment.GetEnvironmentVariable("SHELL"));
            foreach (var name in new[] { "bash", "zsh", "fish", "sh", "pwsh" })
            {
                Add(FindOnPath(name));
            }
        }

        return choices;
    }

    /// <summary>True for PowerShell 7 (<c>pwsh</c>); Windows PowerShell (<c>powershell</c>) is a different program and is not one.</summary>
    public static bool IsPowerShell(ShellLaunch launch) => ProgramName(launch.FileName) == "pwsh";

    /// <summary>The name a shell is listed under: the program's own, with PowerShell and WSL spelt as people write them.</summary>
    internal static string DisplayNameOf(string path) =>
        ProgramName(path) switch
        {
            "pwsh" => "PowerShell",
            "powershell" => "Windows PowerShell",
            "cmd" => "cmd",
            "wsl" => "WSL",
            var other => other,
        };

    /// <summary>PowerShell starts quietly with <c>-NoLogo</c>; every other shell starts with none.</summary>
    private static IReadOnlyList<string> ArgumentsFor(string path) =>
        ProgramName(path) is "pwsh" or "powershell" ? ["-NoLogo"] : [];

    /// <summary>The program's file name without its folder or extension, in lower case, for a Windows or a Unix path alike.</summary>
    private static string ProgramName(string path)
    {
        var file = path[(path.LastIndexOfAny(['\\', '/']) + 1)..];
        return Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
    }

    /// <summary>
    /// A shell inside a running container, in <paramref name="path"/>: bash when the image has it,
    /// sh when it does not (Alpine and distroless-ish images have only BusyBox). <c>-it</c> is what
    /// gives the shell a terminal and its prompt; the drive's own commands run without it.
    /// </summary>
    public static ShellLaunch Docker(string container, string path) => new(
        "docker",
        ["exec", "-it", "-w", path, container, "sh", "-c", "if command -v bash >/dev/null 2>&1; then exec bash; fi; exec sh"],
        WorkingDirectory: null,
        $"{container}:{path}");

    /// <summary>
    /// A login shell on <paramref name="host"/> in <paramref name="path"/>, through the system's own
    /// <c>ssh</c> with <c>-t</c> for a terminal — so it authenticates the way the user's ssh does
    /// (agent, keys, config, a password asked on the terminal), not with the drive's saved credentials.
    /// </summary>
    public static ShellLaunch Ssh(string? user, string host, string path)
    {
        var destination = string.IsNullOrEmpty(user) ? host : $"{user}@{host}";
        var remote = path.Length > 0 ? $"cd {QuotePosix(path)} && exec \"$SHELL\" -l" : "exec \"$SHELL\" -l";
        return new ShellLaunch("ssh", ["-t", destination, remote], WorkingDirectory: null, $"{destination}:{path}");
    }

    /// <summary>A single-quoted POSIX shell word: everything literal, a quote closed, escaped and reopened.</summary>
    internal static string QuotePosix(string text) => "'" + text.Replace("'", "'\\''") + "'";

    public static string? FindOnPath(string name)
    {
        foreach (var folder in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var candidate = Path.Combine(folder.Trim('"'), name);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
            catch (ArgumentException)
            {
                // A malformed PATH entry.
            }
        }

        return null;
    }
}

/// <summary>A shell a pane can start on this machine: its name in the list, the program and its arguments.</summary>
public sealed record ShellChoice(string Name, string FileName, IReadOnlyList<string> Arguments);

/// <summary>
/// A panel that knows where Ctrl+O's shell belongs when it is the focused one: its folder on the
/// local disk, the container it is inside, the host it is connected to. A panel that is not one
/// gets a local shell in the home folder.
/// </summary>
public interface IShellLaunchSource
{
    /// <param name="configuredShell">The <see cref="ShellLaunch.ShellSettingKey"/> setting, for a panel that starts a local shell.</param>
    ShellLaunch? GetShellLaunch(string? configuredShell);
}
