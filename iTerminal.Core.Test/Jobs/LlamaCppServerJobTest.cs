using iTerminal.Application.AI;
using iTerminal.Core.Test.AI;
using iTerminal.Presentation.AI;
using iTerminal.Presentation.Jobs;
using Moq;

namespace iTerminal.Core.Test.Jobs;

[TestClass]
public class LlamaCppServerJobTest
{
    private sealed class FixedSelection(AiModelChoice choice) : IAiModelSelection
    {
        public AiModelChoice Active => choice;

        public AiOptions EffectiveOptions => new();

        public void Activate(AiModelChoice choice)
        {
        }
    }

    private static readonly AiModelChoice LlamaChoice = new("llama.cpp", AiProvider.OpenAI, "http://127.0.0.1:9931/v1/", "tiny", string.Empty);
    private static readonly AiModelChoice OllamaChoice = new("Ollama", AiProvider.Ollama, "http://localhost:11434/v1/", "qwen3", string.Empty);

    private static LlamaCppServerJob NewJob(FakeLlamaCppServer server, AiModelChoice choice, FakeLlamaCppRuntime runtime) =>
        new(server, new FixedSelection(choice), [runtime], new Mock<IAiChatService>().Object, new AiChatModel(), Serilog.Core.Logger.None);

    [TestMethod]
    [Timeout(5000)]
    public async Task DoesNothingForAServerThatIsNotThisComputer()
    {
        var server = new FakeLlamaCppServer { IsLocal = false };

        await NewJob(server, LlamaChoice, new FakeLlamaCppRuntime("/models") { Binary = "/opt/llama/llama-server" })
            .ExecuteAsync(CancellationToken.None);

        CollectionAssert.DoesNotContain(server.Calls, "ensure:/opt/llama/llama-server");
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task StartsTheRouterWhenALlamaCppModelIsActive()
    {
        using var cancel = new CancellationTokenSource();
        var server = new FakeLlamaCppServer { Models = null };
        var job = NewJob(server, LlamaChoice, new FakeLlamaCppRuntime("/models") { Binary = "/opt/llama/llama-server" });

        // The start is the observed event: the job is then cancelled, so its loop ends at the next wait.
        Task run = job.ExecuteAsync(cancel.Token);
        await WaitUntilAsync(() => server.Calls.Contains("ensure:/opt/llama/llama-server"));
        cancel.Cancel();
        await run;

        CollectionAssert.Contains(server.Calls, "ensure:/opt/llama/llama-server");
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task StopsTheRouterItStartedWhenAnotherModelIsActive()
    {
        using var cancel = new CancellationTokenSource();
        var server = new FakeLlamaCppServer { Models = [], StartedByUs = true };
        var job = NewJob(server, OllamaChoice, new FakeLlamaCppRuntime("/models") { Binary = "/opt/llama/llama-server" });

        Task run = job.ExecuteAsync(cancel.Token);
        await WaitUntilAsync(() => server.Calls.Contains("stop"));
        cancel.Cancel();
        await run;

        CollectionAssert.DoesNotContain(server.Calls, "ensure:/opt/llama/llama-server");
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task DoesNotStopARouterThatAnOperationIsUsing()
    {
        using var cancel = new CancellationTokenSource();
        var server = new FakeLlamaCppServer { Models = [], StartedByUs = true };
        using IDisposable hold = server.Use();
        var job = NewJob(server, OllamaChoice, new FakeLlamaCppRuntime("/models") { Binary = "/opt/llama/llama-server" });

        Task run = job.ExecuteAsync(cancel.Token);
        await Task.Delay(300);

        // Before shutdown the router is left alone; shutdown itself stops it, as it always does.
        CollectionAssert.DoesNotContain(server.Calls, "stop", "A load, a download or a delete in the dialog holds the server.");
        cancel.Cancel();
        await run;
        CollectionAssert.Contains(server.Calls, "stop");
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow + TimeSpan.FromSeconds(4);
        while (!condition() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(20);
        }
    }
}
