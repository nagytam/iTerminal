using iConsole.Commands;
using iConsole.Data;
using iConsole.Drivers;
using iConsole.Services;

namespace iConsole.Xaml.Test.Samples;

/// <summary>
/// The second sample: markup events and dependency properties. The name box's ValueChanged runs <see cref="OnNameChanged"/>, a method of
/// this page; its Submitted runs the model's command; the check box's ValueChanged runs <see cref="Toggled"/>, a command of the page. F5
/// raises the meter's dependency property, which a TwoWay binding writes back to the model; F6 lowers the model's, which the binding
/// pushes to the meter. The page's root sets the inherited Tone.Accent, which every control in it takes.
/// </summary>
public sealed partial class MeterScreen : XamlScreen
{
    private readonly ICommand _raise;
    private readonly ICommand _lower;

    public MeterScreen(IConsoleDriver consoleDriver, IThemeService themeService, IServiceProvider services)
        : base(consoleDriver, themeService, services)
    {
        ViewModel = new MeterModel();
        Toggled = new SampleCommand("Toggled", _ => ViewModel.Log = LoudBox.IsChecked ? "Loud on" : "Loud off");
        _raise = new SampleCommand("Raise", _ => Gauge.Level++, new Key(ConsoleKey.F5, false, false, false));
        _lower = new SampleCommand("Lower", _ => ViewModel.Level--, new Key(ConsoleKey.F6, false, false, false));
        InitializeComponent(services, ViewModel);
    }

    public MeterModel ViewModel { get; }

    /// <summary>The check box's ValueChanged, bound in markup: ValueChanged="{Command Toggled}".</summary>
    public ICommand Toggled { get; }

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(_raise);
        AddCommand(_lower);
    }

    /// <summary>The name box has the keyboard when the screen opens: its Submitted is raised only for the focused box.</summary>
    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        NameBox.SetFocus();
    }

    /// <summary>The name box's ValueChanged, subscribed in markup: ValueChanged="OnNameChanged".</summary>
    private void OnNameChanged(object? sender, EventArgs e) => ViewModel.Edits++;
}
