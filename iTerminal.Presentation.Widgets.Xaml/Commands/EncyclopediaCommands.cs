using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Widgets.Xaml.Dialogs;

namespace iTerminal.Presentation.Widgets.Xaml.Commands;

/// <summary>Enter in the term box: searches the chosen source. Declines Enter elsewhere, so the list's Enter reads the article.</summary>
public sealed class SearchTermCommand(EncyclopediaDialog dialog) : Command
{
    public override string Title => "Search";

    public override Key? Key { get; init; } = new(ConsoleKey.Enter, false, false, false);

    public override bool CanExecute() => base.CanExecute() && dialog.IsQueryFocused && !dialog.IsSourceOpen;

    public override Task ExecuteAsync(object? args)
    {
        dialog.ViewModel.StartSearch();
        return Task.CompletedTask;
    }
}

/// <summary>Enter on a result reads the whole article; F3 switches between the whole article and its introduction.</summary>
public sealed class ReadArticleCommand(EncyclopediaDialog dialog, Key? key, bool toggle) : Command
{
    public override string Title => toggle ? "Whole/introduction" : "Read";

    public override Key? Key { get; init; } = key;

    public override bool CanExecute() => base.CanExecute() && !dialog.IsSourceOpen;

    public override Task ExecuteAsync(object? args)
    {
        dialog.ViewModel.ReadWhole(toggle);
        return Task.CompletedTask;
    }
}

/// <summary>F2: the article in the system's browser.</summary>
public sealed class OpenArticlePageCommand(EncyclopediaDialog dialog) : Command
{
    public override string Title => "Open in browser";

    public override Key? Key { get; init; } = new(ConsoleKey.F2, false, false, false);

    public override bool CanExecute() => base.CanExecute() && !dialog.IsSourceOpen;

    public override Task ExecuteAsync(object? args)
    {
        dialog.ViewModel.OpenInBrowser();
        return Task.CompletedTask;
    }
}
