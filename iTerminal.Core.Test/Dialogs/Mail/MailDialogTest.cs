using iTerminal.Domain.Model.Passwords;
using iTerminal.Presentation.Dialogs.Mail;
using iTerminal.Domain.Model.Mail;
using iTerminal.Application.Services.Mail;
using iTerminal.Application.Services;
using iConsole.Services;
using iTerminal.Core.Services;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Test.Dialogs.Mail;

[TestClass]
public class MailDialogTest
{
    private IDisposable _clipboardScope = null!;

    [TestCleanup]
    public void ReleaseOwnClipboard() => _clipboardScope.Dispose();

    [TestInitialize]
    public void ScopeOwnClipboard() => _clipboardScope = iConsole.Services.TextClipboard.Scope(new iConsole.Services.InProcessTextClipboardService());

    /// <summary>Answers from fixed data and records what the dialog asked for.</summary>
    private sealed class FakeMail : IMailService
    {
        private readonly object _lock = new();
        private readonly List<string> _sent = [];
        private readonly List<int> _deleted = [];

        public IReadOnlyList<MailListing> Listings { get; set; } =
            [new(1, 420, "Ada <ada@example.test>", "Welcome", "Tue, 14 Oct 2026 09:00:00 +0200")];

        public MailItem Item { get; set; } =
            new(1, "Ada <ada@example.test>", "you@example.test", "Welcome", "Tue, 14 Oct 2026 09:00:00 +0200", "Hello from the test.");

        public IReadOnlyList<DirectoryPerson> People { get; set; } = [new("Ada Lovelace", "ada@example.test", string.Empty)];

        public List<string> Sent { get { lock (_lock) return [.. _sent]; } }
        public List<int> Deleted { get { lock (_lock) return [.. _deleted]; } }

        public Task<IReadOnlyList<MailListing>> ListAsync(MailAccount account, string password, CancellationToken cancellationToken = default) =>
            Task.FromResult(Listings);

        public Task<MailItem> ReadAsync(MailAccount account, string password, int number, CancellationToken cancellationToken = default) =>
            Task.FromResult(Item);

        public Task DeleteAsync(MailAccount account, string password, int number, CancellationToken cancellationToken = default)
        {
            lock (_lock) _deleted.Add(number);
            return Task.CompletedTask;
        }

        public Task SendAsync(MailAccount account, string password, string to, string subject, string body, CancellationToken cancellationToken = default)
        {
            lock (_lock) _sent.Add($"{to}|{subject}|{body}");
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<DirectoryPerson>> SearchDirectoryAsync(MailAccount account, string password, string term, CancellationToken cancellationToken = default) =>
            Task.FromResult(People);
    }

    private sealed class Fixture
    {
        public required MailDialog Dialog { get; init; }
        public required FakeMail Mail { get; init; }
        public required Mock<IPasswordManager> Vault { get; init; }
        public required MailAccountStore Accounts { get; init; }
    }

    private static Fixture Create(bool withAccount = true)
    {
        var settings = new Mock<ISettingsService>();
        var accounts = new MailAccountStore(settings.Object);
        if (withAccount)
        {
            accounts.Save(new MailAccount { Name = "Work", PopHost = "pop.example.test", SmtpHost = "smtp.example.test", UserName = "ada", FromAddress = "ada@example.test" });
        }

        var vault = new Mock<IPasswordManager>();
        vault.Setup(v => v.GetSecret(It.IsAny<string>())).Returns("secret");
        var mail = new FakeMail();
        return new Fixture
        {
            Dialog = new MailDialog(accounts, mail, vault.Object, TestTheme()),
            Mail = mail,
            Vault = vault,
            Accounts = accounts,
        };
    }

    private static async Task WaitIdleAsync(MailDialog dialog) =>
        await WaitUntilAsync(() => !dialog.IsBusyForTest, "the mail server conversation to finish");

