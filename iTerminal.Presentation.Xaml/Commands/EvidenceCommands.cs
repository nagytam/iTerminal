using iConsole.Data;
using iConsole.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Evidence;
using iTerminal.Presentation.Xaml.Screens;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>The evidence notebook from the panels: which folder it is, adding the file under the cursor, and checking it.</summary>
public abstract class EvidenceCommand(MainScreen screen) : PanelCommand(screen)
{
    /// <summary>The setting the application's panels keep the notebook's folder in.</summary>
    private const string FolderKey = "EvidenceNotebook.Folder";

    protected IEvidenceNotebookService Notebook => Screen.Services.GetRequiredService<IEvidenceNotebookService>();

    private ISettingsService Settings => Screen.Services.GetRequiredService<ISettingsService>();

    /// <summary>Runs <paramref name="then"/> with the notebook open, asking for its folder first when it is not.</summary>
    protected async Task WithNotebookAsync(Func<Task> then, bool choose = false)
    {
        if (Notebook.IsOpen && !choose)
        {
            Begin(then, Title);
            return;
        }
        var model = new Models.PromptModel("Folder for the notebook", Notebook.FolderPath ?? Settings.Get(FolderKey) ?? string.Empty);
        await Screen.ShowDialogAsync(new Dialogs.PromptDialog(Theme, Screen.Services, "Evidence notebook", model, text => Begin(async () =>
        {
            var trimmed = text.Trim();
            if (trimmed.Length == 0)
            {
                return;
            }
            if (trimmed.StartsWith('~'))
            {
                trimmed = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), trimmed[1..].TrimStart('/', '\\'));
            }
            try
            {
                await Notebook.OpenAsync(Path.GetFullPath(trimmed));
            }
            catch (Exception exception) when (exception is InvalidDataException or ArgumentException or NotSupportedException)
            {
                throw new IOException(exception.Message, exception);
            }
            Settings.Set(FolderKey, Notebook.FolderPath!);
            Settings.Write();
            Screen.ViewModel.Status = $"Evidence notebook: {Notebook.FolderPath}";
            await then();
        }, Title)));
    }
}

/// <summary>Ctrl+Shift+Q: chooses and opens the notebook's folder.</summary>
public sealed class OpenEvidenceCommand(MainScreen screen) : EvidenceCommand(screen)
{
    public override string Title => "Evidence notebook";

    public override string Description => "Show the evidence notebook in the focused panel, choosing the folder it is kept in. Press again to go back.";

    public override Key? Key { get; init; } = new(ConsoleKey.Q, true, false, true);

    protected override Task OpenAsync() => WithNotebookAsync(() => Task.CompletedTask, choose: true);
}

/// <summary>Ctrl+Shift+Delete: a copy of the file under the cursor, with its hash, into the notebook.</summary>
public sealed class AddEvidenceCommand(MainScreen screen) : EvidenceCommand(screen)
{
    public override string Title => "Add evidence";

    public override string Description => "Add to the evidence notebook: files from the other panel, a note, a voice recording, clipboard text or a web address.";

    public override Key? Key { get; init; } = new(ConsoleKey.Delete, true, false, true);

    protected override bool WorksOnDrives => false;

    protected override Task OpenAsync()
    {
        if (ActiveOperableEntry() is not { IsFolder: false } entry)
        {
            Screen.ViewModel.Status = "Put the cursor on a file to add it as evidence.";
            return Task.CompletedTask;
        }
        var path = Path.Combine(Screen.ViewModel.FolderOf(Screen.ActiveSide), entry.Name);
        return WithNotebookAsync(async () =>
        {
            var record = await Notebook.AddFileAsync(Screen.ViewModel.Files, new Url(path), entry.Size, entry.Modified.ToUniversalTime());
            Screen.ViewModel.Relist($"Added {entry.Name} to the evidence notebook as {record.FileName}.");
        });
    }
}

/// <summary>Checks every item of the notebook against what was recorded about it.</summary>
public sealed class VerifyEvidenceCommand(MainScreen screen) : EvidenceCommand(screen)
{
    public override string Title => "Verify evidence notebook";

    public override string Description => "Check that every entry in the evidence notebook still matches its recorded SHA-256 and size.";

    protected override Task OpenAsync() => WithNotebookAsync(async () =>
    {
        var problems = await Notebook.VerifyAsync();
        Screen.ViewModel.Status = problems.Count == 0
            ? "The evidence notebook is intact."
            : $"{problems.Count} problem(s): {problems[0].FileName}: {problems[0].Message}";
    });
}
