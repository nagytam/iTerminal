using iConsole.Localization;
using iTerminal.Application.Media.Speech;
using iTerminal.Application.Services.Evidence;
using System.Globalization;

namespace iTerminal.Application.Services.Voice;

/// <summary>
/// The recorder behind the voice recorder dialog: one microphone session at a time, saved as a WAV file and, when asked,
/// transcribed offline with the Whisper model. The methods block or do disk and model work, so the dialog calls them from
/// a background task.
/// </summary>
public interface IVoiceRecorderService : IDisposable
{
    /// <summary>True when the Whisper model is on this computer. Cheap.</summary>
    bool IsModelInstalled { get; }

    /// <summary>Opens the microphone and starts recording. Blocks briefly.</summary>
    /// <exception cref="iTerminal.Application.Media.Speech.SpeechException">There is no microphone, recorder or permission.</exception>
    void Start();

    /// <summary>
    /// Ends the recording, saves it, and transcribes it when <paramref name="transcribe"/> is set. Returns null when there was
    /// no recording or it was too short to keep.
    /// </summary>
    Task<VoiceRecording?> StopAsync(bool transcribe, CancellationToken cancellationToken);

    /// <summary>Ends the recording without keeping it.</summary>
    void Discard();
}