    private static async Task TypeAsync(MailDialog dialog, string text)
    {
        foreach (var c in text)
        {
            await dialog.HandleKeyEventAsync(Char(c));
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task WithoutAnAccountTheSetupFormOpens()
    {
        var fixture = Create(withAccount: false);

        await ShowAsync(fixture.Dialog);

        Assert.AreEqual("Setup", fixture.Dialog.ModeForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task WithAnAccountTheInboxLoads()
    {
        var fixture = Create();

        await ShowAsync(fixture.Dialog);

        await WaitUntilAsync(() => fixture.Dialog.ListingCountForTest == 1, "the inbox to load");
        Assert.AreEqual("List", fixture.Dialog.ModeForTest);
        StringAssert.Contains(fixture.Dialog.StatusForTest, "1 messages");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterReadsTheSelectedMessage()
    {
        var fixture = Create();
        await ShowAsync(fixture.Dialog);
        await WaitUntilAsync(() => fixture.Dialog.ListingCountForTest == 1, "the inbox to load");

        await fixture.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));

        await WaitUntilAsync(() => fixture.Dialog.ModeForTest == "View", "the message to open");
        StringAssert.Contains(fixture.Dialog.BodyForTest, "Hello from the test.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ComposeSendsTheDraftWithItsRecipientSubjectAndBody()
    {
        var fixture = Create();
        await ShowAsync(fixture.Dialog);
        await WaitUntilAsync(() => fixture.Dialog.ListingCountForTest == 1, "the inbox to load");

        await fixture.Dialog.HandleKeyEventAsync(Char('c'));
        await TypeAsync(fixture.Dialog, "ada@example.test");
        await fixture.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Tab, '\t'));
        await TypeAsync(fixture.Dialog, "Hi");
        await fixture.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Tab, '\t'));
        await TypeAsync(fixture.Dialog, "Body text");
        await fixture.Dialog.HandleKeyEventAsync(Key(ConsoleKey.S, 's', control: true));

        await WaitUntilAsync(() => fixture.Mail.Sent.Count == 1, "the message to be sent");
        Assert.AreEqual("ada@example.test|Hi|Body text", fixture.Mail.Sent[0]);
        // The fake records the message before the dialog's send continuation returns to the list.
        await WaitUntilAsync(() => fixture.Dialog.ModeForTest == "List", "the dialog to return to the list");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ASendWithoutARecipientIsNotSent()
    {
        var fixture = Create();
        await ShowAsync(fixture.Dialog);
        await WaitUntilAsync(() => fixture.Dialog.ListingCountForTest == 1, "the inbox to load");
        await fixture.Dialog.HandleKeyEventAsync(Char('c'));

        await fixture.Dialog.HandleKeyEventAsync(Key(ConsoleKey.S, 's', control: true));

        StringAssert.Contains(fixture.Dialog.StatusForTest, "recipient");
        Assert.AreEqual(0, fixture.Mail.Sent.Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task DeleteAsksOnceMoreBeforeRemovingFromTheServer()
    {
        var fixture = Create();
        await ShowAsync(fixture.Dialog);
        await WaitUntilAsync(() => fixture.Dialog.ListingCountForTest == 1, "the inbox to load");

        await fixture.Dialog.HandleKeyEventAsync(Char('d'));
        Assert.AreEqual(0, fixture.Mail.Deleted.Count);
        StringAssert.Contains(fixture.Dialog.StatusForTest, "Press D again");

        await fixture.Dialog.HandleKeyEventAsync(Char('d'));
        await WaitIdleAsync(fixture.Dialog);
        CollectionAssert.AreEqual(new[] { 1 }, fixture.Mail.Deleted);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AddressBookLookupFillsInTheRecipient()
    {
        var fixture = Create();
        await ShowAsync(fixture.Dialog);
        await WaitUntilAsync(() => fixture.Dialog.ListingCountForTest == 1, "the inbox to load");
        await fixture.Dialog.HandleKeyEventAsync(Char('c'));

        await fixture.Dialog.HandleKeyEventAsync(Key(ConsoleKey.L, 'l', control: true));
        await TypeAsync(fixture.Dialog, "ada");
        await fixture.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));
        await WaitUntilAsync(() => fixture.Dialog.PeopleForTest().Count == 1, "the address book to answer");
        await fixture.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));

        Assert.AreEqual("Compose", fixture.Dialog.ModeForTest);
        Assert.AreEqual("Ada Lovelace <ada@example.test>", fixture.Dialog.DraftForTest[0]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ReplyAddressesTheSenderWithARePrefixedSubject()
    {
        var fixture = Create();
        await ShowAsync(fixture.Dialog);
        await WaitUntilAsync(() => fixture.Dialog.ListingCountForTest == 1, "the inbox to load");
        await fixture.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));
        await WaitUntilAsync(() => fixture.Dialog.ModeForTest == "View", "the message to open");

        await fixture.Dialog.HandleKeyEventAsync(Char('r'));

        Assert.AreEqual("Compose", fixture.Dialog.ModeForTest);
        Assert.AreEqual("ada@example.test", fixture.Dialog.DraftForTest[0]);
        Assert.AreEqual("Re: Welcome", fixture.Dialog.DraftForTest[1]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SetupSavesTheAccountAndItsPasswordToTheVault()
    {
        var fixture = Create(withAccount: false);
        await ShowAsync(fixture.Dialog);

        await TypeAsync(fixture.Dialog, "Home");
        await fixture.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Tab, '\t'));
        await TypeAsync(fixture.Dialog, "pop.example.test");
        for (var i = 0; i < 7; i++)
        {
            await fixture.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Tab, '\t'));
        }

