using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.Services.Search;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// The saved searches: Enter puts one into the Find Files fields, Delete removes it after a y. Its layout is in
/// <c>SavedSearchesDialog.xaml</c>.
/// </summary>
public sealed partial class SavedSearchesDialog : FormXamlDialog
{
    private readonly Action<SavedSearch> _load;
    private SavedSearch? _deleting;

    public SavedSearchesDialog(IThemeService themeService, IServiceProvider services, SavedSearchesModel model, Action<SavedSearch> load)
        : base(UiText.Get("Dialog.SavedSearches", "Saved searches"), themeService)
    {
        ViewModel = model;
        _load = load;
        InitializeComponent(services, ViewModel);
    }

    public SavedSearchesModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => SearchList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(76, Parent.ViewSize.Width), Math.Min(14, Parent.ViewSize.Height));

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down)
        {
            if (_deleting is { } search)
            {
                _deleting = null;
                if (keyEvent.ConsoleKey == ConsoleKey.Y)
                {
                    ViewModel.Remove(search);
                }
                Show();
                StateHasChanged();
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.Delete && ViewModel.Current is { } row)
            {
                _deleting = row.Search;
                Show();
                StateHasChanged();
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    public override bool Accept()
    {
        if (ViewModel.Current is { } row)
        {
            _load(row.Search);
        }
        return true;
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", UiText.Get("DialogHint.LoadSearch", "Put the search into the Find Files fields"));
        yield return ("Delete", UiText.Get("DialogHint.DeleteSearch", "Delete the saved search"));
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        Show();
    }

    private void Show()
    {
        SearchList.EmptyText = ViewModel.Empty;
        HintLine.Text = _deleting is { } search
            ? string.Format(UiText.Get("Msg.DeleteSavedSearch", "Delete the saved search {0}? (y/n)"), search.Name)
            : iConsole.Helper.StringHelper.FitHints(UiText.Get("Hint.SavedSearches", "Enter:load  Del:delete  Esc:close"), (int)HintLine.ViewSize.Width);
    }
}
