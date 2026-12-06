using iConsole.Data;
using iTerminal.Application.AI;
using iTerminal.Presentation.Dialogs;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Dialogs.Test;

[TestClass]
public class AiManagerDialogTest
{
    /// <summary>A source that answers with the status and models it is given, and records each load and unload.</summary>
    private sealed class FakeSource(AiModelSourceStatus status, params AiLocalModel[] models) : IAiModelSource
    {
        public string Name => "Ollama";

        public string Address => "http://localhost:11434";

        public List<string> Loads { get; } = [];

        public List<string> Unloads { get; } = [];

        public Task<AiModelSourceStatus> GetStatusAsync(CancellationToken cancellationToken) => Task.FromResult(status);

        public Task<IReadOnlyList<AiLocalModel>> ListModelsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AiLocalModel>>(models);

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

    private static async Task<AiManagerDialog> OpenAsync(params IAiModelSource[] sources)
    {
        var dialog = new AiManagerDialog(sources, TestTheme());
        await ShowAsync(dialog);
        await WaitUntilAsync(() =>
        {
            dialog.OnIdle();
            return dialog.SelectedSource is not null;
        }, "the model sources to arrive");
        return dialog;
    }

    private static Task<bool> Press(AiManagerDialog dialog, char keyChar, ConsoleKey key) =>
        dialog.HandleKeyEventAsync(new KeyEvent(keyChar, key, false, false, false));

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShowsTheModelsOfTheHighlightedSource()
    {
        var source = new FakeSource(new AiModelSourceStatus(true, "0.5.4"), Llama);
        var dialog = await OpenAsync(source);

        await WaitUntilAsync(() =>
        {
            dialog.OnIdle();
            return dialog.SelectedModel is not null;
        }, "the models to arrive");

        Assert.AreEqual("Ollama", dialog.SelectedSource!.Source.Name);
        Assert.AreEqual(Llama, dialog.SelectedModel);
    }

    // Reverted (L does nothing): no load reaches the source and this fails.
    [Timeout(60_000)]
    [TestMethod]
    public async Task LoadKeyLoadsTheHighlightedModel()
    {
        var source = new FakeSource(new AiModelSourceStatus(true, "0.5.4"), new AiLocalModel("qwen3.5:0.8b", 1000, false));
        var dialog = await OpenAsync(source);
        await WaitUntilAsync(() =>
        {
            dialog.OnIdle();
            return dialog.SelectedModel is not null;
        }, "the models to arrive");

        await Press(dialog, 'l', ConsoleKey.L);
        await dialog.PendingOperation;
        dialog.OnIdle(); // the outcome is shown on the next idle pass, on the UI thread

        CollectionAssert.AreEqual(new[] { "qwen3.5:0.8b" }, source.Loads);
        Assert.AreEqual(0, source.Unloads.Count);
        StringAssert.Contains(dialog.Status, "qwen3.5:0.8b is loaded.");
    }

    // Reverted (U loads): the model is loaded instead of unloaded and this fails.
    [Timeout(60_000)]
    [TestMethod]
    public async Task UnloadKeyUnloadsTheHighlightedModel()
    {
        var source = new FakeSource(new AiModelSourceStatus(true, "0.5.4"), Llama);
        var dialog = await OpenAsync(source);
        await WaitUntilAsync(() =>
        {
            dialog.OnIdle();
            return dialog.SelectedModel is not null;
        }, "the models to arrive");

        await Press(dialog, 'u', ConsoleKey.U);
        await dialog.PendingOperation;

        CollectionAssert.AreEqual(new[] { "llama3.2:latest" }, source.Unloads);
        Assert.AreEqual(0, source.Loads.Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ASourceThatDoesNotAnswerIsShownAsNotRunning()
    {
        var source = new FakeSource(new AiModelSourceStatus(false, null));
        var dialog = await OpenAsync(source);

        await WaitUntilAsync(() =>
        {
            dialog.OnIdle();
            return dialog.SelectedSource!.Status is not null;
        }, "the status to arrive");

        Assert.IsFalse(dialog.SelectedSource!.Status!.Reachable);
        Assert.IsNull(dialog.SelectedModel);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task LoadWithNoModelSelectedSaysSo()
    {
        var dialog = await OpenAsync(new FakeSource(new AiModelSourceStatus(false, null)));

        await Press(dialog, 'l', ConsoleKey.L);

        Assert.AreEqual("No model is selected.", dialog.Status);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void FormatSizeUsesMegabytesBelowAGigabyte()
    {
        Assert.AreEqual("512 MB", AiManagerDialog.FormatSize(512L * 1024 * 1024));
        Assert.AreEqual("2.0 GB", AiManagerDialog.FormatSize(2L * 1024 * 1024 * 1024));
    }
}
