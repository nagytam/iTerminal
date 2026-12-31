using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;

namespace iConsole.Dialogs;

/// <summary>
/// Modal Continue/Cancel prompt used by long-running batch operations (e.g. a folder copy/move/
/// delete pipeline) to ask the user how to proceed after a single item fails, without aborting the
/// whole operation. <see cref="WaitForChoiceAsync"/> resolves once either button is pressed: true
/// means Continue (skip the failing item and keep going), false means Cancel (abort the rest).
/// </summary>
public class ErrorPromptDialog : Dialog
{
    private readonly TaskCompletionSource<bool> _choice = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly string _message;
    private readonly Button _continueButton;
    private readonly Button _cancelButton;

    // The button pressed, or null when none was.
    private bool? _answer;

    private sealed class ChoiceCommand(ErrorPromptDialog dialog, bool result) : Command
    {
        public override Task ExecuteAsync(object? args)
        {
            dialog.Answer(result);
            return Task.CompletedTask;
        }
    }

    public ErrorPromptDialog(string title, string message, IThemeService themeService, string? acceptLabel = null, string? declineLabel = null)
        : base(title, themeService)
    {
        _message = message;
        acceptLabel ??= iConsole.Localization.UiText.Get("Common.Continue", "Continue");
        declineLabel ??= iConsole.Localization.UiText.Get("Common.Cancel", "Cancel");
        // Hot keys are the first letters, unless both would be the same: then the decline label's second. So the English
        // pair Continue / Cancel gets C and a, and a translated pair follows the same rule in its own words.
        var acceptKey = acceptLabel[0];
        var declineKey = char.ToUpperInvariant(declineLabel[0]) == char.ToUpperInvariant(acceptKey) && declineLabel.Length > 1
            ? declineLabel[1]
            : declineLabel[0];
        _continueButton = new Button(acceptLabel, new ChoiceCommand(this, true), themeService) { HotKeyChar = acceptKey };
        _cancelButton = new Button(declineLabel, new ChoiceCommand(this, false), themeService) { HotKeyChar = declineKey };

        AddControl(_continueButton);
        AddControl(_cancelButton);
    }

    /// <summary>
    /// What Esc, or any close without a button, answers. False (Cancel) by default; a question whose second button is not
    /// the harmless one sets it to true.
    /// </summary>
    public bool DismissAnswer { get; init; }

    private void Answer(bool shouldContinue)
    {
        _answer = shouldContinue;
        Close();
        // A close that was vetoed leaves the question unanswered.
        _answer = null;
    }

    public override void Close()
    {
        if (!BeginClose()) return;
        try
        {
            base.Close();
        }
        finally
        {
            // Published only now that focus is back: the caller resumes at once and may open the next dialog, which
            // remembers whatever has the focus at that moment.
            _choice.TrySetResult(_answer ?? DismissAnswer);
        }
    }

    /// <summary>
    /// Resolves once the user picks a button, or with <see cref="DismissAnswer"/> when the dialog is closed any other way (Esc). If <paramref name="cancellationToken"/> fires first
    /// (the surrounding operation was cancelled while the prompt was up), this throws
    /// <see cref="OperationCanceledException"/> instead of hanging forever on an abandoned dialog.
    /// </summary>
    public Task<bool> WaitForChoiceAsync(CancellationToken cancellationToken) => _choice.Task.WaitAsync(cancellationToken);

    private volatile bool _abandoned;

    /// <summary>
    /// The operation that asked was cancelled, so nobody will answer. Called from its thread, so it only records the fact:
    /// the dialog takes itself down on the UI thread at its next idle pass.
    /// </summary>
    public void Abandon()
    {
        _abandoned = true;
        _choice.TrySetCanceled();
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

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        if (Parent != null)
        {
            CenterInParent(new Size(74, 10));
        }

        var buttonWidth = (ViewSize.Width - 6) / 2;
        _continueButton.Position = new Position(2, ViewSize.Height - 2);
        _continueButton.ViewSize = new Size(buttonWidth, 1);
        _cancelButton.Position = new Position(2 + buttonWidth + 2, ViewSize.Height - 2);
        _cancelButton.ViewSize = new Size(buttonWidth, 1);
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        var lines = _message.Split(Environment.NewLine);
        var y = 2;
        foreach (var line in lines)
        {
            var s = new ConxelString(line, Color.White, Color.DarkRed);
            buffer.Write(ZOrder, new Position(AbsolutePosition.X + 2, (uint)(AbsolutePosition.Y + y)), new Size(ViewSize.Width - 4, 1), s);
            y++;
        }
    }
}
