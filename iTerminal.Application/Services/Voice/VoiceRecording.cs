using iConsole.Localization;
using iTerminal.Application.Media.Speech;
using iTerminal.Application.Services.Evidence;
using System.Globalization;

namespace iTerminal.Application.Services.Voice;

/// <summary>What a recording left behind: the WAV file, its length, and the transcript when one was asked for and obtained.</summary>
/// <param name="WavPath">The saved recording.</param>
/// <param name="Duration">The length of the audio.</param>
/// <param name="Transcript">The recognised text, or null when transcription was off or failed.</param>
/// <param name="TranscriptPath">The plain-text transcript beside the WAV file, or null when there is none.</param>
/// <param name="Problem">Why transcription did not happen when it was asked for, or null.</param>
public sealed record VoiceRecording(string WavPath, TimeSpan Duration, string? Transcript, string? TranscriptPath, string? Problem);
