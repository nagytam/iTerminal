using System.Threading;
using iConsole.Commands;
using iConsole.Controls.Editors;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Prompts;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services;
using iTerminal.Presentation.Xaml.Commands;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// The F4 editor: a file's text in an editable text view, saved with Ctrl+S, and its bytes in a hex view that F4 switches to. Unsaved text
/// is backed up while it changes, so a crash does not lose it. Its layout is in <c>EditorDialog.xaml</c>.
/// </summary>
public sealed partial class EditorDialog : XamlDialog
{
    private readonly IPromptService _prompts;
    private readonly EditorBackupStore? _backups;
    private readonly INotificationService? _notifications;
    private readonly int _line;
    private bool _discardConfirmed;
    private int _asking;

    /// <summary>True while the editor shows the file's bytes instead of its text (F4 toggles).</summary>
    private bool _hexMode;

    /// <summary>The hex view was edited since the text was last made from it, so leaving it reads the text from the bytes.</summary>
    private bool _hexChanged;

    /// <summary>The file was opened as bytes because the text editor does not take it: leaving the hex view is allowed only when the bytes read back as text.</summary>
    private readonly bool _openAsHex;

    /// <summary>The file's bytes as last saved or read, or null when they must be read again.</summary>
    private byte[]? _fileBytes;

    /// <summary>How often unsaved text is backed up while it changes.</summary>
    public static readonly TimeSpan BackupInterval = TimeSpan.FromSeconds(10);

    private long _lastBackupTick;
    private int _backupRunning;

    /// <summary>The text the last backup holds, so an idle editor does not write the same text again.</summary>
    private string[]? _lastBackedUp;

    /// <summary>
    /// The last backup write or removal started from the editor: nothing waits on it; it exists so a test can wait for the disk to settle.
    /// </summary>
    public Task PendingBackup { get; private set; } = Task.CompletedTask;

    public EditorDialog(IThemeService themeService, IServiceProvider services, string path, int line = 0, bool openAsHex = false)
        : base(path + "  Esc:close", themeService)
    {
        _line = line;
        _openAsHex = openAsHex;
        _prompts = services.GetRequiredService<IPromptService>();
        _backups = services.GetService<EditorBackupStore>();
        _notifications = services.GetService<INotificationService>();
        ViewModel = new EditorModel(services.GetRequiredService<IFileSystemService>(), path);
        Save = new SaveTextCommand(this);
        SaveShortcut = new SaveTextShortcutCommand(this);
        GoToLine = new GoToLineCommand(this);
        Services = services;
        InitializeComponent(services, ViewModel);
        Hex.Editable = true;
        Hex.ReadOnlyCheck = () => Text.IsReadOnly;
        Hex.Edited += OnHexEdited;
        Hex.IsVisible = false;
        Search = new OpenSearchCommand(this, services, Text);
        FindNext = new iConsole.Commands.FindNextCommand(Text.SearchModel, Text.ScrollableModel);
        FindPrevious = new iConsole.Commands.FindPreviousCommand(Text.SearchModel, Text.ScrollableModel);
        ReadOnlyToggle = new ToggleReadOnlyCommand(Text);
        Replace = new ReplaceTextCommand(this, services);
        ToggleHex = new EditorHexCommand(this);
    }

    /// <summary>
    /// The title: the path and the close hint, then " (*)" once the text is changed and the file's line ending,
    /// or "hex" in the hex view. A save or a read that fails puts its message in the place of the path.
    /// </summary>
    public override string Title
    {
        get => (ViewModel.Status.Length > 0 ? ViewModel.Status : ViewModel.FilePath) + "  Esc:close"
            + (Text is { IsDirty: true } ? " (*)" : string.Empty)
            + " [" + (_hexMode ? UiText.Get("Editor.HexTitle", "hex") : TextEditorControl.LineEndingName(ViewModel.LineEnding)) + "]";
        set => base.Title = value;
    }

    /// <summary>True while the editor shows the file's bytes (F4 toggles).</summary>
    public bool IsHexMode => _hexMode;

    public override void OnIdle()
    {
        MaybeBackup();
        ShowStatus();
        base.OnIdle();
    }

