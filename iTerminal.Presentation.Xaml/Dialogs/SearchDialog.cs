using iConsole.Commands;
using iConsole.Controls.Viewers;
using iConsole.Data;
using iConsole.Helper;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Commands;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// F7 in the viewer and the editor: asks for a text, finds every hit, and moves to the first. F3 and Shift+F3 then step through the hits.
/// The search itself is iConsole's <see cref="SearchEngine"/>, as in the original. Its layout is in <c>SearchDialog.xaml</c>.
/// </summary>
public sealed partial class SearchDialog : XamlDialog
{
    private readonly TextViewerControl _text;

    public SearchDialog(IThemeService themeService, IServiceProvider services, TextViewerControl text)
        : base("Search text", themeService)
    {
        _text = text;
        ViewModel = new SearchModel
        {
            Search = text.SearchModel.Search,
            UseRegex = text.SearchModel.UseRegex,
            MatchCase = text.SearchModel.MatchCase,
        };
        Run = new RunSearchCommand(this);
        InitializeComponent(services, ViewModel);
    }

    public SearchModel ViewModel { get; }

    /// <summary>Enter: runs the search.</summary>
    public ICommand Run { get; }

    protected override Size? PreferredSize => new Size(60, 7);

    /// <summary>
    /// Finds the hits and moves to the first. A pattern that does not compile keeps the dialog open with the reason; no hit says so too.
    /// Returns true when the dialog closed on a hit.
    /// </summary>
    public bool Apply()
    {
        var hits = SearchEngine.FindAll(_text.TextModel.Lines, ViewModel.Search, ViewModel.UseRegex, ViewModel.MatchCase, out var error);
        if (error is not null)
        {
            ViewModel.Error = error.Split('\n')[0].Trim();
            return false;
        }

        var model = _text.SearchModel;
        model.Search = ViewModel.Search;
        model.UseRegex = ViewModel.UseRegex;
        model.MatchCase = ViewModel.MatchCase;
        model.SetHits(hits);
        if (model.Hits.Count == 0)
        {
            ViewModel.Error = "Not found";
            return false;
        }

        _text.ScrollableModel.CursorPosition = model.Hits[0];
        _text.ScrollableModel.ScrollToVisible();
        Close();
        return true;
    }

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(Run);
    }
}
