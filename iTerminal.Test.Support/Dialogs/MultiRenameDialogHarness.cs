using iTerminal.Presentation.Factories;
using iTerminal.Presentation.Dialogs;
using iTerminal.Infrastructure.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Rename;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Core.Test.Helper;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Test.Dialogs;

/// <summary>Builds and drives a multi-rename dialog; shared by the dialog tests and the Edit menu and command tests.</summary>
internal static class MultiRenameDialogHarness
{
    internal static MultiRenameDialog NewDialog(TaskManager taskManager, IContentModelService service) =>
        new(taskManager, service, new ProgressWindowFactory(TestTheme()), Mock.Of<IErrorPromptService>(), Mock.Of<IConflictPromptService>(),
            new FileSystemResolver(new FileSystemService(), null!, null!, null!, service), Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());

    internal static Mock<IContentModelService> ServiceFor(IContentModel model)
    {
        var service = new Mock<IContentModelService>();
        service.Setup(s => s.GetLastContentModel()).Returns(model);
        service.Setup(s => s.GetFocusedModel()).Returns(model);
        return service;
    }

    internal static TextBox Box(MultiRenameDialog dialog, string label) =>
        dialog.Controls.AsSnapshot().OfType<TextBox>().Single(box => box.Label == label);

    internal static void Type(MultiRenameDialog dialog, string pattern, string find = "", string replace = "")
    {
        Box(dialog, "Pattern").Text = pattern;
        Box(dialog, "Find").Text = find;
        Box(dialog, "Replace").Text = replace;
        dialog.RefreshPlanIfChanged();
    }
}
