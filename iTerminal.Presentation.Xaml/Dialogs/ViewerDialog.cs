using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Commands;
using iTerminal.Application.Services;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>The F3 viewer: a file's text in a read-only text view. Its layout is in <c>ViewerDialog.xaml</c>.</summary>
public sealed partial class ViewerDialog : XamlDialog
{
    public ViewerDialog(IThemeService themeService, IServiceProvider services, string path)
        : base("View", themeService)
    {
        ViewModel = new ViewerModel(services.GetRequiredService<IFileSystemService>(), path);
        InitializeComponent(services, ViewModel);
        Search = new OpenSearchCommand(this, services, Text);
        FindNext = new iConsole.Commands.FindNextCommand(Text.SearchModel, Text.ScrollableModel);
        FindPrevious = new iConsole.Commands.FindPreviousCommand(Text.SearchModel, Text.ScrollableModel);
        GoToOffset = new GoToOffsetCommand(this, services, ViewModel, Text);
    }

    /// <summary>F7: asks for a text to find.</summary>
    public iConsole.Commands.ICommand Search { get; }

    /// <summary>F3: the next hit of the last search.</summary>
    public iConsole.Commands.ICommand FindNext { get; }

    /// <summary>Ctrl+F3: the previous hit of the last search.</summary>
    public iConsole.Commands.ICommand FindPrevious { get; }

    /// <summary>F5: asks for a byte offset and goes to the line it falls on.</summary>
    public iConsole.Commands.ICommand GoToOffset { get; }

    public ViewerModel ViewModel { get; }

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(Search);
        AddCommand(FindNext);
        AddCommand(FindPrevious);
        AddCommand(GoToOffset);
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        var lines = await ViewModel.LoadAsync();
        var list = new iConsole.Data.ConcurrentList<string>();
        list.ReplaceAll(lines);
        Text.TextModel.Lines = list;
        Text.TextModel.TriggerPropertyChanged();
    }
}