    /// <summary>
    /// The footer: the same buttons and position in both views, the position being the text's (the hex view does not
    /// move it). Ln n/lines and Col n/width: the column out of the longest line of the file, counted from 1.
    /// </summary>
    private void ShowStatus()
    {
        var lines = Text.TextModel.Lines;
        var width = lines.Count == 0 ? 0 : lines.Max(line => line.Length);
        // The key hints share the row with the position: its buttons, then the encoding and the position.
        // A button that does not fit is left out, the last first, so the position and the state stay on the row.
        var position = $"{TextEncodings.DisplayName(ViewModel.Encoding)}     Ln {Text.CursorLine}/{Text.TextModel.Lines.Count} Col {Text.CursorColumn}/{width}     {(Text.IsReadOnly ? "Read-only" : "Writable")}  {(Text.IsDirty ? "Changed" : "Unchanged")}";
        var buttons = new List<string> { "[F2-Save]", "[F3-FindNext]", "[F6-ReadOnly]", "[F7-Search]", "[Ctrl-R-Replace]" };
        FitButtons(buttons, position);
    }

    private void FitButtons(List<string> buttons, string position)
    {
        while (buttons.Count > 0 && string.Concat(buttons).Length + position.Length > InfoLine.ViewSize.Width && InfoLine.ViewSize.Width > 0)
        {
            buttons.RemoveAt(buttons.Count - 1);
        }
        InfoLine.Text = string.Concat(buttons) + position;
    }

    /// <summary>F7: asks for a text to find.</summary>
    public iConsole.Commands.ICommand Search { get; }

    /// <summary>F3: the next hit of the last search.</summary>
    public iConsole.Commands.ICommand FindNext { get; }

    /// <summary>Ctrl+F3: the previous hit of the last search.</summary>
    public iConsole.Commands.ICommand FindPrevious { get; }

    public EditorModel ViewModel { get; }

    /// <summary>Ctrl+S: writes the text back to the file.</summary>
    public ICommand Save { get; }

    /// <summary>F6: switches the editor between writable and read-only.</summary>
    public ICommand ReadOnlyToggle { get; }

    /// <summary>Ctrl+R: the replace dialog.</summary>
    public ICommand Replace { get; }

    /// <summary>Ctrl+S: the same save as F2.</summary>
    public ICommand SaveShortcut { get; }

    /// <summary>F4: switches between the text and the hex view.</summary>
    public ICommand ToggleHex { get; }

    /// <summary>The key hints, in the key bar.</summary>
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("F2", "Save");
        if (_hexMode)
        {
            yield return ("F4", UiText.Get("Editor.HintTextView", "Text view"));
            yield return ("Esc", "Close");
            yield break;
        }

