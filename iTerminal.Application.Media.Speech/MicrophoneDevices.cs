using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text.RegularExpressions;

namespace iTerminal.Application.Media.Speech;

/// <summary>One recording device. <see cref="Id"/> is empty for the system default input, otherwise backend-specific:
/// a waveIn device index on Windows, a PulseAudio source name on Linux.</summary>
public sealed record MicrophoneDevice(string Id, string Name, string Backend)
{
    public bool IsDefault { get; init; }
}

/// <summary>
/// The microphones of this system, for the input selector. The first entry is always the system default (empty id), so a
/// selector has something to show even where nothing can be enumerated. On macOS the inputs come from ffmpeg's AVFoundation
/// device list, and the id is the device's index there.
///
/// <para>Enumeration runs a child program on Linux, so call it from a background task, not a key or render path. It never throws.</para>
/// </summary>
public static partial class MicrophoneDevices
{
    /// <summary>The id of the system default input, as stored in the settings.</summary>
    public const string DefaultId = "";

    private static readonly TimeSpan ListTimeout = TimeSpan.FromSeconds(3);

    public static IReadOnlyList<MicrophoneDevice> GetDevices()
    {
        List<MicrophoneDevice> devices =
        [
            new MicrophoneDevice(DefaultId, "Default input", OperatingSystem.IsWindows() ? "WinMM" : "System") { IsDefault = true },
        ];

        try
        {
            if (OperatingSystem.IsWindows())
            {
                devices.AddRange(WindowsInputs());
            }
            else if (OperatingSystem.IsLinux())
            {
                devices.AddRange(ParsePactlSources(RunLines("pactl", "list short sources")));
            }
            else if (OperatingSystem.IsMacOS() && FindFfmpeg() is { } ffmpeg)
            {
                devices.AddRange(ParseAvFoundationAudioDevices(RunLines(ffmpeg, "-hide_banner -nostdin -f avfoundation -list_devices true -i \"\"", includeStandardError: true)));
            }
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Best-effort: the default entry alone still lets voice input work.
        }

        return devices;
    }

    /// <summary>
    /// Parses the audio part of <c>ffmpeg -f avfoundation -list_devices true -i ""</c>, which ffmpeg prints on its error stream:
    /// a header line, then one <c>[index] name</c> per device. The video devices are listed first and skipped.
    /// </summary>
    internal static IReadOnlyList<MicrophoneDevice> ParseAvFoundationAudioDevices(IEnumerable<string> lines)
    {
        List<MicrophoneDevice> devices = [];
        bool inAudio = false;
        foreach (string line in lines)
        {
            if (line.Contains("AVFoundation audio devices", StringComparison.Ordinal))
            {
                inAudio = true;
                continue;
            }

            if (!inAudio)
            {
                continue;
            }

            Match match = AvFoundationDevice().Match(line);
            if (!match.Success)
            {
                continue;
            }

            string index = match.Groups["index"].Value;
            string name = match.Groups["name"].Value.Trim();
            if (name.Length > 0)
            {
                devices.Add(new MicrophoneDevice(index, name, "AVFoundation"));
            }
        }

        return devices;
    }

    /// <summary>ffmpeg on the PATH, or in the Homebrew directories an app started from Finder does not search.</summary>
    private static string? FindFfmpeg()
    {
        string path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        return path.Split(':', StringSplitOptions.RemoveEmptyEntries)
            .Concat(["/opt/homebrew/bin", "/usr/local/bin"])
            .Select(folder => Path.Combine(folder, "ffmpeg"))
            .FirstOrDefault(File.Exists);
    }

    /// <summary>
    /// Parses <c>pactl list short sources</c>: index, name, driver, sample spec and state, tab-separated. Monitor sources are
    /// the loopback of an output, not microphones, so they are left out.
    /// </summary>
    internal static IReadOnlyList<MicrophoneDevice> ParsePactlSources(IEnumerable<string> lines)
    {
        List<MicrophoneDevice> devices = [];
        foreach (string line in lines)
        {
            string[] columns = line.Split('\t', StringSplitOptions.RemoveEmptyEntries);
            if (columns.Length < 2)
            {
                continue;
            }

            string name = columns[1].Trim();
            if (name.Length == 0 || name.EndsWith(".monitor", StringComparison.Ordinal))
            {
                continue;
            }

            devices.Add(new MicrophoneDevice(name, name, "PulseAudio"));
        }

        return devices;
    }

    [SupportedOSPlatform("windows")]
    private static List<MicrophoneDevice> WindowsInputs()
    {
        List<MicrophoneDevice> devices = [];
        int count = waveInGetNumDevs();
        for (int i = 0; i < count; i++)
        {
            var caps = new WaveInCaps();
            if (waveInGetDevCapsW((IntPtr)i, ref caps, Marshal.SizeOf<WaveInCaps>()) != 0)
            {
                continue;
            }

            string name = caps.ProductName?.Trim() ?? string.Empty;
            if (name.Length == 0)
            {
                name = $"Input device {i}";
            }

            devices.Add(new MicrophoneDevice(i.ToString(CultureInfo.InvariantCulture), name, "WinMM"));
        }

        return devices;
    }

    /// <summary>The output of a child program, one string per line; empty when it is missing, hangs or fails.</summary>
    private static IReadOnlyList<string> RunLines(string program, string arguments, bool includeStandardError = false)
    {
        try
        {
            using Process process = new()
            {
                StartInfo = new ProcessStartInfo(program, arguments)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                },
            };
            process.Start();
            Task<string> output = process.StandardOutput.ReadToEndAsync();
            Task<string> errors = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(ListTimeout))
            {
                process.Kill(entireProcessTree: true);
                return [];
            }

            if (!output.Wait(ListTimeout))
            {
                return [];
            }

            return includeStandardError
                ? output.Result.Split('\n').Concat(errors.Result.Split('\n')).ToList()
                : output.Result.Split('\n');
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException or System.IO.IOException)
        {
            return [];
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WaveInCaps
    {
        public short ManufacturerId;
        public short ProductId;
        public int DriverVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string? ProductName;
        public int Formats;
        public short Channels;
        public short Reserved;
    }

    [DllImport("winmm.dll")]
    private static extern int waveInGetNumDevs();

    [DllImport("winmm.dll", EntryPoint = "waveInGetDevCapsW", CharSet = CharSet.Unicode)]
    private static extern int waveInGetDevCapsW(IntPtr deviceId, ref WaveInCaps caps, int size);

    [GeneratedRegex(@"\[(?<index>\d+)\]\s+(?<name>.+?)\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex AvFoundationDevice();
}
