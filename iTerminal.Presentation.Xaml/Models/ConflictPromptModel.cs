using iConsole.Localization;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One answer of the overwrite question: what it chooses, its button caption and the letter that presses it.</summary>
public readonly record struct ConflictOption(FileConflictChoice Choice, string Label, char Key);

/// <summary>
/// The model of the overwrite question: the message, the "apply to all remaining conflicts" tick and the answers, in the original's
/// order and with its keys. Cancel is the last answer; Esc is Cancel too.
/// </summary>
public sealed class ConflictPromptModel(string message) : ObservableModel
{
    private bool _applyToAll;

    /// <summary>"{file} is already in the target folder."</summary>
    public string Message { get; } = message;

    public string ApplyToAllLabel => UiText.Get("Conflict.ApplyToAll", "Apply to all remaining conflicts");

    /// <summary>Ticked, the answer given also applies to the rest of the run.</summary>
    public bool ApplyToAll
    {
        get => _applyToAll;
        set => Set(ref _applyToAll, value);
    }

    /// <summary>The answers, two rows of three buttons.</summary>
    public IReadOnlyList<ConflictOption> Options { get; } =
    [
        new(FileConflictChoice.Overwrite, UiText.Get("Conflict.Overwrite", "Overwrite"), 'O'),
        new(FileConflictChoice.Skip, UiText.Get("Conflict.Skip", "Skip"), 'S'),
        new(FileConflictChoice.Rename, UiText.Get("Conflict.Rename", "Rename"), 'R'),
        new(FileConflictChoice.KeepNewer, UiText.Get("Conflict.KeepNewer", "Keep newer"), 'N'),
        new(FileConflictChoice.KeepLarger, UiText.Get("Conflict.KeepLarger", "Keep larger"), 'L'),
        new(FileConflictChoice.Cancel, UiText.Get("Common.Cancel", "Cancel"), 'C'),
    ];

    /// <summary>The answer as the service returns it: the choice, and the tick as it stands.</summary>
    public (FileConflictChoice Choice, bool ApplyToAll) Answer(FileConflictChoice choice) => (choice, ApplyToAll);
}
