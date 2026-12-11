using iConsole.Localization;

namespace iConsole.Media.Speech;

/// <summary>
/// The recorder of this system: waveIn on Windows, <c>parecord</c> (then <c>arecord</c>) on Linux, and the ffmpeg
/// that is a runtime dependency anyway on macOS. Choosing finds programs on the PATH and opens nothing.
/// </summary>
/// <param name="selectedDevice">Read on each recording: the name of the microphone the user chose, or null for the system default.</param>
public sealed class MicrophoneCaptureFactory(Func<string, string?> findOnPath, Func<string?>? selectedDevice = null) : IMicrophoneCaptureFactory
{
    public IMicrophoneCapture Create()
    {
        if (OperatingSystem.IsWindows())
        {
            return new WinMmMicrophoneCapture(selectedDevice?.Invoke());
        }

        List<RecorderCommand> commands = OperatingSystem.IsMacOS() ? MacRecorders() : LinuxCommands(findOnPath);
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
    internal List<RecorderCommand> MacRecorders() =>
        MacCommands(program => findOnPath(program) ?? FindIn(program, "/opt/homebrew/bin", "/usr/local/bin"));

    internal static List<RecorderCommand> LinuxCommands(Func<string, string?> find)
    {
        List<RecorderCommand> commands = [];
        if (find("parecord") is { } parecord)
        {
            commands.Add(new RecorderCommand(parecord, ProcessMicrophoneCapture.ParecordArguments));
        }

        if (find("arecord") is { } arecord)
        {
            commands.Add(new RecorderCommand(arecord, ProcessMicrophoneCapture.ArecordArguments));
        }

        return commands;
    }

    internal static List<RecorderCommand> MacCommands(Func<string, string?> find)
    {
        if (find("ffmpeg") is not { } ffmpeg)
        {
            return [];
        }

        // ":default" is the default input where ffmpeg knows it; ":0" is the first audio device where it does not.
        return
        [
            new RecorderCommand(ffmpeg, ProcessMicrophoneCapture.FfmpegArguments(":default")),
            new RecorderCommand(ffmpeg, ProcessMicrophoneCapture.FfmpegArguments(":0")),
        ];
    }

    private static string? FindIn(string program, params string[] directories) =>
        directories.Select(directory => Path.Combine(directory, program)).FirstOrDefault(File.Exists);
}
