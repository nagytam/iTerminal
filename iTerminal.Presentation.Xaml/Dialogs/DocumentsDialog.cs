using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Alt+F3: the document manager. Its layout is in <c>DocumentsDialog.xaml</c>.</summary>
public sealed partial class DocumentsDialog : XamlDialog
{
    private readonly Action<string> _show;

    public DocumentsDialog(IThemeService themeService, IServiceProvider services, DocumentsModel model, Action<string> show)
        : base("Documents", themeService)
    {
        ViewModel = model;
        _show = show;
        InitializeComponent(services, ViewModel);
    }

    public DocumentsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => QueryBox;

    /// <summary>95 percent of the screen, centred, as the original opens.</summary>
    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.95;

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        // The original's hints, in its order and wording.
        yield return ("Type", iConsole.Localization.UiText.Get("DialogHint.SearchDocuments", "Search the documents"));
        yield return ("Up/Down", iConsole.Localization.UiText.Get("DialogHint.ChooseResult", "Choose a result"));
        yield return ("Enter", iConsole.Localization.UiText.Get("DialogHint.ShowDocumentInPanel", "Show the document in the panel"));
        yield return ("Esc", iConsole.Localization.UiText.Get("DialogHint.ClearSearchThenClose", "Clear the search, then close"));
        yield return ("Ctrl+R", iConsole.Localization.UiText.Get("DialogHint.ScanDocumentsAgain", "Scan the documents again"));
        yield return ("Ctrl+X", iConsole.Localization.UiText.Get("DialogHint.CancelScan", "Cancel the scan"));
        yield return ("Ctrl+T", iConsole.Localization.UiText.Get("DialogHint.ShowHidePreview", "Show or hide the preview"));
        yield return ("Shift+Alt+F6", ViewModel.IsSemantic
            ? iConsole.Localization.UiText.Get("DialogHint.SearchByWords", "Search by words instead of meaning")
            : iConsole.Localization.UiText.Get("DialogHint.SearchByMeaning", "Search by meaning instead of words"));
    }

    public override void OnIdle()
    {
        ViewModel.PreviewWidth = (int)PreviewView.ViewSize.Width;
        ViewModel.Tick();
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Dispose();
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down)
        {
            // The arrows choose a result while the search box has the focus, as the original's do; once the focus is in the list or the preview they
            // move there, and the preview scrolls.
            var inSearch = QueryBox.IsFocused;
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Escape when ViewModel.Query.Length > 0:
                    ViewModel.Clear();
                    return true;
                case ConsoleKey.Enter when ViewModel.Current is { } row:
                    Close();
                    _show(row.Entry.Path);
                    return true;
                case ConsoleKey.UpArrow when inSearch:
                    ViewModel.Move(-1);
                    return true;
                case ConsoleKey.DownArrow when inSearch:
                    ViewModel.Move(1);
                    return true;
                case ConsoleKey.PageUp when inSearch:
                    ViewModel.Move(-10);
                    return true;
                case ConsoleKey.PageDown when inSearch:
                    ViewModel.Move(10);
                    return true;
                case ConsoleKey.R when keyEvent.Control:
                    ViewModel.Scan();
                    return true;
                case ConsoleKey.X when keyEvent.Control:
                    ViewModel.StopScan();
                    return true;
                case ConsoleKey.T when keyEvent.Control:
                    ViewModel.TogglePreview();
                    return true;
                case ConsoleKey.F6 when keyEvent.Shift && keyEvent.Alt:
                    ViewModel.ToggleSemantic();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
