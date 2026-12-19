using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Domain.Model.Watch;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Tools > Stopwatch: Space starts and stops, L takes a lap while it runs, R resets it when stopped. The time ticks on the idle passes.
/// Its layout is in <c>StopwatchDialog.xaml</c>.
/// </summary>
public sealed partial class StopwatchDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Space", "Start or stop");
        yield return ("L", "Take a lap");
        yield return ("R", "Reset");
    }

    public StopwatchDialog(IThemeService themeService, IServiceProvider services, WatchStopwatch stopwatch, IDateTimeProviderService clock)
        : base("Stopwatch", themeService)
    {
        ViewModel = new StopwatchModel(stopwatch, clock);
        InitializeComponent(services, ViewModel);
    }

    public StopwatchModel ViewModel { get; }

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(70, Parent.ViewSize.Width), Math.Min(20, Parent.ViewSize.Height));

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        var width = (int)DigitsBlock.ViewSize.Width;
        if (width > 0 && width != ViewModel.Width)
        {
            ViewModel.Width = width;
            ViewModel.Tick();
        }
    }

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Spacebar:
                    ViewModel.Toggle();
                    return true;
                case ConsoleKey.L:
                    ViewModel.Lap();
                    return true;
                case ConsoleKey.R:
                    ViewModel.Reset();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
