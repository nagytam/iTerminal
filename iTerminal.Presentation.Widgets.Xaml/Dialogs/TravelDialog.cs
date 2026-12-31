using iConsole.Commands;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Widgets.Services.Travel;
using iTerminal.Presentation.Widgets.Services.Weather;
using iTerminal.Presentation.Widgets.Xaml.Commands;
using iTerminal.Presentation.Widgets.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Widgets.Xaml.Dialogs;

/// <summary>
/// Tools > Timetables: the next departures from a stop. F5 stops near home, F6 a place, F7 a stop by name, Enter searches or shows a stop's
/// departures, F8 imports the timetables again. Its layout and bindings are in <c>TravelDialog.xaml</c>.
/// </summary>
public sealed partial class TravelDialog : XamlDialog
{
    public TravelDialog(IThemeService themeService, IServiceProvider services)
        : base(UiText.Get("Dialog.Travel", "Timetables"), themeService)
    {
        ViewModel = new TravelModel(
            services.GetRequiredService<ITravelService>(),
            services.GetRequiredService<IForecastService>(),
            services.GetService<TimeProvider>() ?? TimeProvider.System);
        Search = new SearchTimetableCommand(this);
        ShowDepartures = new ShowDeparturesCommand(this);
        NearHome = new StopsNearHomeCommand(this);
        SearchPlace = new BeginTimetableSearchCommand(this, ConsoleKey.F6, stopName: false);
        SearchStop = new BeginTimetableSearchCommand(this, ConsoleKey.F7, stopName: true);
        Update = new UpdateTimetablesCommand(this);
        InitializeComponent(services, ViewModel);
    }

    public TravelModel ViewModel { get; }

    public bool IsQueryFocused => QueryBox.IsFocused;

    public ICommand Search { get; }

    /// <summary>Enter on a stop: the list's item command.</summary>
    public ICommand ShowDepartures { get; }

    public ICommand NearHome { get; }

    public ICommand SearchPlace { get; }

    public ICommand SearchStop { get; }

    public ICommand Update { get; }

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.9;

    /// <summary>F6 and F7: the search box, emptied for the text.</summary>
    public void BeginSearch(bool stopName)
    {
        ViewModel.BeginSearch(stopName);
        QueryBox.SetFocus();
    }

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(Search);
        AddCommand(NearHome);
        AddCommand(SearchPlace);
        AddCommand(SearchStop);
        AddCommand(Update);
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        ViewModel.Open();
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
