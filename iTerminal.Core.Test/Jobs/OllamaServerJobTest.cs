using iTerminal.Application.AI;
using iTerminal.Application.Services.BackgroundStart;
using iTerminal.Core.Jobs;
using iTerminal.Application.Services;
using iTerminal.Infrastructure.AI;
using iTerminal.Core.Test.Services.BackgroundStart;
using iTerminal.Presentation.Jobs;
using Moq;

namespace iTerminal.Core.Test.Jobs;

[TestClass]
public class OllamaServerJobTest
{
    /// <summary>An Ollama platform that is local and installed, whose reachability the test sets.</summary>
    private sealed class FakeOllama : IOllamaAiServer
    {
        public string Name => LocalAiSources.Ollama;

        public string Address => "http://localhost:11434";

        public string BaseUrl => "http://localhost:11434/v1/";

        public bool IsSupported => true;

        public bool IsLocal => true;

        public bool Reachable { get; set; }

        public int Starts { get; private set; }

        public Task<bool> IsInstalledAsync(CancellationToken cancellationToken) => Task.FromResult(true);

        public Task<bool> IsReachableAsync(CancellationToken cancellationToken) => Task.FromResult(Reachable);

        public Task InstallAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StartAsync(string? model, CancellationToken cancellationToken)
        {
            Starts++;
            Reachable = true;
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private static AiModelSelection Selection() =>
        new(new AiOptions { Provider = AiProvider.Ollama }, Mock.Of<ISettingsService>(), new SwitchableChatClient(Mock.Of<Microsoft.Extensions.AI.IChatClient>()), _ => Mock.Of<Microsoft.Extensions.AI.IChatClient>());

    [TestMethod]
    [Timeout(5000)]
    public async Task ChecksTheAiBar_WhenTheServerBecomesReachable()
    {
        // A server that answers already means nothing is started, and the bar is checked once the job sees it.
        var server = new FakeOllama { Reachable = true };
        var chat = new Mock<IAiChatService>();
        chat.Setup(c => c.CheckAvailabilityAsync(It.IsAny<AiChatModel>())).Returns(Task.CompletedTask);
        var job = new OllamaServerJob(server, chat.Object, new AiChatModel(), Selection(), Serilog.Core.Logger.None, TestBackgroundStart.Configured(BackgroundStartMode.Immediately));
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        await job.ExecuteAsync(cancellation.Token);

        chat.Verify(c => c.CheckAvailabilityAsync(It.IsAny<AiChatModel>()), Times.Once);
        Assert.AreEqual(0, server.Starts);
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task StartsAnInstalledServerThatIsNotRunning()
    {
        var server = new FakeOllama { Reachable = false };
        var chat = new Mock<IAiChatService>();
        chat.Setup(c => c.CheckAvailabilityAsync(It.IsAny<AiChatModel>())).Returns(Task.CompletedTask);
        var job = new OllamaServerJob(server, chat.Object, new AiChatModel(), Selection(), Serilog.Core.Logger.None, TestBackgroundStart.Configured(BackgroundStartMode.Immediately));
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        await job.ExecuteAsync(cancellation.Token);

        Assert.AreEqual(1, server.Starts);
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task DoesNotCheckTheServerUntilTheAiBarAsks_WhenOnDemand()
    {
        var server = new FakeOllama { Reachable = true };
        var chat = new Mock<IAiChatService>();
        chat.Setup(c => c.CheckAvailabilityAsync(It.IsAny<AiChatModel>())).Returns(Task.CompletedTask);
        var job = new OllamaServerJob(server, chat.Object, new AiChatModel(), Selection(), Serilog.Core.Logger.None, TestBackgroundStart.Configured(BackgroundStartMode.OnDemand));
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        await job.ExecuteAsync(cancellation.Token);

        chat.Verify(c => c.CheckAvailabilityAsync(It.IsAny<AiChatModel>()), Times.Never);
    }
}
