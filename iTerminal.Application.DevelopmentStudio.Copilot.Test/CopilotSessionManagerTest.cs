using iTerminal.Application.DevelopmentStudio.Copilot.Runtime;
using iTerminal.Application.DevelopmentStudio.Copilot.Settings;
using iTerminal.Application.DevelopmentStudio.Copilot.Sessions;
using iTerminal.Application.DevelopmentStudio.Copilot.Worktrees;

namespace iTerminal.Application.DevelopmentStudio.Copilot.Test;

[TestClass]
public class CopilotSessionManagerTest
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "Repo");

    private static (CopilotSessionManager Manager, FakeGit Git, FakeRuntime Runtime) Create(bool inRepository = true)
    {
        // The worktree service only looks for a repository in folders that exist, so the fake folder is created.
        Directory.CreateDirectory(Root);
        var git = new FakeGit { RepositoryRoot = inRepository ? Root : null };
        var runtime = new FakeRuntime();
        var settings = new MemorySettings();
        var worktrees = new GitWorktreeService(git);
        return (new CopilotSessionManager(runtime, worktrees, settings), git, runtime);
    }

    [TestMethod]
    public async Task ANewSessionCreatesItsOwnWorktreeAndWorksThere()
    {
        var (manager, git, runtime) = Create();

        CopilotChatSession session = await manager.NewSessionAsync(Root);

        Assert.IsTrue(session.IsWorktree);
        Assert.IsTrue(session.Branch!.StartsWith("copilot/chat-", StringComparison.Ordinal));
        Assert.AreEqual(session.WorkingDirectory, runtime.Starts[0].WorkingDirectory, "the agent starts in the worktree, not the repository");
        Assert.IsTrue(git.Commands.Any(command => command.StartsWith("worktree add -b copilot/chat-", StringComparison.Ordinal)));
        Assert.AreEqual(1, manager.Sessions.Count);
    }

    [TestMethod]
    public async Task ASessionOutsideARepositoryWorksInTheFolderItself()
    {
        var (manager, git, runtime) = Create(inRepository: false);

        CopilotChatSession session = await manager.NewSessionAsync(Root);

        Assert.IsFalse(session.IsWorktree);
        Assert.AreEqual(Root, session.WorkingDirectory);
        Assert.IsFalse(git.Commands.Any(command => command.StartsWith("worktree add", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task TheVersionMovesWhenSessionsOpenAndCloseAndTheWorktreeRemovalClosesItsSession()
    {
        var (manager, _, runtime) = Create();
        int before = manager.Version;

        CopilotChatSession session = await manager.NewSessionAsync(Root);
        Assert.IsTrue(manager.Version > before, "a session the chat starts is a change the explorer must see");
        int afterStart = manager.Version;

        await manager.WorktreeRemovedAsync(session.WorkingDirectory);

        Assert.IsTrue(session.IsClosed);
        Assert.IsTrue(runtime.Sessions[0].Disposed, "the runtime session ends with the chat session");
        Assert.IsTrue(manager.Version > afterStart);
        Assert.IsNull(manager.SessionAtWorktree(session.WorkingDirectory));
    }

    [TestMethod]
    public async Task OpeningAWorktreeThatHasASessionReturnsThatSession()
    {
        var (manager, _, runtime) = Create();
        CopilotChatSession session = await manager.NewSessionAsync(Root);
        var worktree = new GitWorktree(session.WorkingDirectory, session.Branch, string.Empty, false, false, false, false);

        CopilotChatSession again = await manager.OpenAtWorktreeAsync(worktree);

        Assert.AreSame(session, again);
        Assert.AreEqual(1, runtime.Starts.Count, "no second runtime session is started for the same worktree");
    }

    [TestMethod]
    public async Task AQuestionThatNeedsTheUserIsRefusedWithoutAnApprovalHandler()
    {
        var (manager, _, runtime) = Create();
        await manager.NewSessionAsync(Root);

        bool answer = await runtime.Starts[0].Approve(new CopilotApprovalRequest("write", "file.cs"), CancellationToken.None);

        Assert.IsFalse(answer, "with no dialog open nobody can answer, so the action is refused");
    }

    [TestMethod]
    public async Task TheApprovalHandlerAnswersTheAgentsQuestions()
    {
        var (manager, _, runtime) = Create();
        CopilotApprovalRequest? asked = null;
        manager.ApprovalHandler = (request, _) =>
        {
            asked = request;
            return Task.FromResult(true);
        };
        await manager.NewSessionAsync(Root);

        bool answer = await runtime.Starts[0].Approve(new CopilotApprovalRequest("shell", "dotnet test"), CancellationToken.None);

        Assert.IsTrue(answer);
        Assert.AreEqual("dotnet test", asked!.Summary);
    }

    [TestMethod]
    public async Task ATurnRecordsTheReplyAndAFailureIsWrittenAsAnErrorLine()
    {
        var (manager, _, runtime) = Create();
        CopilotChatSession session = await manager.NewSessionAsync(Root);

        bool sent = await session.SendAsync("hello");
        Assert.IsTrue(sent);
        CollectionAssert.AreEqual(
            new[] { CopilotRole.User, CopilotRole.Activity, CopilotRole.Assistant },
            session.Transcript.Select(message => message.Role).ToArray());
        Assert.AreEqual("echo: hello", session.Transcript[^1].Text);

        runtime.SendFailure = new InvalidOperationException("the CLI stopped");
        await session.SendAsync("again");
        Assert.AreEqual(CopilotRole.Error, session.Transcript[^1].Role);
        Assert.AreEqual("the CLI stopped", session.Transcript[^1].Text);
        Assert.IsFalse(session.IsBusy);
    }

    [TestMethod]
    public async Task ABlankPromptAndAPromptToAClosedSessionAreRefused()
    {
        var (manager, _, _) = Create();
        CopilotChatSession session = await manager.NewSessionAsync(Root);

        Assert.IsFalse(await session.SendAsync("   "));
        await manager.CloseAsync(session);
        Assert.IsFalse(await session.SendAsync("late"));
    }

    [TestMethod]
    public async Task ASkillSwitchIsKeptForTheNextSessionAndToldToTheOpenOnes()
    {
        var settings = new MemorySettings();
        var runtime = new FakeRuntime();
        var manager = new CopilotSessionManager(runtime, new GitWorktreeService(new FakeGit { RepositoryRoot = Root }), settings);
        CopilotChatSession session = await manager.NewSessionAsync(Root);

        await manager.SetSkillEnabledAsync("tidy", enabled: false);
        await manager.SetSkillEnabledAsync("Tidy", enabled: true);
        await manager.SetSkillEnabledAsync("docs", enabled: false);

        CollectionAssert.AreEqual(new[] { "docs" }, CopilotSettings.Read(settings).Disabled.ToArray(), "the names turned off are stored");
        Assert.AreEqual(3, runtime.Sessions[0].SkillChanges.Count, "the open session is told of each change");
        Assert.AreEqual(("tidy", false), runtime.Sessions[0].SkillChanges[0]);
        Assert.IsFalse(session.IsClosed);
    }

    [TestMethod]
    public async Task ANewSessionStartsWithTheDisabledSkillsAndTheDefaultAgentOfTheSettings()
    {
        var settings = new MemorySettings();
        CopilotSettings.WriteDisabledSkills(settings, ["docs"]);
        CopilotSettings.WriteDefaultAgent(settings, "reviewer");
        var git = new FakeGit { RepositoryRoot = null };
        var runtime = new FakeRuntime();
        var manager = new CopilotSessionManager(runtime, new GitWorktreeService(git), settings);

        await manager.NewSessionAsync(Root);

        CopilotOptions options = runtime.Starts[0].Options;
        CollectionAssert.AreEqual(new[] { "docs" }, options.Disabled.ToArray());
        Assert.AreEqual("reviewer", options.DefaultAgent);
    }

    [TestMethod]
    public async Task SelectingAnAgentIsNoticedInTheTranscriptAndListsTheSessionsAgents()
    {
        var (manager, _, runtime) = Create();
        CopilotChatSession session = await manager.NewSessionAsync(Root);

        IReadOnlyList<CopilotAgentInfo> agents = await session.ListAgentsAsync();
        await session.SelectAgentAsync("reviewer");
        await session.SelectAgentAsync(null);

        CollectionAssert.AreEqual(new[] { "reviewer", "explore" }, agents.Select(agent => agent.Name).ToArray(), "listed as the session reports them");
        CollectionAssert.AreEqual(new[] { "reviewer", string.Empty }, runtime.Sessions[0].SelectedAgents.ToArray());
        Assert.AreEqual("agent: default", session.Transcript[^1].Text);
    }

    [TestMethod]
    public async Task ATurnThatFailsIsReportedBySessionAndAWorkflowCanStopOnIt()
    {
        var (manager, _, runtime) = Create();
        CopilotChatSession session = await manager.NewSessionAsync(Root);
        runtime.Sessions[0].Turn = _ => false;

        bool sent = await session.SendAsync("build it");

        Assert.IsTrue(sent, "the turn was started");
        Assert.IsTrue(session.LastTurnFailed);
        Assert.AreEqual(CopilotRole.Error, session.Transcript[^1].Role);
    }
}
