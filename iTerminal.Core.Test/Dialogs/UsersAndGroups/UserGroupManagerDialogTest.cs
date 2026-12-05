using iTerminal.Presentation.Dialogs.UsersAndGroups;
using iTerminal.Application.Services.UsersAndGroups;
using iConsole.Prompts;
using iConsole.Test.Core;
using iConsole.Services;
using iConsole.Data;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Test.Dialogs.UsersAndGroups;

[TestClass]
public class UserGroupManagerDialogTest
{
    [TestMethod]
    public async Task LoadsAndFiltersUsersAndSwitchesToGroups()
    {
        Mock<IUserGroupService> service = CreateService();
        Mock<IPromptService> prompts = new(MockBehavior.Strict);
        UserGroupManagerDialog dialog = new(service.Object, prompts.Object, Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());
        await ShowAsync(dialog);
        await WaitUntilAsync(() =>
        {
            dialog.ApplyPendingForTest();
            return !dialog.IsBusyForTest;
        }, "the local accounts to load");

        Assert.AreEqual(2, dialog.VisibleUsersForTest().Count);
        ScreenBuffer screen = Render(dialog);
        AssertScreenContains(screen, "ada");
        AssertScreenContains(screen, "Full name");
        AssertScreenContains(screen, " │ ");
        AssertScreenContains(screen, "2 of 2 shown");

        dialog.FilterBoxForTest.SetFocus();
        await dialog.HandleKeyEventAsync(Char('b'));
        Assert.AreEqual("bob", dialog.VisibleUsersForTest().Single().Name);
        AssertScreenContains(Render(dialog), "1 of 2 shown");

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));
        Assert.IsTrue(dialog.TableForTest.IsFocused, "Enter in the filter moves the focus to the list");
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
        Assert.IsTrue(dialog.IsShowingGroupsForTest);
        Assert.AreEqual("staff", dialog.VisibleGroupsForTest().Single().Name);
        AssertScreenContains(Render(dialog), "staff");
        AssertScreenDoesNotContain(Render(dialog), "Full name");
    }

    [TestMethod]
    public async Task CreatingAUserUsesMaskedPasswordPromptAndRefreshesTheList()
    {
        List<LocalUser> users = [new("ada", "Ada Lovelace")];
        Mock<IUserGroupService> service = CreateService(users);
        service.Setup(item => item.CreateUserAsync("new-user", "New User", "hidden-password", It.IsAny<CancellationToken>()))
            .Callback(() => users.Add(new LocalUser("new-user", "New User")))
            .ReturnsAsync(new UserGroupActionResult(true, "new-user was created."));

        Queue<string?> answers = new(["new-user", "New User", "hidden-password"]);
        List<bool> secretPrompts = [];
        Mock<IPromptService> prompts = new();
        prompts.Setup(item => item.AskAsync(It.IsAny<TextPrompt<string>>(), It.IsAny<CancellationToken>()))
            .Callback<TextPrompt<string>, CancellationToken>((prompt, _) => secretPrompts.Add(prompt.IsSecret))
            .Returns(() => Task.FromResult(answers.Dequeue()));

        UserGroupManagerDialog dialog = new(service.Object, prompts.Object, Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());
        await ShowAsync(dialog);
        await WaitUntilAsync(() =>
        {
            dialog.ApplyPendingForTest();
            return !dialog.IsBusyForTest;
        }, "the initial accounts to load");
        await dialog.HandleKeyEventAsync(Char('n'));
        await WaitUntilAsync(() =>
        {
            dialog.ApplyPendingForTest();
            return !dialog.IsBusyForTest && dialog.StatusForTest.Contains("created", StringComparison.OrdinalIgnoreCase);
        },
            "the user creation to finish");

        Assert.AreEqual(3, secretPrompts.Count);
        Assert.IsTrue(secretPrompts[2]);
        Assert.IsTrue(dialog.VisibleUsersForTest().Any(user => user.Name == "new-user"));
        AssertScreenDoesNotContain(Render(dialog), "hidden-password");
        service.Verify(item => item.CreateUserAsync("new-user", "New User", "hidden-password", It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task DeletingAUserRequiresConfirmation()
    {
        Mock<IUserGroupService> service = CreateService();
        Mock<IPromptService> prompts = new();
        prompts.SetupSequence(item => item.ConfirmAsync(It.IsAny<ConfirmationPrompt>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false)
            .ReturnsAsync(true);

        UserGroupManagerDialog dialog = new(service.Object, prompts.Object, Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());
        await ShowAsync(dialog);
        await WaitUntilAsync(() =>
        {
            dialog.ApplyPendingForTest();
            return !dialog.IsBusyForTest;
        }, "the initial accounts to load");

        await dialog.HandleKeyEventAsync(Char('d'));
        service.Verify(item => item.DeleteUserAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        await dialog.HandleKeyEventAsync(Char('d'));
        await WaitUntilAsync(() =>
        {
            dialog.ApplyPendingForTest();
            return !dialog.IsBusyForTest && dialog.StatusForTest.Contains("deleted", StringComparison.OrdinalIgnoreCase);
        },
            "the confirmed deletion to finish");

        service.Verify(item => item.DeleteUserAsync("ada", It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task SelectionScrollsToKeepSelectedAccountVisible()
    {
        List<LocalUser> users = Enumerable.Range(0, 30)
            .Select(index => new LocalUser($"user-{index:D2}", $"User {index:D2}"))
            .ToList();
        Mock<IUserGroupService> service = CreateService(users);
        Mock<IPromptService> prompts = new(MockBehavior.Strict);
        UserGroupManagerDialog dialog = new(service.Object, prompts.Object, Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());
        await ShowAsync(dialog);
        await WaitUntilAsync(() =>
        {
            dialog.ApplyPendingForTest();
            return !dialog.IsBusyForTest;
        }, "the local accounts to load");

        for (int index = 0; index < 20; index++)
        {
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow, '\0'));
        }

        ScreenBuffer screen = Render(dialog);
        AssertScreenContains(screen, "user-20");
        AssertScreenDoesNotContain(screen, "user-00");
    }

    [TestMethod]
    public async Task ActionsAreButtonsEnabledForTheSelection()
    {
        Mock<IUserGroupService> service = CreateService();
        Mock<IPromptService> prompts = new(MockBehavior.Strict);
        UserGroupManagerDialog dialog = new(service.Object, prompts.Object, Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());
        await ShowAsync(dialog);
        await WaitUntilAsync(() =>
        {
            dialog.ApplyPendingForTest();
            return !dialog.IsBusyForTest;
        }, "the local accounts to load");

        Assert.IsTrue(dialog.ButtonForTest("New").IsEnabled);
        Assert.IsTrue(dialog.ButtonForTest("Delete").IsEnabled);
        Assert.IsTrue(dialog.ButtonForTest("Password").IsEnabled);
        Assert.IsTrue(dialog.ButtonForTest("Add to group").IsEnabled);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
        Assert.IsTrue(dialog.IsShowingGroupsForTest);
        Assert.IsFalse(dialog.ButtonForTest("Password").IsEnabled, "a password belongs to a user, not a group");
        Assert.IsFalse(dialog.ButtonForTest("Add to group").IsEnabled, "membership belongs to a user, not a group");
        Assert.IsTrue(dialog.ButtonForTest("Edit").IsEnabled, "a group can be renamed");
    }

    [TestMethod]
    public async Task TypingInTheFilterNeverRunsAnAction()
    {
        Mock<IUserGroupService> service = CreateService();
        Mock<IPromptService> prompts = new();
        UserGroupManagerDialog dialog = new(service.Object, prompts.Object, Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());
        await ShowAsync(dialog);
        await WaitUntilAsync(() =>
        {
            dialog.ApplyPendingForTest();
            return !dialog.IsBusyForTest;
        }, "the local accounts to load");

        dialog.FilterBoxForTest.SetFocus();
        foreach (char letter in "dnpar")
        {
            await dialog.HandleKeyEventAsync(Char(letter));
        }

        Assert.AreEqual("dnpar", dialog.FilterBoxForTest.Text);
        prompts.Verify(item => item.ConfirmAsync(It.IsAny<ConfirmationPrompt>(), It.IsAny<CancellationToken>()), Times.Never);
        prompts.Verify(item => item.AskAsync(It.IsAny<TextPrompt<string>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task SpaceOnAFocusedButtonRunsItsAction()
    {
        Mock<IUserGroupService> service = CreateService();
        Mock<IPromptService> prompts = new();
        prompts.Setup(item => item.ConfirmAsync(It.IsAny<ConfirmationPrompt>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        UserGroupManagerDialog dialog = new(service.Object, prompts.Object, Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());
        await ShowAsync(dialog);
        await WaitUntilAsync(() =>
        {
            dialog.ApplyPendingForTest();
            return !dialog.IsBusyForTest;
        }, "the local accounts to load");

        dialog.ButtonForTest("Delete").SetFocus();
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Spacebar, ' '));

        prompts.Verify(item => item.ConfirmAsync(It.Is<ConfirmationPrompt>(prompt => prompt.Question.Contains("ada", StringComparison.Ordinal)), It.IsAny<CancellationToken>()), Times.Once);
        service.Verify(item => item.DeleteUserAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Mock<IUserGroupService> CreateService(List<LocalUser>? users = null)
    {
        users ??= [new LocalUser("ada", "Ada Lovelace"), new LocalUser("bob", "Bob Example")];
        Mock<IUserGroupService> service = new();
        service.Setup(item => item.ListUsersAsync(It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult<IReadOnlyList<LocalUser>>([.. users]));
        service.Setup(item => item.ListGroupsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new LocalGroup("staff")]);
        service.Setup(item => item.DeleteUserAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string name, CancellationToken _) => new UserGroupActionResult(true, $"{name} was deleted."));
        return service;
    }
}
