using iTerminal.Application.AI;
using iTerminal.Application.Services;
using iTerminal.Infrastructure.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace iTerminal.Core.Test.AI;

[TestClass]
public class AiAgentsTest
{
    private readonly FakeSettings _settings = new();
    private readonly FakeConnector _connector = new();
    private readonly FakeApproval _approval = new();
    private readonly FakeModel _model = new();

    private (AiExtensions Extensions, AiExtensionsStore Store) Create(AiExtensionsFile? file = null)
    {
        var store = new AiExtensionsStore(_settings.Object, file);
        IChatClient client = new ChatClientBuilder(_model).UseFunctionInvocation().Build();
        return (new AiExtensions(store, _connector, _ => null, _approval, () => client), store);
    }

    private static AiExtensionsFile File(params (string Key, string Value)[] values) => new(
        new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(v => v.Key, v => (string?)v.Value)).Build(),
        Path.Combine(Path.GetTempPath(), "app"));

    private static AITool Tool(string name, Func<string> run) => AIFunctionFactory.Create(run, name);

    private static async Task<string?> Invoke(IEnumerable<AITool> tools, string name, string task = "go") =>
        (await ((AIFunction)tools.Single(t => t.Name == name)).InvokeAsync(new AIFunctionArguments { ["task"] = task }))?.ToString();

    [TestMethod]
    public void The_file_gives_defaults_and_leaves_wrong_entries_out()
    {
        AiExtensionsFile file = File(
            ("AI:McpServers:0:Name", "files"), ("AI:McpServers:0:Command", "./serve"),
            ("AI:McpServers:1:Command", "nameless"),
            ("AI:McpServers:2:Name", "bad"), ("AI:McpServers:2:Command", "x"), ("AI:McpServers:2:Transport", "carrier-pigeon"),
            ("AI:SkillFolders:0", "skills"),
            ("AI:Agents:0:Name", "helper"), ("AI:Agents:0:Subagents", "reader, writer"),
            ("AI:DisabledTools:0", "quit_application"), ("AI:DisabledTools:1", "files/echo"));

        Assert.AreEqual("files", file.Config.Servers.Single().Name);
        Assert.AreEqual(Path.Combine(Path.GetTempPath(), "app", "serve"), file.Config.Servers[0].Command);
        Assert.AreEqual(Path.Combine(Path.GetTempPath(), "app", "skills"), file.Config.SkillFolders.Single().Path);
        CollectionAssert.AreEqual(new[] { "reader", "writer" }, file.Config.Agents.Single().Subagents.ToArray());
        Assert.IsFalse(file.Config.IsToolEnabled("quit_application"));
        Assert.IsFalse(file.Config.IsToolEnabled(AiExtensionsConfig.McpTool("files", "echo")));
        Assert.AreEqual(2, file.Problems.Count);
    }

    [TestMethod]
    public void The_stored_entries_lie_over_the_file_and_never_copy_it()
    {
        AiExtensionsFile file = File(("AI:McpServers:0:Name", "files"), ("AI:McpServers:0:Command", "from-file"));
        (_, AiExtensionsStore store) = Create(file);
        // What the previous version stored: no agents and no states.
        _settings.Value = """{"Servers":[{"Name":"mine","Command":"m"}],"SkillFolders":[]}""";

        Assert.IsFalse(store.IsCorrupt);
        store.Save(store.ReadUser() with { States = new Dictionary<string, bool> { [AiExtensionsConfig.ServerKey("files")] = false } });

        Assert.AreEqual("mine", store.ReadUser().Servers.Single().Name);
        AiMcpServer files = store.Read().Servers.Single(s => s.Name == "files");
        Assert.IsFalse(files.Enabled);
        Assert.AreEqual("from-file", files.Command);
    }

    [TestMethod]
    public void An_agent_file_is_read_with_a_colon_in_its_description()
    {
        AiAgentDefinition agent = AiAgentFiles.Parse(
            "---\nname: reviewer\ndescription: Reviews: code and docs\ntools: Read, Grep\nsubagents:\n  - reader\n  - writer\n---\nLook hard.\n", "file")!;

        Assert.AreEqual("reviewer", agent.Name);
        Assert.AreEqual("Reviews: code and docs", agent.Description);
        Assert.AreEqual("Look hard.", agent.Instructions);
        CollectionAssert.AreEqual(new[] { "reader", "writer" }, agent.Subagents.ToArray());
        Assert.IsNull(AiAgentFiles.Parse("# Read me\n", "README"));
    }

    [TestMethod]
    public async Task A_tool_turned_off_reaches_neither_the_model_nor_an_agent_but_is_still_listed()
    {
        (AiExtensions extensions, AiExtensionsStore store) = Create();
        store.Save(new AiExtensionsConfig([new AiMcpServer("files", Command: "x")], [])
        {
            Agents = [new AiAgentDefinition("helper")],
            States = new Dictionary<string, bool>
            {
                [AiExtensionsConfig.ToolKey("delete")] = false,
                [AiExtensionsConfig.ToolKey(AiExtensionsConfig.McpTool("files", "echo"))] = false,
            },
        });
        AITool[] builtIn = [Tool("delete", () => "gone"), Tool("look", () => "seen")];
        await using AiExtensions owned = extensions;

        using AiExtensionsLease lease = await extensions.AcquireAsync(builtIn);
        await Invoke(lease.Tools, "helper");
        AiToolList found = await extensions.DiscoverAsync(builtIn);

        CollectionAssert.AreEqual(new[] { "look", "helper" }, lease.Tools.Select(t => t.Name).ToArray());
        CollectionAssert.AreEqual(new[] { "look" }, _model.Requests.Single().Tools.ToArray());
        CollectionAssert.AreEqual(new[] { "delete", "look", "files__echo" }, found.Tools.Select(t => t.Name).ToArray());
        CollectionAssert.AreEqual(new[] { false, true, false }, found.Tools.Select(t => t.Enabled).ToArray());
    }

    [TestMethod]
    public async Task An_agent_reaches_its_subagents_and_no_further_and_runs_each_tool_once()
    {
        (AiExtensions extensions, AiExtensionsStore store) = Create();
        store.Save(AiExtensionsConfig.Empty with
        {
            Agents =
            [
                new AiAgentDefinition("lead", Instructions: "LEAD") { Subagents = ["worker", "lead", "off", "nobody"] },
                new AiAgentDefinition("worker", Instructions: "WORKER") { Subagents = ["lead"] },
                new AiAgentDefinition("off", Enabled: false),
                new AiAgentDefinition("look"),
            ],
        });
        int looked = 0;
        _model.Script["LEAD"] = "worker";
        _model.Script["WORKER"] = "look";
        await using AiExtensions owned = extensions;

        using AiExtensionsLease lease = await extensions.AcquireAsync([Tool("look", () => (++looked).ToString())]);
        await Invoke(lease.Tools, "lead");

        Assert.AreEqual(1, looked);
        CollectionAssert.AreEqual(new[] { "look", "lead", "worker" }, lease.Tools.Select(t => t.Name).ToArray());
        CollectionAssert.AreEqual(new[] { "look", "worker" }, _model.Requests[0].Tools.ToArray());
        CollectionAssert.AreEqual(new[] { "look" }, _model.Requests.First(r => r.Instructions.Contains("WORKER")).Tools.ToArray());
        // itself, one turned off, one unknown, and the agent called like a tool
        Assert.AreEqual(4, lease.Problems.Count);
    }

    [TestMethod]
    public async Task An_agent_asks_before_an_mcp_tool_and_agent_calls_are_limited_per_message()
    {
        (AiExtensions extensions, AiExtensionsStore store) = Create();
        store.Save(new AiExtensionsConfig([new AiMcpServer("files", Command: "x")], []) { Agents = [new AiAgentDefinition("helper", Instructions: "HELP")] });
        _model.Script["HELP"] = "files__echo";
        _approval.Answer = false;
        await using AiExtensions owned = extensions;
        using AiExtensionsLease lease = await extensions.AcquireAsync([]);

        await Invoke(lease.Tools, "helper");
        Assert.AreEqual(1, _approval.Requests.Count);
        Assert.AreEqual(0, _connector.Calls);

        for (int call = 1; call < AiAgents.MaxCalls; call++)
        {
            await Invoke(lease.Tools, "helper");
        }

        StringAssert.Contains(await Invoke(lease.Tools, "helper"), "limit");
    }

    [TestMethod]
    public async Task A_relative_server_is_not_started_by_the_test_either()
    {
        (AiExtensions extensions, _) = Create();
        await using AiExtensions owned = extensions;

        StringAssert.Contains(await extensions.TestAsync(new AiMcpServer("here", Command: "./run")), "full path");
        Assert.AreEqual(0, _connector.Attempts);
    }

    [TestMethod]
    public void A_bare_program_name_is_found_on_the_path_only()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Inconclusive("On Windows the library starts programs through cmd.");
        }

        string folder = Directory.CreateTempSubdirectory("ai-path-").FullName;
        try
        {
            string program = Path.Combine(folder, "serve");
            System.IO.File.WriteAllText(program, "#!/bin/sh\n");
            Assert.ThrowsExactly<InvalidOperationException>(() => McpConnector.FindProgram("serve", folder));
            System.IO.File.SetUnixFileMode(program, UnixFileMode.UserRead | UnixFileMode.UserExecute);

            Assert.AreEqual(program, McpConnector.FindProgram("serve", "relative" + Path.PathSeparator + folder));
            Assert.ThrowsExactly<InvalidOperationException>(() => McpConnector.FindProgram("serve", "."));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public async Task A_configured_agent_replaces_a_folders_without_a_warning_and_thoughts_are_not_passed_on()
    {
        string folder = Directory.CreateTempSubdirectory("ai-agents-").FullName;
        try
        {
            System.IO.File.WriteAllText(Path.Combine(folder, "a.md"), "---\nname: reviewer\n---\nOne.\n");
            System.IO.File.WriteAllText(Path.Combine(folder, "b.md"), "---\nname: thinker\n---\nTwo.\n");
            (AiExtensions extensions, AiExtensionsStore store) = Create();
            store.Save(AiExtensionsConfig.Empty with { AgentFolders = [new AiAgentFolder(folder)], Agents = [new AiAgentDefinition("reviewer", Enabled: false)] });
            _model.Answer = "<think>hmm</think>\nfine";
            await using AiExtensions owned = extensions;
            using AiExtensionsLease lease = await extensions.AcquireAsync([]);

            Assert.AreEqual("thinker", lease.Tools.Single().Name);
            Assert.AreEqual(0, lease.Problems.Count);
            Assert.AreEqual("fine", await Invoke(lease.Tools, "thinker"));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public async Task A_relative_path_that_was_stored_is_not_used()
    {
        (AiExtensions extensions, AiExtensionsStore store) = Create();
        store.Save(new AiExtensionsConfig([new AiMcpServer("here", Command: "./run")], [new AiSkillFolder("skills")])
        {
            AgentFolders = [new AiAgentFolder("agents")],
        });
        await using AiExtensions owned = extensions;

        using AiExtensionsLease lease = await extensions.AcquireAsync([]);

        Assert.AreEqual(3, lease.Problems.Count);
        Assert.AreEqual(0, _connector.Attempts);
    }

    private sealed class FakeSettings
    {
        private readonly Mock<ISettingsService> _mock = new();

        public FakeSettings()
        {
            _mock.Setup(s => s.Get(AiExtensionsStore.SettingsKey)).Returns(() => Value);
            _mock.Setup(s => s.Set(AiExtensionsStore.SettingsKey, It.IsAny<string>())).Callback<string, string>((_, value) => Value = value);
        }

        public string? Value { get; set; }

        public ISettingsService Object => _mock.Object;
    }

    /// <summary>A model that, on the first turn of an agent, calls the tool its script names for those instructions.</summary>
    private sealed class FakeModel : IChatClient
    {
        public Dictionary<string, string> Script { get; } = [];

        public string Answer { get; set; } = "done";

        public List<(string Instructions, List<string> Tools)> Requests { get; } = [];

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            List<ChatMessage> sent = [.. messages];
            string instructions = sent[0].Text;
            bool answered = sent.Any(m => m.Contents.OfType<FunctionResultContent>().Any());
            if (!answered)
            {
                Requests.Add((instructions, [.. (options?.Tools ?? []).Select(t => t.Name)]));
                foreach ((string marker, string tool) in Script)
                {
                    if (instructions.EndsWith(marker, StringComparison.Ordinal))
                    {
                        var arguments = new Dictionary<string, object?> { ["task"] = "go" };
                        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, [new FunctionCallContent(Guid.NewGuid().ToString("N"), tool, arguments)])));
                    }
                }
            }

            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, Answer)));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }

    private sealed class FakeApproval : IAiActionApprovalService
    {
        public bool Answer { get; set; } = true;

        public List<AiActionApprovalRequest> Requests { get; } = [];

        public Task<bool> ConfirmAsync(AiActionApprovalRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            return Task.FromResult(Answer);
        }
    }

    private sealed class FakeConnector : IAiMcpConnector
    {
        public int Attempts { get; private set; }

        public int Calls { get; private set; }

        public Task<IAiMcpConnection> ConnectAsync(AiMcpServer server, string? token, CancellationToken cancellationToken)
        {
            Attempts++;
            return Task.FromResult<IAiMcpConnection>(new Connection(this));
        }

        private sealed class Connection(FakeConnector owner) : IAiMcpConnection
        {
            public IReadOnlyList<AITool> Tools { get; } = [AIFunctionFactory.Create(() => (++owner.Calls).ToString(), "echo")];

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
