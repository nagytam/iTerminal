using iConsole.Commands;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services;
using iTerminal.Application.Services.FileAssociations;
using iTerminal.Presentation.Widgets.Services.Encyclopedia;
using iTerminal.Presentation.Widgets.Xaml.Commands;
using iTerminal.Presentation.Widgets.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Widgets.Xaml.Dialogs;

/// <summary>
/// Tools > Encyclopedia: a term and a source, the articles found, and the one under the cursor. Enter searches from the term and reads the
/// whole article from the list; F3 switches between the whole article and its introduction; F2 opens it in the browser. Its layout and
/// bindings are in <c>EncyclopediaDialog.xaml</c>.
/// </summary>
public sealed partial class EncyclopediaDialog : XamlDialog
{
    public EncyclopediaDialog(IThemeService themeService, IServiceProvider services)
        : base(UiText.Get("Menu.Encyclopedia", "Encyclopedia"), themeService)
    {
        ViewModel = new EncyclopediaModel(
            services.GetRequiredService<IEncyclopediaService>(),
            services.GetRequiredService<ISettingsService>(),
            services.GetRequiredService<IFileLauncher>());
        Search = new SearchTermCommand(this);
        ReadWhole = new ReadArticleCommand(this, null, toggle: false);
        ToggleWhole = new ReadArticleCommand(this, new Key(ConsoleKey.F3, false, false, false), toggle: true);
        OpenPage = new OpenArticlePageCommand(this);
        InitializeComponent(services, ViewModel);
    }

    public EncyclopediaModel ViewModel { get; }

    /// <summary>True while the term box has the keyboard, so Enter searches.</summary>
    public bool IsQueryFocused => QueryBox.IsFocused;

    /// <summary>True while the source's list is open: the keys are the list's then.</summary>
    public bool IsSourceOpen => SourceBox.IsOpen;

    public ICommand Search { get; }

    /// <summary>Enter on a result: the list's item command.</summary>
    public ICommand ReadWhole { get; }

    public ICommand ToggleWhole { get; }

    public ICommand OpenPage { get; }

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.9;

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(Search);
        AddCommand(ToggleWhole);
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
        // The article is wrapped to the pane, less the scroll bar, as the pane is now: the layout settles after the first pass.
        ViewModel.ArticleWidth = Math.Max(8, (int)ArticleView.ViewSize.Width - 2);
        ViewModel.OnIdle();
        BusySpinner.IsActive = ViewModel.IsBusy;
    }

    public override void Close()
    {
        ViewModel.Close();
        base.Close();
    }
}
