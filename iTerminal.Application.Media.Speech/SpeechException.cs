namespace iTerminal.Application.Media.Speech;

/// <summary>
/// Voice input cannot work, and the message says why in words for the user (already localised): no microphone,
/// no recorder program, no permission, an engine that will not load. <see cref="Unsupported"/> marks a failure of the
/// system itself (no recorder, an engine that cannot run here), which no retry will fix.
/// </summary>
public sealed class SpeechException(string message, bool unsupported = false) : Exception(message)
{
    public bool Unsupported { get; } = unsupported;
}
