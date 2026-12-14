using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.Watch;
using iTerminal.Domain.Model.Watch;
using iTerminal.Presentation.Xaml.Controls;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+Shift+T: the world clock, alarms, stopwatch and timers. Its layout is in <c>WatchDialog.xaml</c>.</summary>
public sealed partial class WatchDialog : XamlDialog
{
    private const int DialogWidth = 76;
    private const int DialogHeight = 26;

    private readonly WatchTabPage[] _pages;

    public WatchDialog(
        IThemeService themeService,
        IServiceProvider services,
        IDateTimeProviderService dateTimeProviderService,
        WatchStore store,
        WatchTimers timers,
        WatchStopwatch stopwatch)
        : base(UiText.Get("Dialog.Watch", "Watch"), themeService)
    {
        InitializeComponent(services);
        _pages =
        [
            new WatchWorldClockTabPage(store, dateTimeProviderService, themeService),
            new WatchAlarmTabPage(store, dateTimeProviderService, themeService),
            new WatchStopwatchTabPage(stopwatch, dateTimeProviderService, themeService),
            new WatchTimersTabPage(timers, dateTimeProviderService, themeService),
        ];
        foreach (var page in _pages)
        {
            Pages.AddTabPage(page);
        }
    }

    protected override Size? PreferredSize => new Size(DialogWidth, DialogHeight);

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (Pages.FocusedPage is WatchTabPage page)
        {
            foreach (var hint in page.GetKeyHints())
            {
                yield return hint;
            }
        }

        yield return ("Left/Right", UiText.Get("DialogHint.ChangeTab", "Change tab"));
    }

    public override async Task ShowAsync()
    {
        // The dialog is built once and opened many times: an entry or a question left open last time is dropped.
        foreach (var page in _pages)
        {
            page.CancelPendingInput();
        }

        await base.ShowAsync();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        bool plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        if (Pages.FocusedPage is WatchTabPage { HasPendingInput: true } page)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.Escape && plain)
            {
                page.CancelPendingInput();
                StateHasChanged();
                return true;
            }

            // The arrows belong to the text being typed, so the tab does not change under it.
            if (keyEvent.ConsoleKey is ConsoleKey.LeftArrow or ConsoleKey.RightArrow && plain)
            {
                return true;
            }
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }
}
