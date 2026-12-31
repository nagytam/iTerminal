using iConsole.Controls;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Display;
using iConsole.Services;
using iTerminal.Application.AI;
using iTerminal.Presentation.Xaml.Dialogs;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ConflictPromptDialog = iTerminal.Presentation.Xaml.Dialogs.ConflictPromptDialog;

namespace iTerminal.Presentation.Xaml.Test;

/// <summary>The XAML question dialogs hand their answer back only once they have closed and focus is back.</summary>
[TestClass]
public class DialogAnswerOrderTest
{
    private static readonly IThemeService Theme = CreateTheme();

    private static IThemeService CreateTheme()
    {
        var theme = new Mock<IThemeService> { DefaultValue = DefaultValue.Mock };
        theme.SetupGet(t => t.CurrentColorScheme).Returns(new ColorScheme());
        return theme.Object;
    }

    private static IServiceProvider Services() => new ServiceCollection()
        .AddSingleton(Theme)
        .AddSingleton(Mock.Of<IBeepService>())
        .AddSingleton(Mock.Of<IDateTimeProviderService>())
        .BuildServiceProvider();

    private static async Task<bool> AnswerAsync(Dialog dialog, Task answer, ConsoleKey key, char character, bool control = false)
    {
        var root = new Control(Theme) { ViewSize = new Size(100, 30) };
        var field = new Control(Theme) { CanFocus = true, ViewSize = new Size(10, 1) };
        root.AddControl(field);
        field.SetFocus();
        await field.ShowDialogAsync(dialog);
        dialog.OnInitializeLayout();
        field.ResetFocus();
        bool? completedWhenFocusCameBack = null;
        field.GotFocus += (_, _) => completedWhenFocusCameBack = answer.IsCompleted;

        await dialog.HandleKeyEventAsync(new KeyEvent(character, key, false, false, control));

        Assert.IsNotNull(completedWhenFocusCameBack, "the field gets its focus back");
        Assert.IsTrue(answer.IsCompleted, "the question is answered");
        return completedWhenFocusCameBack.Value;
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow(ConsoleKey.Y, 'y', true)]
    [DataRow(ConsoleKey.N, 'n', false)]
    [DataRow(ConsoleKey.Escape, '\0', false)]
    public async Task Approval(ConsoleKey key, char character, bool expected)
    {
        var dialog = new ApprovalDialog(Theme, Services(), new ApprovalModel(new AiActionApprovalRequest("Delete", ["a.txt"])));

        Assert.IsFalse(await AnswerAsync(dialog, dialog.Result, key, character));
        Assert.AreEqual(expected, await dialog.Result);
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow(ConsoleKey.O, 'o', FileConflictChoice.Overwrite)]
    [DataRow(ConsoleKey.Escape, '\0', FileConflictChoice.Cancel)]
    public async Task Conflict(ConsoleKey key, char character, FileConflictChoice expected)
    {
        var dialog = new ConflictPromptDialog("Copy", "a.txt exists", Theme, Services());
        var choice = dialog.WaitForChoiceAsync(CancellationToken.None);

        // The answers are buttons, pressed by Ctrl and their letter.
        Assert.IsFalse(await AnswerAsync(dialog, choice, key, character, control: key == ConsoleKey.O));
        Assert.AreEqual(expected, (await choice).Choice);
    }
}
