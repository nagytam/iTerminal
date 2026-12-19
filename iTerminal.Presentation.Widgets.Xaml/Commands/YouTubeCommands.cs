using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Widgets.Xaml.Dialogs;

namespace iTerminal.Presentation.Widgets.Xaml.Commands;

/// <summary>Enter in the YouTube search box: looks the words up. Declines Enter elsewhere, so the list's Enter plays.</summary>
public sealed class SearchVideosCommand(YouTubeDialog dialog) : Command
{
    public override string Title => "Search";

    public override Key? Key { get; init; } = new(ConsoleKey.Enter, false, false, false);

    public override bool CanExecute() => base.CanExecute() && dialog.IsQueryFocused;

    public override Task ExecuteAsync(object? args)
    {
        dialog.ViewModel.StartSearch();
        return Task.CompletedTask;
    }
}

/// <summary>F3, or Enter on a video (the list's item command): plays the video's sound.</summary>
public sealed class PlayVideoCommand(YouTubeDialog dialog, Key? key) : Command
{
    public override string Title => "Play";

    public override Key? Key { get; init; } = key;

    public override Task ExecuteAsync(object? args)
    {
        dialog.ViewModel.Play();
        return Task.CompletedTask;
    }
}

/// <summary>F2: the video's page in the system's browser.</summary>
public sealed class OpenVideoPageCommand(YouTubeDialog dialog) : Command
{
    public override string Title => "Open page";

    public override Key? Key { get; init; } = new(ConsoleKey.F2, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        dialog.ViewModel.OpenInBrowser();
        return Task.CompletedTask;
    }
}
