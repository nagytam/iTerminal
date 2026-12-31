using iConsole.Controls;
using iConsole.Data;
using iConsole.Services;
using iConsole.Dialogs;
using iConsole.Test.Core;

namespace iConsole.Test.Dialogs;

/// <summary>
/// A question dialog hands its answer back only once it has closed and focus is back. The caller resumes at once and may open
/// the next dialog, which remembers whatever has the focus at that moment.
/// </summary>
[TestClass]
public class DialogAnswerOrderTest
{
    private static KeyEvent Key(ConsoleKey key, char character = '\0') => new(character, key, false, false, false);

    /// <summary>Shows the dialog over a focused field, sends the keys, and returns whether the task was done when the field got focus back.</summary>
    private static async Task<bool> AnswerAsync(Dialog dialog, Task answer, params KeyEvent[] keys)
    {
        var theme = new TestThemeService();
        var root = new Control(theme) { ViewSize = new Size(80, 25) };
        var field = new Control(theme) { CanFocus = true, ViewSize = new Size(10, 1) };
        root.AddControl(field);
        field.SetFocus();
        await field.ShowDialogAsync(dialog);
        dialog.OnInitializeLayout();
        field.ResetFocus();
        bool? completedWhenFocusCameBack = null;
        field.GotFocus += (_, _) => completedWhenFocusCameBack = answer.IsCompleted;

        foreach (KeyEvent key in keys)
        {
            await dialog.HandleKeyEventAsync(key);
        }

        Assert.IsNotNull(completedWhenFocusCameBack, "the field gets its focus back");
        Assert.IsTrue(answer.IsCompleted, "the question is answered");
        return completedWhenFocusCameBack.Value;
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ErrorPrompt_Continue()
    {
        var dialog = new ErrorPromptDialog("Copy error", "Failed", new TestThemeService());
        var choice = dialog.WaitForChoiceAsync(CancellationToken.None);

        Assert.IsFalse(await AnswerAsync(dialog, choice, Key(ConsoleKey.Spacebar, ' ')));
        Assert.IsTrue(await choice);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ErrorPrompt_EscCancels()
    {
        var dialog = new ErrorPromptDialog("Copy error", "Failed", new TestThemeService());
        var choice = dialog.WaitForChoiceAsync(CancellationToken.None);

        Assert.IsFalse(await AnswerAsync(dialog, choice, Key(ConsoleKey.Escape)));
        Assert.IsFalse(await choice);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ErrorPrompt_EscGivesTheAnswerTheCallerChose()
    {
        var dialog = new ErrorPromptDialog("Space", "Short", new TestThemeService(), "Pause", "Go on anyway") { DismissAnswer = true };
        var choice = dialog.WaitForChoiceAsync(CancellationToken.None);

        Assert.IsFalse(await AnswerAsync(dialog, choice, Key(ConsoleKey.Escape)));
        Assert.IsTrue(await choice);
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow('s', UnsavedChoice.Save)]
    [DataRow('d', UnsavedChoice.Discard)]
    public async Task UnsavedChanges_Letter(char letter, UnsavedChoice expected)
    {
        var dialog = new UnsavedChangesDialog("a.txt", new TestThemeService());

        Assert.IsFalse(await AnswerAsync(dialog, dialog.Choice, Key(ConsoleKey.NoName, letter)));
        Assert.AreEqual(expected, await dialog.Choice);
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow(ConsoleKey.Escape, UnsavedChoice.Cancel)]
    [DataRow(ConsoleKey.Spacebar, UnsavedChoice.Save)]
    public async Task UnsavedChanges_Key(ConsoleKey key, UnsavedChoice expected)
    {
        var dialog = new UnsavedChangesDialog("a.txt", new TestThemeService());

        Assert.IsFalse(await AnswerAsync(dialog, dialog.Choice, Key(key, key == ConsoleKey.Spacebar ? ' ' : '\0')));
        Assert.AreEqual(expected, await dialog.Choice);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Conflict_Overwrite()
    {
        var dialog = new ConflictPromptDialog("Copy", "a.txt exists", new TestThemeService());
        var choice = dialog.WaitForChoiceAsync(CancellationToken.None);

        // The dialog opens on the tick box; Tab reaches the first answer, Overwrite.
        Assert.IsFalse(await AnswerAsync(dialog, choice, Key(ConsoleKey.Tab, '\t'), Key(ConsoleKey.Spacebar, ' ')));
        Assert.AreEqual(FileConflictChoice.Overwrite, (await choice).Choice);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Conflict_EscCancels()
    {
        var dialog = new ConflictPromptDialog("Copy", "a.txt exists", new TestThemeService());
        var choice = dialog.WaitForChoiceAsync(CancellationToken.None);

        Assert.IsFalse(await AnswerAsync(dialog, choice, Key(ConsoleKey.Escape)));
        Assert.AreEqual(FileConflictChoice.Cancel, (await choice).Choice);
    }
}
