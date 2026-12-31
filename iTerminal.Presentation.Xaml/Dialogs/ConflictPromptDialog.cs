using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// The overwrite question, shown when a copy or move finds a file already at its target. Its answers are the buttons, each pressed by its
/// letter; the tick applies the answer to the rest of the run. Esc, or closing it any other way, is Cancel. Its layout is in
/// <c>ConflictPromptDialog.xaml</c>.
/// </summary>
public sealed partial class ConflictPromptDialog : XamlDialog
{
    private readonly TaskCompletionSource<(FileConflictChoice Choice, bool ApplyToAll)> _choice =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private volatile bool _abandoned;
    // What Close() publishes. Not default, which is Overwrite.
    private (FileConflictChoice Choice, bool ApplyToAll) _answer = (FileConflictChoice.Cancel, false);

    public ConflictPromptDialog(string title, string message, IThemeService themeService, IServiceProvider services)
        : base(title, themeService)
    {
        ViewModel = new ConflictPromptModel(message);
        InitializeComponent(services, ViewModel);
        foreach (var option in ViewModel.Options)
        {
            Answers.Add(option.Label, option.Key, () => Answer(option.Choice));
        }
    }

    public ConflictPromptModel ViewModel { get; }

    /// <summary>True once the question has an answer or was abandoned.</summary>
    public bool IsAnswered => _choice.Task.IsCompleted;

    protected override Size? PreferredSize => new Size(74, 12);

    protected override iConsole.Controls.IControl? InitialFocus => ApplyToAllBox;

    private void Answer(FileConflictChoice choice)
    {
        _answer = ViewModel.Answer(choice);
        Close();
        // A close that was vetoed leaves the question unanswered.
        _answer = (FileConflictChoice.Cancel, false);
    }

    /// <summary>Resolves once the user picks an answer. Throws <see cref="OperationCanceledException"/> if <paramref name="cancellationToken"/> fires first.</summary>
    public Task<(FileConflictChoice Choice, bool ApplyToAll)> WaitForChoiceAsync(CancellationToken cancellationToken) =>
        _choice.Task.WaitAsync(cancellationToken);

    /// <summary>The operation that asked was cancelled, so nobody will answer. Called from its thread: only records the fact.</summary>
    public void Abandon()
    {
        _abandoned = true;
        _choice.TrySetCanceled();
    }

    public override void Close()
    {
        if (!BeginClose()) return;
        // Esc, or any close without an answer, is Cancel.
        try
        {
            base.Close();
        }
        finally
        {
            // Published only now that focus is back: the caller resumes at once and may open the next dialog, which
            // remembers whatever has the focus at that moment.
            _choice.TrySetResult(_answer);
        }
    }

    public override void OnIdle()
    {
        base.OnIdle();
        if (_abandoned)
        {
            _abandoned = false;
            Close();
        }
    }
}
