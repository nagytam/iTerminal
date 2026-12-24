using iConsole.Helper;
using iConsole.Localization;
using iTerminal.Application.Services.Search;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Screens;

/// <summary>The File menu's saved searches and kept search results.</summary>
public sealed partial class MainScreen
{
    private IFileSearchService? _search;
    private ISavedSearchService? _savedSearches;
    private volatile bool _searchMenusChanged;
    private const int MaxEntryWidth = 48;

    /// <summary>The submenus are filled now and again, on the UI thread's idle pass, after a search is saved, removed or kept.</summary>
    private void AttachSearchMenus()
    {
        _search = Services.GetService<IFileSearchService>();
        _savedSearches = Services.GetService<ISavedSearchService>();
        if (_search is not null)
        {
            _search.KeptChanged += (_, _) => _searchMenusChanged = true;
        }
        // The "(none)" entry is not localized by the menu, so it is built again in the new language.
        if (Services.GetService<ILocalizer>() is { } localizer)
        {
            localizer.LanguageChanged += (_, _) => _searchMenusChanged = true;
        }
        if (_savedSearches is not null)
        {
            _savedSearches.Changed += (_, _) => _searchMenusChanged = true;
        }
        FillSearchMenus();
    }

    private void FillSearchMenus()
    {
        Fill(SavedSearchesMenu, (_savedSearches?.All ?? []).Select(saved =>
            (saved.Name, (Action)(() => RunSavedSearch(saved)))));
        Fill(SearchResultsMenu, (_search?.Kept ?? []).Select((run, index) =>
            ($"{index + 1}: {Describe(run.Query)}", (Action)(() => OpenSearchResults(ActiveSide, run.Id)))));
    }

    private void Fill(iConsole.Controls.MenuItem menu, IEnumerable<(string Text, Action Run)> entries)
    {
        menu.Items.Clear();
        foreach ((string label, Action run) in entries)
        {
            // A long name or path would push the submenu across the whole screen.
            string text = label.Shrink(MaxEntryWidth) ?? label;
            menu.Items.Add(new iConsole.Controls.MenuItem(text, new SearchMenuCommand(text, run), [], ThemeService) { IsLocalizable = false });
        }
        if (menu.Items.Count == 0)
        {
            menu.Items.Add(new iConsole.Controls.MenuItem(UiText.Get("Menu.None", "(none)"), null, [], ThemeService) { IsLocalizable = false });
        }
    }

    private static string Describe(FileSearchQuery query)
    {
        string what = query.NamePatterns.Length > 0 ? query.NamePatterns : "*";
        string containing = query.SearchesContent ? $" \"{query.ContainingText}\"" : string.Empty;
        return $"{what}{containing} in {query.StartFolder}";
    }

    /// <summary>Runs a saved search and shows it, kept, in the active panel.</summary>
    private void RunSavedSearch(SavedSearch saved)
    {
        if (_search is null)
        {
            return;
        }
        if (!SearchCriteria.TryBuild(saved, out var query, out var error))
        {
            ViewModel.Status = $"{saved.Name}: {error}";
            return;
        }
        PanelSide side = ActiveSide;
        _ = _search.StartAsync(query!);
        string id = _search.Latest!.Id;
        _search.Keep(id);
        OpenSearchResults(side, id);
    }

    /// <summary>Shows a kept search in the panel on that side.</summary>
    public void OpenSearchResults(PanelSide side, string id) =>
        ViewModel.OpenUrl(side, new iConsole.Data.Url(iConsole.Data.Container.SEARCH_RESULTS + id + "/"));

    private sealed class SearchMenuCommand(string title, Action run) : iConsole.Commands.Command
    {
        public override string Title => title;

        public override Task ExecuteAsync(object? args)
        {
            run();
            return Task.CompletedTask;
        }
    }
}
