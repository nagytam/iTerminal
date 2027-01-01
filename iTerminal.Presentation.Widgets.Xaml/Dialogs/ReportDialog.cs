using iConsole.Commands;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Widgets.Xaml.Commands;
using iTerminal.Presentation.Widgets.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Dialogs;

/// <summary>
/// A widget that shows one text report: the sun and moon, the earthquakes, the Swiss warnings, the air quality. F5 builds the report again;
/// an alarm the report has is switched with A. Its layout and bindings are in <c>ReportDialog.xaml</c>.
/// </summary>
public sealed partial class ReportDialog : XamlDialog
{
    public ReportDialog(IThemeService themeService, IServiceProvider services, string title, Func<CancellationToken, Task<string>> load, AlarmSwitch? alarm = null)
        : base(title, themeService)
    {
        ViewModel = new ReportModel(load, alarm);
        Refresh = new RefreshReportCommand(ViewModel);
        ToggleAlarm = new ToggleAlarmCommand(ViewModel);
        InitializeComponent(services, ViewModel);
    }

    public ReportModel ViewModel { get; }

    /// <summary>F5: builds the report again.</summary>
    public ICommand Refresh { get; }

    /// <summary>A: switches the alarm, where the report has one.</summary>
    public ICommand ToggleAlarm { get; }

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(Refresh);
        AddCommand(ToggleAlarm);
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        ViewModel.Refresh();
    }

    /// <summary>A finished load lands here, on the UI thread.</summary>
    public override void OnIdle()
    {
        base.OnIdle();
        ViewModel.ApplyPending();
        BusySpinner.IsActive = ViewModel.IsBusy;
    }

    public override void Close()
    {
        ViewModel.Close();
        base.Close();
    }
}
