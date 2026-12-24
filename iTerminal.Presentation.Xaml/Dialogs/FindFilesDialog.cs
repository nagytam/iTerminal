using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.Services.Search;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Alt+F7: finds files by name and by what they contain. Enter in a field starts the search, whose hits stream into the list; Enter on a
/// hit shows it in the active panel, its folder with the cursor on it. Closing the dialog stops a running search that is not kept.
/// Ctrl+P keeps the search and shows it in a panel, Ctrl+S saves the fields, Ctrl+L opens the saved searches. Its layout is in
/// <c>FindFilesDialog.xaml</c>.
/// </summary>
public sealed partial class FindFilesDialog : FormXamlDialog
{
    private readonly Action<FileSearchHit> _goTo;

    public FindFilesDialog(IThemeService themeService, IServiceProvider services, string folder, Action<FileSearchHit> goTo, Action<string>? toPanel = null)
        : base(UiText.Get("Menu.FindFiles", "Find Files"), themeService)
    {
        _toPanel = toPanel;
        ViewModel = new FindFilesModel(services.GetRequiredService<IFileSearchService>(), folder);
        _goTo = goTo;
        _services = services;
        _saved = services.GetRequiredService<ISavedSearchService>();
        InitializeComponent(services, ViewModel);
    }

    public FindFilesModel ViewModel { get; }

    private readonly Action<string>? _toPanel;
    private readonly IServiceProvider _services;
    private readonly ISavedSearchService _saved;

    public override async Task<bool> HandleKeyEventAsync(iConsole.Data.KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == iConsole.Data.KeyPressType.Down && keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.P && _toPanel is not null && ViewModel.Keep() is { } id)
            {
                // Kept before closing: the panel shows the search as it runs, so closing must not stop it.
                Close();
                _toPanel(id);
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.S)
            {
                await ShowDialogAsync(new PromptDialog(ThemeService, _services, UiText.Get("Dialog.SaveSearch", "Save search"),
                    new PromptModel(UiText.Get("Field.Name", "Name"), string.Empty), name => ViewModel.Save(_saved, name)));
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.L)
            {
                await ShowDialogAsync(new SavedSearchesDialog(ThemeService, _services, new SavedSearchesModel(_saved), ViewModel.Load));
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.X)
            {
                ViewModel.Stop();
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.95;

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", UiText.Get("DialogHint.SearchOrShowResult", "Search, or show the chosen result in the panel when the list has focus"));
        yield return ("Up/Down", UiText.Get("DialogHint.ChooseResult", "Choose a result"));
        yield return ("Ctrl+Home/End", UiText.Get("DialogHint.JumpFirstLastResult", "Jump to the first or last result"));
        yield return ("Ctrl+P", UiText.Get("DialogHint.SendResultsToPanel", "Send the results to a panel"));
        yield return ("Ctrl+X", UiText.Get("DialogHint.CancelSearch", "Cancel the search"));
        yield return ("Ctrl+S", UiText.Get("DialogHint.SaveSearch", "Save the search under a name"));
        yield return ("Ctrl+L", UiText.Get("DialogHint.SavedSearches", "Load or delete a saved search"));
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        Show();
    }

    /// <summary>The empty list's words, the header band and the hints follow the search.</summary>
    private void Show()
    {
        var colors = ThemeService.CurrentColorScheme;
        HitList.EmptyText = ViewModel.Empty;
        StatusLine.ForegroundColor = ViewModel.IsError ? colors.Error : ViewModel.IsRunning ? iConsole.Display.Color.Yellow : colors.Foreground;
        HeaderLine.ForegroundColor = HitList.IsFocused ? colors.SelectedFocusedForeground : colors.Foreground;
        HeaderLine.BackgroundColor = HitList.IsFocused ? colors.SelectedFocusedBackground : colors.ButtonBackground;
        HintLine.Text = iConsole.Helper.StringHelper.FitHints(ViewModel.Footer, (int)HintLine.ViewSize.Width);
    }

    /// <summary>Enter: on a result, goes to it and closes; in a field, starts the search and moves to the results.</summary>
    public override bool Accept()
    {
        if (HitList.IsFocused && ViewModel.CurrentHit is { } row)
        {
            _goTo(row.Hit);
            return true;
        }
        if (ViewModel.Start())
        {
            HitList.SetFocus();
            StateHasChanged();
        }
        return false;
    }

    public override void OnIdle()
    {
        base.OnIdle();
        ViewModel.OnIdle();
        Show();
    }

    public override void Close()
    {
        ViewModel.StopUnkept();
        base.Close();
    }
}
