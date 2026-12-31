using iConsole.Commands;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.FileAssociations;
using iTerminal.Application.Services.Music;
using iTerminal.Presentation.Widgets.Services.YouTube;
using iTerminal.Presentation.Widgets.Xaml.Commands;
using iTerminal.Presentation.Widgets.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Widgets.Xaml.Dialogs;

/// <summary>
/// Tools > YouTube: a search, the videos it finds, and the details of the one under the cursor. Enter searches from the search box and
/// plays from the list; F3 plays, F2 opens the video's page in the browser. Its layout and bindings are in <c>YouTubeDialog.xaml</c>.
/// </summary>
public sealed partial class YouTubeDialog : XamlDialog
{
    public YouTubeDialog(IThemeService themeService, IServiceProvider services)
        : base(UiText.Get("Menu.YouTube", "YouTube"), themeService)
    {
        ViewModel = new YouTubeModel(
            services.GetRequiredService<IYouTubeService>(),
            services.GetRequiredService<IFileLauncher>(),
            services.GetRequiredService<IMusicPlayerService>());
        Search = new SearchVideosCommand(this);
        Play = new PlayVideoCommand(this, null);
        PlayKey = new PlayVideoCommand(this, new Key(ConsoleKey.F3, false, false, false));
        OpenPage = new OpenVideoPageCommand(this);
        InitializeComponent(services, ViewModel);
    }

    public YouTubeModel ViewModel { get; }

    /// <summary>True while the search box has the keyboard, so Enter searches.</summary>
    public bool IsQueryFocused => QueryBox.IsFocused;

    /// <summary>Enter in the search box.</summary>
    public ICommand Search { get; }

    /// <summary>Enter on a video: the list's item command.</summary>
    public ICommand Play { get; }

    /// <summary>F3.</summary>
    public ICommand PlayKey { get; }

    /// <summary>F2.</summary>
    public ICommand OpenPage { get; }

    /// <summary>Nine tenths of the screen, centred.</summary>
    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.9;

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(Search);
        AddCommand(PlayKey);
        AddCommand(OpenPage);
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        QueryBox.SetFocus();
    }

    public override void OnIdle()
    {
        base.OnIdle();
        ViewModel.OnIdle();
        BusySpinner.IsActive = ViewModel.IsBusy;
    }

    public override void Close()
    {
        ViewModel.Close();
        base.Close();
    }
}
