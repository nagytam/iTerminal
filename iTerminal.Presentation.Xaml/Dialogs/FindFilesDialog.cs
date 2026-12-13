using iConsole.Data;
using iConsole.Services;
using iTerminal.Application.Services.Search;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Alt+F7: finds files by name and by what they contain. Enter in a field starts the search, whose hits stream into the list; Enter on a
/// hit shows it in the active panel, its folder with the cursor on it. Closing the dialog stops a running search. Its layout is in
/// <c>FindFilesDialog.xaml</c>.
/// </summary>
public sealed partial class FindFilesDialog : FormXamlDialog
{
    private readonly Action<FileSearchHit> _goTo;

    public FindFilesDialog(IThemeService themeService, IServiceProvider services, string folder, Action<FileSearchHit> goTo)
        : base("Find files", themeService)
    {
        ViewModel = new FindFilesModel(services.GetRequiredService<IFileSearchService>(), folder);
        _goTo = goTo;
        InitializeComponent(services, ViewModel);
    }

    public FindFilesModel ViewModel { get; }

    protected override Size? PreferredSize => Parent is null
        ? null
        : new Size(Math.Min(90, Parent.ViewSize.Width), Math.Min(24, Parent.ViewSize.Height));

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
    }

    public override void Close()
    {
        ViewModel.Stop();
        base.Close();
    }
}