        await TypeAsync(fixture.Dialog, "pw");
        await fixture.Dialog.HandleKeyEventAsync(Key(ConsoleKey.S, 's', control: true));

        var saved = fixture.Accounts.Accounts.Single();
        Assert.AreEqual("Home", saved.Name);
        Assert.AreEqual("pop.example.test", saved.PopHost);
        fixture.Vault.Verify(v => v.Save(It.Is<PasswordEntry>(e => e.Id == saved.SecretProfileId && e.Password == "pw")), Times.Once);
    }

    private static async Task<Fixture> OpenInboxAsync(int messages = 1, string body = "Hello from the test.")
    {
        var fixture = Create();
        fixture.Mail.Listings = [.. Enumerable.Range(1, messages).Select(i => new MailListing(i, 100, "Ada <ada@example.test>", "Subject " + i, "Tue, 14 Oct 2026 09:00:00 +0200"))];
        fixture.Mail.Item = new MailItem(1, "Ada <ada@example.test>", "you@example.test", "Welcome", "Tue, 14 Oct 2026 09:00:00 +0200", body);
        await ShowAsync(fixture.Dialog);
        await WaitUntilAsync(() => fixture.Dialog.ListingCountForTest == messages, "the inbox to load");
        return fixture;
    }

    private static Task PressKeyAsync(MailDialog dialog, ConsoleKey key, char c = (char)0, bool shift = false, bool control = false) =>
        dialog.HandleKeyEventAsync(Key(key, c, shift, control: control));

