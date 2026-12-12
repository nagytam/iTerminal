using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iTerminal.Presentation.Dialogs.Voice;

namespace iTerminal.Presentation.Commands;

[CommandKind(DialogCommandKind.VoiceRecorderDialog)]
public class VoiceRecorderDialogCommand(VoiceRecorderDialog voiceRecorderDialog) : ShowDialogCommand<VoiceRecorderDialog>(voiceRecorderDialog)
{
    public override string Title => "Voice recorder";
    public override string Description => "Record from the microphone to a WAV file, with an optional offline AI transcription (Whisper).";

    // No hot key: Ctrl+Shift+X is the password manager's alternate chord, every other Ctrl+Shift letter is bound (Ctrl+Shift+F
    // reaches the File menu's Ctrl+F mnemonic), and the function-key chords are taken or go to Quit (F10 ignores Alt).
    // Open it from Tools > Media or the command palette.
    public override Key? Key { get; init; } = null;
}
