using iConsole.Localization;

namespace iTerminal.Application.Media.Speech;

/// <summary>
/// The recorder of this system: waveIn on Windows, <c>parecord</c> (then <c>arecord</c>) on Linux, and the ffmpeg
/// that is a runtime dependency anyway on macOS. Choosing finds programs on the PATH and opens nothing.
///
/// <para><paramref name="selectedDevice"/> is read on each <see cref="Create"/>, so the input the user picks in the settings
/// applies to the next recording. On macOS a chosen input is recorded through its AVFoundation index.</para>
/// </summary>
public sealed class MicrophoneCaptureFactory(Func<string, string?> findOnPath, Func<string?>? selectedDevice = null) : IMicrophoneCaptureFactory
{
    public IMicrophoneCapture Create()
    {
        string? device = selectedDevice?.Invoke();
        if (OperatingSystem.IsWindows())
        {
            return new WinMmMicrophoneCapture(device);
        }

        List<RecorderCommand> commands = OperatingSystem.IsMacOS() ? MacRecorders(device) : LinuxCommands(findOnPath, device);
        if (commands.Count == 0)
        {
            throw new SpeechException(OperatingSystem.IsMacOS()
                ? UiText.Get("Voice.NoFfmpeg", "Voice input needs ffmpeg to record. Install it from Tools > Runtime Dependencies.")
                : UiText.Get("Voice.NoRecorder", "Voice input needs parecord (pulseaudio-utils) or arecord (alsa-utils) to record."),
                unsupported: true);
        }

        return new ProcessMicrophoneCapture(commands);
    }

    /// <summary>The ffmpeg recorders on macOS. The Homebrew directories are searched after the PATH: an app started from Finder often has a short PATH.</summary>
    internal List<RecorderCommand> MacRecorders(string? device = null) =>
        MacCommands(program => findOnPath(program) ?? FindIn(program, "/opt/homebrew/bin", "/usr/local/bin"), device);

    /// <param name="device">The source the user chose, or empty for the default. The default recorders follow the chosen one, so a
    /// source that has gone (unplugged since) still records from the default input.</param>
    internal static List<RecorderCommand> LinuxCommands(Func<string, string?> find, string? device = null)
    {
        List<RecorderCommand> commands = [];
        if (!string.IsNullOrEmpty(device))
        {
            AddLinuxRecorders(commands, find, ProcessMicrophoneCapture.ParecordArgumentsFor(device), ProcessMicrophoneCapture.ArecordArgumentsFor(device));
        }

        AddLinuxRecorders(commands, find, ProcessMicrophoneCapture.ParecordArguments, ProcessMicrophoneCapture.ArecordArguments);
        return commands;
    }

    private static void AddLinuxRecorders(List<RecorderCommand> commands, Func<string, string?> find, string parecordArguments, string arecordArguments)
    {
        if (find("parecord") is { } parecord)
        {
            commands.Add(new RecorderCommand(parecord, parecordArguments));
        }

        if (find("arecord") is { } arecord)
        {
            commands.Add(new RecorderCommand(arecord, arecordArguments));
        }
    }

    /// <param name="device">The AVFoundation index the user chose (from <see cref="MicrophoneDevices"/>), or empty for the default.
    /// The chosen input comes first; the default recorders follow, so an input that has gone still records from the default.</param>
    internal static List<RecorderCommand> MacCommands(Func<string, string?> find, string? device = null)
    {
        if (find("ffmpeg") is not { } ffmpeg)
        {
            return [];
        }

        List<RecorderCommand> commands = [];
        if (!string.IsNullOrEmpty(device) && device.All(char.IsAsciiDigit))
        {
            commands.Add(new RecorderCommand(ffmpeg, ProcessMicrophoneCapture.FfmpegArguments(":" + device)));
        }

        // ":default" is the default input where ffmpeg knows it; ":0" is the first audio device where it does not.
        commands.Add(new RecorderCommand(ffmpeg, ProcessMicrophoneCapture.FfmpegArguments(":default")));
        commands.Add(new RecorderCommand(ffmpeg, ProcessMicrophoneCapture.FfmpegArguments(":0")));
        return commands;
    }

    private static string? FindIn(string program, params string[] directories) =>
        directories.Select(directory => Path.Combine(directory, program)).FirstOrDefault(File.Exists);
}
