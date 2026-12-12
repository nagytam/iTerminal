using iConsole.Controls;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Localization;
using iConsole.Services;

namespace iTerminal.Application.DevelopmentStudio.Dialogs;

/// <summary>
/// File > Open solution: a file picker that lists the folders and the <c>.sln</c> and <c>.slnx</c> files, starting in the folder
/// given. Enter on a solution chooses it, and <see cref="Chosen"/> holds its path when the dialog closes; Esc closes without one.
/// </summary>
public class OpenSolutionDialog : Dialog
{
    private readonly FilePicker _picker;

    public OpenSolutionDialog(IFilePickerSource source, string startFolder, IThemeService themeService)
        : base(UiText.Get("DevelopmentStudio.OpenSolution", "Open solution"), themeService)
    {
        _picker = new FilePicker(new StartFolderSource(source, startFolder), themeService)
        {
            Filter = "*.sln;*.slnx",
        };
        _picker.PathChosen += (_, path) =>
        {
            Chosen = path;
            Close();
        };
        AddControl(_picker);
    }

    /// <summary>The solution the user chose, or null when the dialog closed without one.</summary>
    public string? Chosen { get; private set; }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Up / Down", UiText.Get("Hint.MoveCursor", "Move the cursor"));
        yield return ("Enter", UiText.Get("DevelopmentStudio.HintOpenSolutionChoose", "Open the folder, or open the solution under the cursor"));
        yield return ("Backspace", UiText.Get("Hint.GoUpFolder", "Go up one folder"));
        yield return ("Esc", UiText.Get("Hint.CloseWithoutMoving", "Close without moving"));
    }

    public override void OnInitializeLayout()
    {
        if (Parent != null)
        {
            CenterInParent(new Size(64, 18));
        }

        _picker.Position = new Position(1, 1);
        _picker.ViewSize = new Size(Math.Max(0, ViewSize.Width - 2), Math.Max(0, ViewSize.Height - 2));
        base.OnInitializeLayout();
    }

    /// <summary>Starts the picker in one folder, and reads the folders the same way as the source; only the start folder differs.</summary>
    private sealed class StartFolderSource(IFilePickerSource inner, string startFolder) : IFilePickerSource
    {
        public string DefaultFolder { get; } = Directory.Exists(startFolder) ? startFolder : inner.DefaultFolder;

        public Task<IReadOnlyList<FilePickerEntry>> ListAsync(string folder, CancellationToken cancellationToken) =>
            inner.ListAsync(folder, cancellationToken);

        public string? ParentOf(string folder) => inner.ParentOf(folder);

        public string Combine(string folder, string name) => inner.Combine(folder, name);
    }
}
