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

        public iTerminal.Application.AI.AiProvider Provider => canManage ? iTerminal.Application.AI.AiProvider.Ollama : iTerminal.Application.AI.AiProvider.OpenAI;

        public bool CanManageModels => canManage;

        public List<string> Loads { get; } = [];

        public List<string> Unloads { get; } = [];

        public List<string> Deletes { get; } = [];

        public List<string> Pulls { get; } = [];

        public IReadOnlyList<string> SuggestedModels { get; init; } = [];

        public Task<AiModelSourceStatus> GetStatusAsync(CancellationToken cancellationToken) => Task.FromResult(new AiModelSourceStatus(true, "0.5.0"));

        public Task<IReadOnlyList<AiLocalModel>> ListModelsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AiLocalModel>>(models);

        public Task PullModelAsync(string model, IProgress<string>? progress, CancellationToken cancellationToken)
        {
            Pulls.Add(model);
            return Task.CompletedTask;
        }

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
        // A model that is not loaded is loaded by L, and one that is loaded is unloaded by U.
        var cold = new FakeSource("Ollama", true, new AiLocalModel("llama3.2:latest", 0, false));
        var coldDialog = await OpenAsync(new FakeAiModelSelection(), cold);
        await Press(coldDialog, 'L', ConsoleKey.L);
        await SettleAsync(coldDialog);
        CollectionAssert.AreEqual(new[] { "llama3.2:latest" }, cold.Loads);

        var warm = new FakeSource("Ollama", true, Llama);
        var warmDialog = await OpenAsync(new FakeAiModelSelection(), warm);
        await Press(warmDialog, 'U', ConsoleKey.U);
        await SettleAsync(warmDialog);
        CollectionAssert.AreEqual(new[] { "llama3.2:latest" }, warm.Unloads);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ASuggestedModelIsListedAsNotDownloadedAndDownloadedWithD()
    {
        var local = new FakeSource("Ollama", true, Llama) { SuggestedModels = ["gemma3"] };
        var dialog = await OpenAsync(new FakeAiModelSelection(), local);

        Assert.AreEqual(2, dialog.ModelsForTest.Count);
        AiModelDialog.ModelEntry gemma = dialog.ModelsForTest[1];
        Assert.AreEqual("gemma3", gemma.Name);
        Assert.IsFalse(gemma.Installed);

        dialog.HighlightForTest("gemma3");
        dialog.OnIdle();
        await Press(dialog, 'd', ConsoleKey.D);
        await SettleAsync(dialog);

        CollectionAssert.AreEqual(new[] { "gemma3" }, local.Pulls);
        StringAssert.Contains(dialog.Status, "gemma3 is downloaded.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ButtonsFollowTheHighlightedRowAndItsSource()
    {
        var local = new FakeSource("Ollama", true, Llama) { SuggestedModels = ["gemma3"] };
        var dialog = await OpenAsync(new FakeAiModelSelection(), local);

        // The active, loaded model: it can be unloaded and deleted, not loaded again or activated again.
        Assert.IsFalse(dialog.IsEnabledForTest(AiModelDialog.DialogAction.Activate));
        Assert.IsFalse(dialog.IsEnabledForTest(AiModelDialog.DialogAction.Load));
        Assert.IsTrue(dialog.IsEnabledForTest(AiModelDialog.DialogAction.Unload));
        Assert.IsTrue(dialog.IsEnabledForTest(AiModelDialog.DialogAction.Delete));
        Assert.IsTrue(dialog.IsEnabledForTest(AiModelDialog.DialogAction.Download));

        // A suggested model that is not downloaded: it can only be downloaded.
        dialog.HighlightForTest("gemma3");
        dialog.OnIdle();
        Assert.IsFalse(dialog.IsEnabledForTest(AiModelDialog.DialogAction.Activate));
        Assert.IsFalse(dialog.IsEnabledForTest(AiModelDialog.DialogAction.Load));
        Assert.IsFalse(dialog.IsEnabledForTest(AiModelDialog.DialogAction.Unload));
        Assert.IsFalse(dialog.IsEnabledForTest(AiModelDialog.DialogAction.Delete));
        Assert.IsTrue(dialog.IsEnabledForTest(AiModelDialog.DialogAction.Download));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ARemoteSourceEnablesOnlyActivate()
    {
        var remote = new FakeSource("Lab", canManage: false, new AiLocalModel("mistral", 0, false));
        var dialog = await OpenAsync(new FakeAiModelSelection(), remote);

        Assert.IsTrue(dialog.IsEnabledForTest(AiModelDialog.DialogAction.Activate));
        Assert.IsFalse(dialog.IsEnabledForTest(AiModelDialog.DialogAction.Download));
        Assert.IsFalse(dialog.IsEnabledForTest(AiModelDialog.DialogAction.Delete));
        Assert.IsFalse(dialog.IsEnabledForTest(AiModelDialog.DialogAction.Load));
        Assert.IsFalse(dialog.IsEnabledForTest(AiModelDialog.DialogAction.Unload));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task LoadOfAnAlreadyLoadedModelDoesNothing()
    {
        var local = new FakeSource("Ollama", true, Llama);
        var dialog = await OpenAsync(new FakeAiModelSelection(), local);

        await Press(dialog, 'L', ConsoleKey.L);

        Assert.IsEmpty(local.Loads);
        StringAssert.Contains(dialog.Status, "already loaded");
    }

    [TestMethod]
    public void FormatSizeUsesMegabytesThenGigabytes()
    {
        Assert.AreEqual("512 MB", AiModelDialog.FormatSize(512L * 1024 * 1024));
        Assert.AreEqual("2.0 GB", AiModelDialog.FormatSize(2L * 1024 * 1024 * 1024));
    }
}
