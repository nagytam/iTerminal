using iConsole.Commands;
using iConsole.Localization;
using iConsole.Prompts;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Widgets.Services.Weather;
using iTerminal.Presentation.Widgets.Xaml.Commands;
using iTerminal.Presentation.Widgets.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Widgets.Xaml.Dialogs;

/// <summary>
/// Tools > Weather: the saved places on the left, the forecast of the one under the cursor on the right. A finds a place, D or Delete
/// removes one (after a yes), H makes it the home place, V switches between the next hours and the next days, F5 fetches the forecast
/// again. In the search, Enter searches from the query box and saves from the list, Tab moves between them, Esc goes back. Its layout
/// and bindings are in <c>WeatherDialog.xaml</c>.
/// </summary>
public sealed partial class WeatherDialog : XamlDialog
{
    public WeatherDialog(IThemeService themeService, IServiceProvider services)
        : base(UiText.Get("Dialog.Weather", "Weather"), themeService)
    {
        Prompts = services.GetRequiredService<IPromptService>();
        ViewModel = new WeatherModel(services.GetRequiredService<IForecastService>());
        Find = new FindPlaceCommand(this);
        Remove = new RemovePlaceCommand(this, new iConsole.Data.Key(ConsoleKey.D, false, false, false));
        RemoveWithDelete = new RemovePlaceCommand(this, new iConsole.Data.Key(ConsoleKey.Delete, false, false, false));
        Home = new SetHomePlaceCommand(this);
        ToggleView = new ToggleForecastViewCommand(this);
        RefreshForecast = new RefreshForecastCommand(this);
        Enter = new WeatherEnterCommand(this);
        InitializeComponent(services, ViewModel);
        ViewModel.HitsArrived += (_, _) =>
        {
            if (QueryBox.IsFocused)
            {
                HitList.SetFocus();
            }
        };
        ViewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(WeatherModel.IsSearching))
            {
                // The panes changed: the layout places what is shown now, and the keyboard goes to the pane that came up.
                OnInitializeLayout();
                FocusPane();
            }
        };
    }

    public WeatherModel ViewModel { get; }

    public IPromptService Prompts { get; }

    public ICommand Find { get; }

    public ICommand Remove { get; }

    public ICommand RemoveWithDelete { get; }

    public ICommand Home { get; }

    public ICommand ToggleView { get; }

    public ICommand RefreshForecast { get; }

    public ICommand Enter { get; }

    /// <summary>True while the query box has the keyboard, so Enter searches.</summary>
    public bool IsQueryFocused => QueryBox.IsFocused;

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(Find);
        AddCommand(Remove);
        AddCommand(RemoveWithDelete);
        AddCommand(Home);
        AddCommand(ToggleView);
        AddCommand(RefreshForecast);
        AddCommand(Enter);
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        ViewModel.ForecastSize = ((int)ForecastText.ViewSize.Width, (int)ForecastText.ViewSize.Height);
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        FocusPane();
    }

    /// <summary>The bindings have hidden the pane that is not up once the dialog is shown; the keyboard goes to the one that is.</summary>
    public override async Task ShowAsync()
    {
        await base.ShowAsync();
        FocusPane();
    }

    public override void OnIdle()
    {
        base.OnIdle();
        ViewModel.OnIdle();
        BusySpinner.IsActive = ViewModel.IsBusy;
    }

    /// <summary>Esc: in the search, back to the places (or, with none saved, closed); otherwise closed.</summary>
    public override void Close()
    {
        if (ViewModel.IsSearching && HitList.IsFocused)
        {
            QueryBox.SetFocus();
            return;
        }
        if (ViewModel.LeaveSearch())
        {
            return;
        }
        ViewModel.Detach();
        base.Close();
    }

    private void FocusPane()
    {
        if (ViewModel.IsSearching)
        {
            QueryBox.SetFocus();
        }
        else
        {
            PlaceList.SetFocus();
        }
    }
}
