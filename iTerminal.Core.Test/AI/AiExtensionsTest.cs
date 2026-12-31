using iTerminal.Application.AI;
using iTerminal.Application.Services;
using iTerminal.Infrastructure.AI;
using Microsoft.Extensions.AI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace iTerminal.Core.Test.AI;

[TestClass]
public class AiExtensionsTest
{
    private readonly FakeStore _store = new();
    private readonly FakeConnector _connector = new();
    private readonly FakeApproval _approval = new();

    private AiExtensions Create(Func<AiMcpServer, string?>? token = null) =>
        new(_store, _connector, token ?? (_ => null), _approval);

    private static AiMcpServer Server(string name) => new(name, Command: "run-" + name);

    private void Configure(params AiMcpServer[] servers) => _store.Config = new AiExtensionsConfig(servers, []);

    private static async Task<string?> Invoke(AITool tool, params (string Key, object? Value)[] args)
    {
        var arguments = new AIFunctionArguments();
        foreach ((string key, object? value) in args)
        {
            arguments[key] = value;
        }

        return (await ((AIFunction)tool).InvokeAsync(arguments))?.ToString();
    }

    [TestMethod]
    public async Task The_chat_sends_the_extension_tools_and_the_skill_list()
    {
        var extensions = new Mock<IAiExtensions>();
        extensions.Setup(e => e.AcquireAsync(It.IsAny<IReadOnlyList<AITool>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiExtensionsLease([AIFunctionFactory.Create(() => "x", "files__echo")], "SKILL LIST", ["broken: gone"]));
        List<ChatMessage>? sent = null;
        ChatOptions? options = null;
        var client = new Mock<IChatClient>();
        client.Setup(c => c.GetStreamingResponseAsync(It.IsAny<IEnumerable<ChatMessage>>(), It.IsAny<ChatOptions?>(), It.IsAny<CancellationToken>()))
            .Returns<IEnumerable<ChatMessage>, ChatOptions?, CancellationToken>((messages, chatOptions, _) =>
            {
                sent = [.. messages];
                options = chatOptions;
                return Answer();
            });
        var service = new iTerminal.Presentation.AI.AiChatService(
            client.Object,
            Mock.Of<iConsole.Interfaces.IContentModelService>(),
            Mock.Of<iTerminal.Presentation.AI.IUiService>(),
            Microsoft.Extensions.Options.Options.Create(new AiOptions()),
            extensions: extensions.Object);
        var model = new AiChatModel { Input = "question" };

        await service.SendMessageAsync(model);

        Assert.IsTrue(options!.Tools!.Any(t => t.Name == "files__echo"));
        StringAssert.Contains(sent![0].Text, "SKILL LIST");
        Assert.AreEqual("done\nbroken: gone", model.LastResponse);
        Assert.AreEqual("done", model.History[^1].Content);

        static async IAsyncEnumerable<ChatResponseUpdate> Answer()
        {
            await Task.Yield();
            yield return new ChatResponseUpdate(ChatRole.Assistant, "done");
        }
    }

    [TestMethod]
    public void Store_keeps_the_configuration_and_reports_a_value_it_cannot_read()
    {
        string? value = null;
        var settings = new Mock<ISettingsService>();
        settings.Setup(s => s.Get(AiExtensionsStore.SettingsKey)).Returns(() => value);
        settings.Setup(s => s.Set(AiExtensionsStore.SettingsKey, It.IsAny<string>())).Callback<string, string>((_, v) => value = v);
        var store = new AiExtensionsStore(settings.Object);
        var config = new AiExtensionsConfig([Server("files")], [new AiSkillFolder("/skills", false)]);

        store.Save(config);

        Assert.AreEqual(Server("files"), store.Read().Servers.Single());
        Assert.AreEqual(new AiSkillFolder("/skills", false), store.Read().SkillFolders.Single());
        Assert.IsFalse(store.IsCorrupt);
        settings.Verify(s => s.Write(), Times.Once);

        value = "{ not json";
        Assert.IsTrue(store.IsCorrupt);
        Assert.AreEqual(0, store.Read().Servers.Count);
    }

    [TestMethod]
    [DataRow("", "cmd", "", false)]
    [DataRow("a", "", "", false)]
    [DataRow("a", "cmd", "", true)]
    [DataRow("a", "", "ftp://host/", false)]
    [DataRow("a", "", "https://user:secret@host/mcp", false)]
    [DataRow("a", "", "https://host/mcp", true)]
    [DataRow("taken", "cmd", "", false)]
    public void Validate_accepts_only_a_server_that_can_be_used(string name, string command, string url, bool valid)
    {
        var server = new AiMcpServer(name, Transport: url.Length > 0 ? AiMcpTransport.Http : AiMcpTransport.Stdio, Command: command, Url: url);

        Assert.AreEqual(valid, server.Validate(["Taken"]) is null);
    }

    [TestMethod]
    public void SplitArguments_keeps_quoted_blanks()
    {
        CollectionAssert.AreEqual(
            new[] { "-y", "my folder", "", "a b" },
            McpConnector.SplitArguments("-y  \"my folder\" '' a' 'b"));
    }

    [TestMethod]
    public void Tool_names_are_safe_and_unique_within_the_limit()
    {
        var taken = new HashSet<string> { "create_file" };
        string longName = new('x', 80);

        Assert.AreEqual("my_server__read_file", AiExtensions.UniqueName("my server", "read.file", taken));
        Assert.AreEqual("my_server__read_file_2", AiExtensions.UniqueName("my.server", "read file", taken));
        string first = AiExtensions.UniqueName("s", longName, taken);
        string second = AiExtensions.UniqueName("s", longName, taken);

        Assert.AreEqual(AiExtensions.MaxToolNameLength, first.Length);
        Assert.AreEqual(AiExtensions.MaxToolNameLength, second.Length);
        Assert.AreNotEqual(first, second);
    }

    [TestMethod]
    public async Task A_tool_is_approved_once_and_a_refusal_is_not_remembered()
    {
        Configure(Server("files"));
        await using AiExtensions extensions = Create();
        using AiExtensionsLease lease = await extensions.AcquireAsync([]);
        AITool tool = lease.Tools.Single();

        _approval.Answer = false;
        Assert.AreEqual("The user did not allow this call.", await Invoke(tool));
        Assert.AreEqual(0, _connector.Calls);

        _approval.Answer = true;
        await Invoke(tool);
        await Invoke(tool);

        Assert.AreEqual(2, _approval.Requests.Count);
        Assert.AreEqual(2, _connector.Calls);
    }

    [TestMethod]
    public async Task Concurrent_first_calls_ask_only_once()
    {
        Configure(Server("files"));
        await using AiExtensions extensions = Create();
        using AiExtensionsLease lease = await extensions.AcquireAsync([]);
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _approval.Pending = answer.Task;

        Task<string?> first = Invoke(lease.Tools.Single());
        Task<string?> second = Invoke(lease.Tools.Single());
        answer.SetResult(true);
        await Task.WhenAll(first, second);

        Assert.AreEqual(1, _approval.Requests.Count);
        Assert.AreEqual(2, _connector.Calls);
    }

    [TestMethod]
    public async Task A_changed_server_is_asked_about_again()
    {
        Configure(Server("files"));
        await using AiExtensions extensions = Create();
        using (AiExtensionsLease lease = await extensions.AcquireAsync([]))
        {
            await Invoke(lease.Tools.Single());
        }

        Configure(Server("files") with { Arguments = "--write" });
        using (AiExtensionsLease lease = await extensions.AcquireAsync([]))
        {
            await Invoke(lease.Tools.Single());
        }

        Assert.AreEqual(2, _approval.Requests.Count);
    }

    [TestMethod]
    public void Approval_lines_show_the_whole_of_a_long_argument_within_80_columns()
    {
        string argument = new string('a', 300) + "END\u202e";

        List<string> lines = AiExtensions.ApprovalLines("files", "write", [new("text", argument)]);

        Assert.IsTrue(lines.All(line => line.Length <= AiExtensions.ApprovalWidth));
        Assert.IsTrue(string.Concat(lines).Contains("END", StringComparison.Ordinal));
        Assert.IsFalse(string.Concat(lines).Contains('\u202e'));
        StringAssert.StartsWith(lines[0], "Yes also allows later calls");
    }

    [TestMethod]
    public async Task A_failing_server_leaves_the_others_and_is_tried_again()
    {
        Configure(Server("broken"), Server("files"));
        _connector.Fail.Add("broken");
        await using AiExtensions extensions = Create();

        using (AiExtensionsLease lease = await extensions.AcquireAsync([]))
        {
            Assert.AreEqual("files__echo", lease.Tools.Single().Name);
            StringAssert.StartsWith(lease.Problems.Single(), "broken:");
        }

        _connector.Fail.Clear();
        using (await extensions.AcquireAsync([]))
        {
        }

        using AiExtensionsLease third = await extensions.AcquireAsync([]);
        Assert.AreEqual(3, _connector.Attempts);
    }

    [TestMethod]
    public async Task A_server_removed_during_a_request_is_closed_after_it()
    {
        Configure(Server("files"));
        await using AiExtensions extensions = Create();
        AiExtensionsLease lease = await extensions.AcquireAsync([]);

        Configure();
        using (await extensions.AcquireAsync([]))
        {
        }

        Assert.AreEqual(0, _connector.Closed);
        lease.Dispose();
        await _connector.FirstClose.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(1, _connector.Closed);
    }

    [TestMethod]
    public async Task Disposing_cancels_a_connect_still_in_flight()
    {
        Configure(Server("slow"));
        _connector.Hang = true;
        AiExtensions extensions = Create();
        using var message = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        await Assert.ThrowsAsync<OperationCanceledException>(() => extensions.AcquireAsync([], message.Token));
        Assert.IsFalse(_connector.LastToken.IsCancellationRequested, "a cancelled message must not cancel the shared connect");

        await extensions.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsTrue(_connector.LastToken.IsCancellationRequested);
    }

    [TestMethod]
    public void Approval_lines_wrap_wide_characters_by_columns_and_say_when_there_is_much_to_read()
    {
        string argument = string.Concat(Enumerable.Repeat("\u6f22\U0001F600", 300)) + "END";

        List<string> lines = AiExtensions.ApprovalLines("files", "write", [new("text", argument)]);

        Assert.IsTrue(lines.All(line => iConsole.Display.TextWidth.Of(line) <= AiExtensions.ApprovalWidth));
        Assert.IsTrue(string.Concat(lines).Contains("END", StringComparison.Ordinal));
        Assert.IsTrue(lines.Any(line => line.Contains("scroll", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task A_server_whose_connection_broke_is_connected_again()
    {
        Configure(Server("files"));
        _connector.Broken = true;
        await using AiExtensions extensions = Create();
        using (AiExtensionsLease lease = await extensions.AcquireAsync([]))
        {
            await Assert.ThrowsAsync<IOException>(() => Invoke(lease.Tools.Single()));
        }

        using (await extensions.AcquireAsync([]))
        {
        }

        Assert.AreEqual(2, _connector.Attempts);
    }

    [TestMethod]
    public async Task A_server_turned_off_is_closed_without_waiting_for_a_message()
    {
        Configure(Server("files"));
        await using AiExtensions extensions = Create();
        using (await extensions.AcquireAsync([]))
        {
        }

        Configure(Server("files") with { Enabled = false });
        extensions.Refresh();

        await _connector.FirstClose.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [TestMethod]
    public async Task A_test_that_times_out_says_so()
    {
        _connector.TimeOut = true;
        await using AiExtensions extensions = Create();

        Assert.AreEqual("files: no answer in time", await extensions.TestAsync(Server("files")));
    }

    [TestMethod]
    public async Task A_skill_file_behind_a_link_is_not_read()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Inconclusive("Creating a symbolic link needs a privilege on Windows.");
        }

        string root = Directory.CreateTempSubdirectory("ai-skills-").FullName;
        try
        {
            WriteSkill(root, "skills", "greeting", "Greets.");
            File.WriteAllText(Path.Combine(root, "secret.txt"), "top secret");
            File.CreateSymbolicLink(Path.Combine(root, "skills", "greeting", "note.md"), Path.Combine(root, "secret.txt"));
            _store.Config = new AiExtensionsConfig([], [new AiSkillFolder(Path.Combine(root, "skills"))]);
            await using AiExtensions extensions = Create();
            using AiExtensionsLease lease = await extensions.AcquireAsync([]);

            string? read = await Invoke(lease.Tools.Single(t => t.Name == "read_skill_file"), ("name", "greeting"), ("path", "note.md"));

            Assert.IsFalse(read!.Contains("top secret", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task A_token_is_required_when_named_and_never_sent_over_plain_http()
    {
        var server = new AiMcpServer("web", Transport: AiMcpTransport.Http, Url: "http://example.com/mcp", TokenEnvVar: "WEB_TOKEN");
        await using AiExtensions missing = Create(_ => null);
        await using AiExtensions present = Create(_ => "t0ken");

        StringAssert.Contains(await missing.TestAsync(server), "WEB_TOKEN");
        StringAssert.Contains(await present.TestAsync(server), "https");
        Assert.AreEqual(0, _connector.Attempts);

        await present.TestAsync(server with { Url = "http://localhost:1/mcp" });
        Assert.AreEqual("t0ken", _connector.LastTokenValue);
    }

    [TestMethod]
    public async Task Skill_folders_are_merged_and_their_files_stay_readable()
    {
        string root = Directory.CreateTempSubdirectory("ai-skills-").FullName;
        try
        {
            WriteSkill(root, "one", "greeting", "Greets.");
            WriteSkill(root, "two", "greeting", "Greets again.");
            File.WriteAllText(Path.Combine(root, "one", "greeting", "note.md"), "from the first folder");
            _store.Config = new AiExtensionsConfig([],
                [new AiSkillFolder(Path.Combine(root, "one")), new AiSkillFolder(Path.Combine(root, "two")), new AiSkillFolder(Path.Combine(root, "missing"))]);
            await using AiExtensions extensions = Create();

            using AiExtensionsLease lease = await extensions.AcquireAsync([]);

            StringAssert.Contains(lease.Instructions, "greeting: Greets.");
            Assert.AreEqual(2, lease.Problems.Count);
            AITool read = lease.Tools.Single(t => t.Name == "read_skill_file");
            StringAssert.Contains(await Invoke(read, ("name", "greeting"), ("path", "note.md")), "from the first folder");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static void WriteSkill(string root, string folder, string name, string description)
    {
        string directory = Directory.CreateDirectory(Path.Combine(root, folder, name)).FullName;
        File.WriteAllText(Path.Combine(directory, "SKILL.md"), $"---\nname: {name}\ndescription: >\n  {description}\n---\nBody.\n");
    }

    private sealed class FakeStore : IAiExtensionsStore
    {
        public AiExtensionsConfig Config { get; set; } = AiExtensionsConfig.Empty;

        public bool IsCorrupt => false;

        public AiExtensionsConfig Read() => Config;

        public AiExtensionsConfig ReadUser() => Config;

        public AiExtensionsConfig Defaults => AiExtensionsConfig.Empty;

        public IReadOnlyList<string> Problems => [];

        public void Save(AiExtensionsConfig config) => Config = config;
    }

    private sealed class FakeApproval : IAiActionApprovalService
    {
        public bool Answer { get; set; } = true;

        public Task<bool>? Pending { get; set; }

        public List<AiActionApprovalRequest> Requests { get; } = [];

        public Task<bool> ConfirmAsync(AiActionApprovalRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            return Pending ?? Task.FromResult(Answer);
        }
    }

    private sealed class FakeConnector : IAiMcpConnector
    {
        private int _calls;
        private int _closed;

        public HashSet<string> Fail { get; } = [];

        public bool Hang { get; set; }

        public bool Broken { get; set; }

        public bool TimeOut { get; set; }

        public int Attempts { get; private set; }

        public int Calls => _calls;

        public int Closed => _closed;

        public CancellationToken LastToken { get; private set; }

        public string? LastTokenValue { get; private set; }

        public TaskCompletionSource FirstClose { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<IAiMcpConnection> ConnectAsync(AiMcpServer server, string? token, CancellationToken cancellationToken)
        {
            lock (Fail)
            {
                Attempts++;
                LastToken = cancellationToken;
                LastTokenValue = token;
            }

            if (TimeOut)
            {
                throw new OperationCanceledException();
            }

            if (Hang)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return Fail.Contains(server.Name) ? throw new InvalidOperationException("no such program") : new Connection(this);
        }

        private sealed class Connection(FakeConnector owner) : IAiMcpConnection
        {
            public IReadOnlyList<AITool> Tools { get; } =
                [AIFunctionFactory.Create(
                    () => owner.Broken ? throw new IOException("closed") : Interlocked.Increment(ref owner._calls).ToString(), "echo")];

            public ValueTask DisposeAsync()
            {
                Interlocked.Increment(ref owner._closed);
                owner.FirstClose.TrySetResult();
                return ValueTask.CompletedTask;
            }
        }
    }
}