        yield return ("F3", "Find next");
        yield return ("F6", "Read-only");
        yield return ("F7", "Search");
        yield return ("Ctrl+R", "Replace");
        yield return ("Ctrl+G", "Go to line");
        yield return ("F4", UiText.Get("Editor.HintHexView", "Hex view"));
        yield return ("Esc", "Close");
    }

    /// <summary>Ctrl+G: asks for a line number.</summary>
    public ICommand GoToLine { get; }

    /// <summary>The application's services, for the dialogs the editor opens.</summary>
    public IServiceProvider Services { get; }

    /// <summary>The lines of the text as they are now, for the save.</summary>
    public IReadOnlyList<string> CurrentLines() => Text.TextModel.Lines.AsArray();

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(Save);
        AddCommand(SaveShortcut);
        AddCommand(ReadOnlyToggle);
        AddCommand(Replace);
        AddCommand(GoToLine);
        AddCommand(Search);
        AddCommand(FindNext);
        AddCommand(FindPrevious);
        AddCommand(ToggleHex);
    }

    /// <summary>
    /// Writes the file: the text as lines in the text view, or the bytes as they are shown in the hex view. A save that works clears the
    /// changed mark and removes the backup, since the file is what the editor shows. False when the file could not be written.
    /// </summary>
    public async Task<bool> SaveAsync()
    {
        bool saved = _hexMode
            ? await ViewModel.SaveBytesAsync(Hex.Bytes)
            : await ViewModel.SaveAsync(CurrentLines());
        if (!saved)
        {
            ReportRefusal();
            return false;
        }

        // The hex edits stay: leaving the hex view still reads the text from the bytes. A text save leaves the bytes to be read again.
        _fileBytes = _hexMode ? (byte[])Hex.Bytes.Clone() : null;
        Text.IsDirty = false;
        DeleteBackup();
        StateHasChanged();
        return true;
    }

    /// <summary>Says why nothing was saved or switched: in the title, and in a notification, as a long title does not fit the screen.</summary>
    private void ReportRefusal()
    {
        _notifications?.Notify(ViewModel.Title, ViewModel.Status, NotificationSeverity.Error);
        StateHasChanged();
    }

    /// <summary>
    /// Esc and the close command come here. Unsaved text is kept until the user answers the question; only a yes closes the editor. A
    /// closed editor with nothing unsaved has nothing to back up, so its backup goes.
    /// </summary>
    public override void Close()
    {
        if (_discardConfirmed || !Text.IsDirty)
        {
            DeleteBackup();
            base.Close();
            return;
        }
        if (Interlocked.Exchange(ref _asking, 1) == 0)
        {
            _ = AskThenCloseAsync();
        }
    }

    private async Task AskThenCloseAsync()
    {
        try
        {
            var discard = await _prompts.ConfirmAsync(new ConfirmationPrompt("Discard unsaved changes?"));
            if (discard == true)
            {
                _discardConfirmed = true;
                DeleteBackup();
                base.Close();
            }
        }
        finally
        {
            Interlocked.Exchange(ref _asking, 0);
        }
    }

    public override async Task ShowAsync()
    {
        await base.ShowAsync();
        // ShowAsync makes every child visible; the hex view is on demand, and a file the text editor does not take opens in it.
        _hexMode = false;
        _hexChanged = false;
        Hex.ResetFocus();
        Hex.IsVisible = false;
        Text.IsVisible = true;
        Text.SetFocus();
        RelayoutRoot();
        if (_openAsHex)
        {
            await EnterHexAsync();
        }
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        // A binary is shown as bytes: its text is never read, and no backup is kept of it.
        if (_openAsHex)
        {
            return;
        }

        var lines = await ViewModel.LoadAsync();
        var list = new iConsole.Data.ConcurrentList<string>();
        list.ReplaceAll(lines);
        Text.TextModel.Lines = list;
        Text.Syntax = iConsole.Services.SyntaxHighlightingService.Default.FindByFile(ViewModel.FilePath);
        Text.TextModel.TriggerPropertyChanged();
        await RestoreBackupAsync();
        if (_line > 0)
        {
            Text.ShowLine(_line, 0);
        }
    }

    // ---- The hex view ----

    /// <summary>F4: shows the file's bytes, or the text again. Leaving the hex view can be refused; the title says why.</summary>
    public async Task ToggleHexModeAsync()
    {
        if (_hexMode)
        {
            await LeaveHexAsync();
        }
        else
        {
            await EnterHexAsync();
        }
    }

    /// <summary>
    /// Shows the file as bytes. Unsaved text is shown as the bytes it would be saved as; otherwise the bytes are the file's, so the hex view
    /// never shows a re-encoding of the text.
    /// </summary>
    private async Task EnterHexAsync()
    {
        // A file that cannot be read, or text that cannot be saved, has no bytes to show: the title says why.
        byte[]? bytes;
        if (Text.IsDirty)
        {
            bytes = ViewModel.TryGetBytes(CurrentLines(), out byte[] textBytes) ? textBytes : null;
        }
        else
        {
            bytes = _fileBytes ??= await ViewModel.ReadBytesAsync();
        }

        if (bytes is null)
        {
            ReportRefusal();
            return;
        }

        Hex.Load(bytes);
        _hexChanged = false;
        _hexMode = true;
        Text.ResetFocus();
        Text.IsVisible = false;
        Hex.IsVisible = true;
        RelayoutRoot();
        Hex.SetFocus();
        StateHasChanged();
    }

    /// <summary>
    /// Leaves the hex view for the text. Bytes that were edited, or that a binary is shown from, are read as text only when they read back
    /// unchanged in the file's encoding; otherwise the editor stays in the hex view and the title says why.
    /// </summary>
    private async Task<bool> LeaveHexAsync()
    {
        if (_hexChanged || _openAsHex)
        {
            if (!ViewModel.TryAdoptBytes(Hex.Bytes, out string[] lines))
            {
                ViewModel.Status = string.Format(UiText.Get("Editor.NotText", "Not text: the bytes do not read back unchanged in {0}, so the hex view stays."), ViewModel.Encoding.WebName);
                ReportRefusal();
                return false;
            }

            bool wasDirty = Text.IsDirty;
            ReplaceLines(lines);
            Text.IsDirty = wasDirty;
            _hexChanged = false;
        }

        _hexMode = false;
        Hex.ResetFocus();
        Hex.IsVisible = false;
        Text.IsVisible = true;
        RelayoutRoot();
        Text.SetFocus();
        StateHasChanged();
        return true;
    }

    /// <summary>A hex edit makes the file changed. The text is read again from these bytes when the hex view is left.</summary>
    private void OnHexEdited(object? sender, EventArgs e)
    {
        Text.IsDirty = true;
        _hexChanged = true;
        StateHasChanged();
    }

    private void ReplaceLines(IReadOnlyList<string> lines)
    {
        var list = new iConsole.Data.ConcurrentList<string>();
        list.ReplaceAll(lines);
        Text.TextModel.Lines = list;
        Text.TextModel.TriggerPropertyChanged();
    }

    /// <summary>
    /// The hex view and the text view are one stack slot: the one on screen takes the room, and the layout runs again when they swap.
    /// </summary>
    private void RelayoutRoot()
    {
        Root?.OnInitializeLayout();
    }

    // ---- Backups ----

    /// <summary>The address a backup is kept under: the file's full path. The editor only opens local files.</summary>
    private string? BackupKey => _backups is null ? null : Path.GetFullPath(ViewModel.FilePath);

    /// <summary>
    /// Backs up the unsaved text, on a worker thread, while it keeps changing: at most once per <see cref="BackupInterval"/>, and only when
    /// it differs from the last backup. Runs on the UI thread from <see cref="OnIdle"/>.
    /// </summary>
    private void MaybeBackup()
    {
        var store = _backups;
        // The text is backed up only when it is what the file would be saved as: not while bytes are shown or edited, or a binary.
        if (store is null || !Text.IsDirty || Text.IsReadOnly || _hexMode || _hexChanged || _openAsHex)
        {
            return;
        }

        var now = Environment.TickCount64;
        if (BackupKey is not { } key || now - _lastBackupTick < BackupInterval.TotalMilliseconds
            || Interlocked.CompareExchange(ref _backupRunning, 1, 0) != 0)
        {
            return;
        }

        _lastBackupTick = now;
        var lines = Text.TextModel.Lines.AsArray().ToArray();
        if (_lastBackedUp is not null && lines.SequenceEqual(_lastBackedUp, StringComparer.Ordinal))
        {
            Interlocked.Exchange(ref _backupRunning, 0);
            return;
        }

        _lastBackedUp = lines;
        var backup = new EditorBackup(DateTime.UtcNow, lines, ViewModel.LineEnding, ViewModel.Encoding.WebName);
        PendingBackup = Task.Run(() => store.Write(key, backup)).ContinueWith(task =>
        {
            // Observing the exception keeps a failed write from being left unobserved; the next change tries again.
            _ = task.Exception;
            Interlocked.Exchange(ref _backupRunning, 0);
        }, TaskScheduler.Default);
    }

    /// <summary>Removes the backup of this file: it was saved, or closed with nothing unsaved. It waits for a write that is under way.</summary>
    private void DeleteBackup()
    {
        var store = _backups;
        _lastBackedUp = null;
        if (store is null || BackupKey is not { } key)
        {
            return;
        }

        PendingBackup = PendingBackup.ContinueWith(_ => store.Delete(key), TaskScheduler.Default);
    }

    /// <summary>
    /// Puts back the unsaved text of a backup that is newer than the file on disk and differs from it, as unsaved edits. An older backup,
    /// or one that matches the file, is removed.
    /// </summary>
    private async Task RestoreBackupAsync()
    {
        var store = _backups;
        if (store is null || BackupKey is not { } key)
        {
            return;
        }

        var backup = await Task.Run(() => store.Read(key));
        if (backup is null)
        {
            return;
        }

        var sameAsFile = Text.TextModel.Lines.AsArray().SequenceEqual(backup.Lines, StringComparer.Ordinal);
        var info = new FileInfo(ViewModel.FilePath);
        if (!info.Exists || backup.SavedAtUtc <= info.LastWriteTimeUtc || sameAsFile)
        {
            DeleteBackup();
            return;
        }

        ReplaceLines(backup.Lines);
        ViewModel.LineEnding = backup.LineEnding;
        Text.IsDirty = true;
        _lastBackedUp = backup.Lines;
        StateHasChanged();
    }
}
