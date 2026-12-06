using iConsole.Data;
using iTerminal.Application.AI;
using iTerminal.Core.Test.Helper;
using iTerminal.Presentation.Dialogs;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Dialogs.Test;

[TestClass]
public class AiModelDialogTest
{
    /// <summary>A source that answers with the models it is given, and records each operation on them.</summary>
    private sealed class FakeSource(string name, bool canManage, params AiLocalModel[] models) : IAiModelSource
    {
        public string Name => name;

        public string Address => "http://localhost:11434";

        public string BaseUrl => "http://localhost:11434/v1/";

        public string ApiKeyEnvVar => string.Empty;

        public bool CanManageModels => canManage;

        public List<string> Loads { get; } = [];

        public List<string> Unloads { get; } = [];

        public List<string> Deletes { get; } = [];

        public Task<AiModelSourceStatus> GetStatusAsync(CancellationToken cancellationToken) => Task.FromResult(new AiModelSourceStatus(true, "0.5.0"));

        public Task<IReadOnlyList<AiLocalModel>> ListModelsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AiLocalModel>>(models);

        public Task PullModelAsync(string model, IProgress<string>? progress, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task DeleteModelAsync(string model, CancellationToken cancellationToken)
        {
            Deletes.Add(model);
            return Task.CompletedTask;
        }

        public Task LoadModelAsync(string model, CancellationToken cancellationToken)
        {
            Loads.Add(model);
            return Task.CompletedTask;
        }

        public Task UnloadModelAsync(string model, CancellationToken cancellationToken)
        {
            Unloads.Add(model);
            return Task.CompletedTask;
        }
    }

    private static readonly AiLocalModel Llama = new("llama3.2:latest", 2L * 1024 * 1024 * 1024, Loaded: true);

    private static async Task<AiModelDialog> OpenAsync(FakeAiModelSelection selection, params IAiModelSource[] sources)
    {
        var dialog = new AiModelDialog(new AiChatModel { IsAvailable = true, ModelInfo = "llama3.2:latest" }, selection, sources, null, TestTheme());
        await ShowAsync(dialog);
        await WaitUntilAsync(() =>
        {
            dialog.OnIdle();
            return dialog.SelectedModel is not null;
        }, "the models of the first source to arrive");
        return dialog;
    }

    private static Task<bool> Press(AiModelDialog dialog, char keyChar, ConsoleKey key) =>
        dialog.HandleKeyEventAsync(new KeyEvent(keyChar, key, false, false, false));

    /// <summary>Waits for the operation started last, then applies its outcome as the dialog's idle pass does.</summary>
    private static async Task SettleAsync(AiModelDialog dialog)
    {
        await dialog.PendingOperation;
        dialog.OnIdle();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task HeaderShowsTheActiveModelAndItsSource()
    {
        var dialog = await OpenAsync(new FakeAiModelSelection(), new FakeSource("Ollama", true, Llama));

        StringAssert.Contains(dialog.HeaderText, "llama3.2:latest");
        StringAssert.Contains(dialog.HeaderText, "Ollama");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterMakesTheHighlightedModelTheChatsModel()
    {
        var selection = new FakeAiModelSelection();
        var dialog = await OpenAsync(selection, new FakeSource("Ollama", true, new AiLocalModel("qwen3:8b", 0, false), Llama));

        await Press(dialog, '\r', ConsoleKey.Enter);
        await SettleAsync(dialog);

        Assert.AreEqual(1, selection.Activations.Count);
        AiModelChoice choice = selection.Activations[0];
        Assert.AreEqual("qwen3:8b", choice.ModelId);
        Assert.AreEqual("Ollama", choice.SourceName);
        Assert.AreEqual(AiProvider.Ollama, choice.Provider);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ARemoteSourceIsSelectedButItsModelsAreNotDeleted()
    {
        var remote = new FakeSource("Lab", canManage: false, new AiLocalModel("mistral", 0, false));
        var selection = new FakeAiModelSelection();
        var dialog = await OpenAsync(selection, remote);

        await Press(dialog, '\r', ConsoleKey.Enter);
        await SettleAsync(dialog);
        Assert.AreEqual(1, selection.Activations.Count);
        Assert.AreEqual(AiProvider.OpenAI, selection.Activations[0].Provider);

        await Press(dialog, '\0', ConsoleKey.Delete);
        await SettleAsync(dialog);
        Assert.IsEmpty(remote.Deletes);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task DeleteWaitsForAYes()
    {
        var local = new FakeSource("Ollama", true, Llama);
        var dialog = await OpenAsync(new FakeAiModelSelection(), local);

        await Press(dialog, '\0', ConsoleKey.Delete);
        StringAssert.Contains(dialog.Status, "y/n");
        await Press(dialog, 'n', ConsoleKey.N);
        dialog.OnIdle();
        Assert.IsEmpty(local.Deletes, "an answer other than y cancels the delete");

        await Press(dialog, '\0', ConsoleKey.Delete);
        await Press(dialog, 'y', ConsoleKey.Y);
        await SettleAsync(dialog);
        CollectionAssert.AreEqual(new[] { "llama3.2:latest" }, local.Deletes);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task LoadAndUnloadReachTheHighlightedModel()
    {
        var local = new FakeSource("Ollama", true, Llama);
        var dialog = await OpenAsync(new FakeAiModelSelection(), local);

        await Press(dialog, 'L', ConsoleKey.L);
        await SettleAsync(dialog);
        await Press(dialog, 'U', ConsoleKey.U);
        await SettleAsync(dialog);

        CollectionAssert.AreEqual(new[] { "llama3.2:latest" }, local.Loads);
        CollectionAssert.AreEqual(new[] { "llama3.2:latest" }, local.Unloads);
    }

    [TestMethod]
    public void FormatSizeUsesMegabytesThenGigabytes()
    {
        Assert.AreEqual("512 MB", AiModelDialog.FormatSize(512L * 1024 * 1024));
        Assert.AreEqual("2.0 GB", AiModelDialog.FormatSize(2L * 1024 * 1024 * 1024));
    }
}