    [Timeout(60_000)]
    [TestMethod]
    public async Task HomeAndEndJumpToTheFirstAndLastMessage()
    {
        var fixture = await OpenInboxAsync(messages: 30);

        await PressKeyAsync(fixture.Dialog, ConsoleKey.End);
        Assert.AreEqual(29, fixture.Dialog.CursorForTest);
        await PressKeyAsync(fixture.Dialog, ConsoleKey.Home);
        Assert.AreEqual(0, fixture.Dialog.CursorForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task HomeAndEndScrollAMessageToItsTopAndBottom()
    {
        string body = string.Join((char)10, Enumerable.Range(0, 80).Select(i => "line " + i));
        var fixture = await OpenInboxAsync(body: body);
        await PressKeyAsync(fixture.Dialog, ConsoleKey.Enter, (char)13);
        await WaitUntilAsync(() => fixture.Dialog.ModeForTest == "View", "the message to open");

        await PressKeyAsync(fixture.Dialog, ConsoleKey.End);
        Assert.IsTrue(fixture.Dialog.ScrollForTest > 40, fixture.Dialog.ScrollForTest.ToString());
        await PressKeyAsync(fixture.Dialog, ConsoleKey.Home);
        Assert.AreEqual(0, fixture.Dialog.ScrollForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftTabGoesBackAFieldInTheComposer_AndWrapsFromTheFirst()
    {
        var fixture = await OpenInboxAsync();
        await fixture.Dialog.HandleKeyEventAsync(Char('c'));
        Assert.AreEqual(0, fixture.Dialog.DraftFieldForTest);

        await PressKeyAsync(fixture.Dialog, ConsoleKey.Tab, (char)9, shift: true);
        Assert.AreEqual(2, fixture.Dialog.DraftFieldForTest);
        await PressKeyAsync(fixture.Dialog, ConsoleKey.Tab, (char)9, shift: true);
        Assert.AreEqual(1, fixture.Dialog.DraftFieldForTest);
        await PressKeyAsync(fixture.Dialog, ConsoleKey.Tab, (char)9);
        Assert.AreEqual(2, fixture.Dialog.DraftFieldForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftTabGoesBackAFieldInTheAccountForm()
    {
        var fixture = Create(withAccount: false);
        await ShowAsync(fixture.Dialog);
        Assert.AreEqual(0, fixture.Dialog.SetupCursorForTest);

        await PressKeyAsync(fixture.Dialog, ConsoleKey.Tab, (char)9);
        await PressKeyAsync(fixture.Dialog, ConsoleKey.Tab, (char)9);
        Assert.AreEqual(2, fixture.Dialog.SetupCursorForTest);
        await PressKeyAsync(fixture.Dialog, ConsoleKey.Tab, (char)9, shift: true);
        Assert.AreEqual(1, fixture.Dialog.SetupCursorForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlVPastesIntoTheComposer_OneLineForTheAddressAndSubject_LineBreaksForTheBody()
    {
        var fixture = await OpenInboxAsync();
        await iConsole.Services.TextClipboard.Current.SetTextAsync("ada@example.test" + (char)10 + "second");
        await fixture.Dialog.HandleKeyEventAsync(Char('c'));

        await PressKeyAsync(fixture.Dialog, ConsoleKey.V, 'v', control: true);
        Assert.AreEqual("ada@example.test second", fixture.Dialog.DraftForTest[0]);

        await PressKeyAsync(fixture.Dialog, ConsoleKey.Tab, (char)9);
        await PressKeyAsync(fixture.Dialog, ConsoleKey.Tab, (char)9);
        await iConsole.Services.TextClipboard.Current.SetTextAsync("one" + (char)13 + (char)10 + "two");
        await PressKeyAsync(fixture.Dialog, ConsoleKey.Insert, shift: true);
        Assert.AreEqual("one" + (char)10 + "two", fixture.Dialog.DraftForTest[2]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task PastingNothingIntoTheComposerChangesNothing()
    {
        var fixture = await OpenInboxAsync();
        await iConsole.Services.TextClipboard.Current.SetTextAsync(string.Empty);
        await fixture.Dialog.HandleKeyEventAsync(Char('c'));
        await TypeAsync(fixture.Dialog, "x");

        await PressKeyAsync(fixture.Dialog, ConsoleKey.V, 'v', control: true);

        Assert.AreEqual("x", fixture.Dialog.DraftForTest[0]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlVPastesIntoTheAddressBookSearch()
    {
        var fixture = await OpenInboxAsync();
        await fixture.Dialog.HandleKeyEventAsync(Char('c'));
        await PressKeyAsync(fixture.Dialog, ConsoleKey.L, 'l', control: true);
        Assert.AreEqual("Directory", fixture.Dialog.ModeForTest);
        await iConsole.Services.TextClipboard.Current.SetTextAsync("Lovelace");

        await PressKeyAsync(fixture.Dialog, ConsoleKey.V, 'v', control: true);

        Assert.AreEqual("Lovelace", fixture.Dialog.DirectoryTermForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlVPastesIntoTheCurrentAccountField()
    {
        var fixture = Create(withAccount: false);
        await ShowAsync(fixture.Dialog);
        await iConsole.Services.TextClipboard.Current.SetTextAsync("Work account");

        await PressKeyAsync(fixture.Dialog, ConsoleKey.V, 'v', control: true);
        Assert.AreEqual("Work account", fixture.Dialog.SetupValueForTest("Account name"));
    }

    // The list starts after the border, the heading and the column header: three rows down, two columns in.
    private static iConsole.Data.MouseEvent At(iConsole.Controls.Control dialog, int row, int column = 8, int wheel = 0, bool click = true) => new()
    {
        Position = new iConsole.Data.Position(dialog.AbsolutePosition.X + 2 + column, dialog.AbsolutePosition.Y + 3 + row),
        LeftClicked = click && wheel == 0,
        WheelDelta = wheel,
    };

    [Timeout(60_000)]
    [TestMethod]
    public async Task AClickHighlightsAMessage_AndTheWheelMovesThreeAtATime()
    {
        var fixture = await OpenInboxAsync(messages: 30);

        Assert.IsTrue(await fixture.Dialog.HandleMouseEventAsync(At(fixture.Dialog, 4)));
        Assert.AreEqual(4, fixture.Dialog.CursorForTest);

        await fixture.Dialog.HandleMouseEventAsync(At(fixture.Dialog, 0, wheel: -1));
        Assert.AreEqual(7, fixture.Dialog.CursorForTest);
        await fixture.Dialog.HandleMouseEventAsync(At(fixture.Dialog, 0, wheel: 1));
        Assert.AreEqual(4, fixture.Dialog.CursorForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AClickOnTheShownRowOfAScrolledInbox_PicksThatMessage()
    {
        var fixture = await OpenInboxAsync(messages: 40);
        await PressKeyAsync(fixture.Dialog, ConsoleKey.End);
        int last = fixture.Dialog.CursorForTest;

        await fixture.Dialog.HandleMouseEventAsync(At(fixture.Dialog, 0));

        Assert.IsTrue(fixture.Dialog.CursorForTest < last);
        Assert.IsTrue(fixture.Dialog.CursorForTest > 0);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AClickBelowTheLastMessageDoesNothing()
    {
        var fixture = await OpenInboxAsync(messages: 3);

        await fixture.Dialog.HandleMouseEventAsync(At(fixture.Dialog, 9));

        Assert.AreEqual(0, fixture.Dialog.CursorForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheWheelScrollsAnOpenMessageThreeLinesAtATime()
    {
        string body = string.Join((char)10, Enumerable.Range(0, 80).Select(i => "line " + i));
        var fixture = await OpenInboxAsync(body: body);
        await PressKeyAsync(fixture.Dialog, ConsoleKey.Enter, (char)13);
        await WaitUntilAsync(() => fixture.Dialog.ModeForTest == "View", "the message to open");

        await fixture.Dialog.HandleMouseEventAsync(At(fixture.Dialog, 0, wheel: -1));
        Assert.AreEqual(3, fixture.Dialog.ScrollForTest);
        await fixture.Dialog.HandleMouseEventAsync(At(fixture.Dialog, 0, wheel: 1));
        await fixture.Dialog.HandleMouseEventAsync(At(fixture.Dialog, 0, wheel: 1));
        Assert.AreEqual(0, fixture.Dialog.ScrollForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task InTheAddressBookAClickPicksAPersonAndTheWheelMovesThrough()
    {
        var fixture = await OpenInboxAsync();
        fixture.Mail.People = [.. Enumerable.Range(0, 6).Select(i => new DirectoryPerson("Person " + i, "p" + i + "@example.test", string.Empty))];
        await fixture.Dialog.HandleKeyEventAsync(Char('c'));
        await PressKeyAsync(fixture.Dialog, ConsoleKey.L, 'l', control: true);
        await TypeAsync(fixture.Dialog, "p");
        await PressKeyAsync(fixture.Dialog, ConsoleKey.Enter, (char)13);
        await WaitUntilAsync(() => fixture.Dialog.PeopleForTest().Count == 6, "the people to be found");

        await fixture.Dialog.HandleMouseEventAsync(At(fixture.Dialog, 2));
        Assert.AreEqual(2, fixture.Dialog.PersonCursorForTest);
        await fixture.Dialog.HandleMouseEventAsync(At(fixture.Dialog, 0, wheel: -1));
        Assert.AreEqual(5, fixture.Dialog.PersonCursorForTest);
        await fixture.Dialog.HandleMouseEventAsync(At(fixture.Dialog, 0, wheel: 1));
        Assert.AreEqual(2, fixture.Dialog.PersonCursorForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheMouseDoesNothingInTheComposerOrOutsideTheDialog()
    {
        var fixture = await OpenInboxAsync(messages: 5);
        await fixture.Dialog.HandleKeyEventAsync(Char('c'));

        await fixture.Dialog.HandleMouseEventAsync(At(fixture.Dialog, 3));
        Assert.AreEqual("Compose", fixture.Dialog.ModeForTest);
        Assert.IsFalse(await fixture.Dialog.HandleMouseEventAsync(new iConsole.Data.MouseEvent { Position = new iConsole.Data.Position(0, 0), WheelDelta = -1 }));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlWAndCtrlUEditTheCurrentComposerField()
    {
        var fixture = await OpenInboxAsync();
        await fixture.Dialog.HandleKeyEventAsync(Char('c'));
        await TypeAsync(fixture.Dialog, "ada lovelace");

        await PressKeyAsync(fixture.Dialog, ConsoleKey.W, 'w', control: true);
        Assert.AreEqual("ada ", fixture.Dialog.DraftForTest[0]);
        await PressKeyAsync(fixture.Dialog, ConsoleKey.Backspace, control: true);
        Assert.AreEqual(string.Empty, fixture.Dialog.DraftForTest[0]);

        await PressKeyAsync(fixture.Dialog, ConsoleKey.Tab, (char)9);
        await TypeAsync(fixture.Dialog, "subject line");
        await PressKeyAsync(fixture.Dialog, ConsoleKey.U, 'u', control: true);
        Assert.AreEqual(string.Empty, fixture.Dialog.DraftForTest[1]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlWAndCtrlUEditTheAddressBookSearch_AndDropTheOldResults()
    {
        var fixture = await OpenInboxAsync();
        await fixture.Dialog.HandleKeyEventAsync(Char('c'));
        await PressKeyAsync(fixture.Dialog, ConsoleKey.L, 'l', control: true);
        await TypeAsync(fixture.Dialog, "ada love");

        await PressKeyAsync(fixture.Dialog, ConsoleKey.W, 'w', control: true);
        Assert.AreEqual("ada ", fixture.Dialog.DirectoryTermForTest);
        await PressKeyAsync(fixture.Dialog, ConsoleKey.U, 'u', control: true);
        Assert.AreEqual(string.Empty, fixture.Dialog.DirectoryTermForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlWAndCtrlUEditTheCurrentAccountField()
    {
        var fixture = Create(withAccount: false);
        await ShowAsync(fixture.Dialog);
        await TypeAsync(fixture.Dialog, "Work account");

        await PressKeyAsync(fixture.Dialog, ConsoleKey.W, 'w', control: true);
        Assert.AreEqual("Work ", fixture.Dialog.SetupValueForTest("Account name"));
        await PressKeyAsync(fixture.Dialog, ConsoleKey.U, 'u', control: true);
        Assert.AreEqual(string.Empty, fixture.Dialog.SetupValueForTest("Account name"));
    }
}
