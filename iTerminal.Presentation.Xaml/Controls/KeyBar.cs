using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Interop;
using iConsole.Localization;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The bottom line of the main screen: the original's function keys as buttons, in its order. The plain function keys show until
/// Shift, Ctrl or Alt is held, which show that layer's keys instead. A button does what its key does, and on a narrow screen the
/// row is fitted the way the original fits it.
/// </summary>
public sealed class KeyBar : Control
{
    /// <summary>The buttons, each named by its key and its label.</summary>
    public static readonly IReadOnlyList<string> Titles =
    [
        "F1-Help", "Shift-F1-Commands", "F2-Terminal", "F3-View", "F4-Edit", "F5-Copy", "F6-Rename", "F7-Find", "F8-Delete", "F9-Tasks",
        "F10-Quit", "F12-Screens", "Shift-F4-Create", "Shift-F2-Compare", "Shift-F5-Unpack", "Shift-F6-Move", "Shift-F7-Folder",
        "Shift-F8-Settings", "Ctrl-F1-Folders", "Ctrl-F3-Preview", "Ctrl-F6-History", "Ctrl-F9-Docker", "Shift-F9-Start/stop",
        "Shift-Ctrl-F9-Restart", "Ctrl-F8-Recycle", "Ctrl-F5-Networks", "Ctrl-G-Git", "Shift-Ctrl-G-Sync", "Ctrl-A-Calc",
        "Shift-Alt-F5-Convert", "Alt-F8-Packages", "Alt-F3-Documents", "Alt-F5-Pack", "Alt-F6-Themes", "Shift-Ctrl-Alt-F1-About",
        "Ctrl-F11-SysInfo", "Shift-Ctrl-F10-SysSet", "Shift-Ctrl-F1-BitTorrent", "Shift-Ctrl-F3-Language", "Shift-Ctrl-F5-Currency",
    ];

    private readonly ILocalizer? _localizer;
    private readonly List<(Button Button, Key Key, string Source)> _buttons = [];
    private readonly Button _calendar;
    private (bool Shift, bool Control, bool Alt) _layer;
    private volatile bool _languageChanged;

    private string? _dialog;

    /// <summary>The focused dialog's name and keys, "[Rename]  Esc:close  …", or null when no dialog has the focus.</summary>
    private string? DialogText()
    {
        for (var control = GetRootControl().GetFocusedControl(); control is not null; control = control.Parent)
        {
            if (control is iConsole.Dialogs.Dialog dialog)
            {
                // A dialog that keeps its keys in its own box names itself on no bottom line, as the original's Settings does.
                if (dialog is iConsole.Xaml.XamlDialog { ShowsKeyBarHints: false })
                {
                    return null;
                }
                // The keys every dialog answers come first: the row is cut from the right.
                var common = UiText.Get("HotKey.Hints.Dialog", "Esc:close  Tab:next field  Shift-Tab:previous field");
                var own = dialog.GetKeyHints().Distinct().Select(hint => hint.Key + ":" + hint.Description);
                return "[" + dialog.Title + "]  " + string.Join("  ", [common, .. own]);
            }
        }
        return null;
    }

    public KeyBar(IThemeService themeService, ILocalizer? localizer = null)
        : base(themeService)
    {
        _localizer = localizer;
        foreach (var title in Titles)
        {
            var key = KeyOf(title);
            _buttons.Add((NewButton(title, key), key, title));
        }
        // The original's [Calendar] opens the date pop-up, Shift+Alt+F1, not the calendar.
        _calendar = NewButton("Calendar", new Key(ConsoleKey.F1, true, true, false));
        if (localizer is not null)
        {
            // The language can change on any thread; the idle pass re-reads the labels on the UI thread.
            localizer.LanguageChanged += (_, _) => _languageChanged = true;
            Localize();
        }
    }

    /// <summary>What a press does: the screen's handling of the button's key.</summary>
    public Func<Key, Task>? Press { get; set; }

    /// <summary>Whether a button's key can do anything now; a button that cannot is greyed.</summary>
    public Func<Key, bool>? CanPress { get; set; }

    /// <summary>The container keys and the sync have nothing to do elsewhere, so they show only where they act, as in the original.</summary>
    private bool Offers(string title, Key key) => !(title.Contains("F9-Start", StringComparison.Ordinal) || title.Contains("F9-Restart", StringComparison.Ordinal)
        || title.EndsWith("G-Sync", StringComparison.Ordinal)) || (CanPress?.Invoke(key) ?? true);

    private string _offered = string.Empty;
    private string? _area;
    private string _areaText = string.Empty;

    /// <summary>The focused area that is not a panel — "AiChat", "Shell" or "Terminal" — or null.</summary>
    public Func<string?>? Area { get; set; }

    /// <summary>The buttons that act without a panel; the others go while another area has the focus.</summary>
    private static readonly string[] AnywhereTitles = ["F1-Help", "Shift-F1-Commands", "F9-Tasks", "F10-Quit", "F12-Screens"];

    private static string AreaText(string area)
    {
        var (name, hints) = area switch
        {
            "AiChat" => (UiText.Get("HotKey.AiChat", "AI chat"), UiText.Get("HotKey.Hints.AiChat",
                "Enter:send  Up/Down:earlier questions  Esc:cancel  Alt-F1:voice  Ctrl-F2:model  Ctrl-B:next bar  Ctrl-Shift-F:switch")),
            "Shell" => (UiText.Get("Menu.Shell", "Shell"), UiText.Get("HotKey.Hints.Shell",
                "Ctrl-Shift-P:back  Ctrl-Shift-PgUp/PgDn:shells  Shift-PgUp/PgDn:scroll  Ctrl-Shift-W:close ended  Ctrl-B:next bar  Ctrl-Shift-F:switch")),
            _ => (UiText.Get("Menu.Terminal", "Terminal"), UiText.Get("HotKey.Hints.Terminal",
                "Enter:run  Tab:complete  Alt-P/Alt-N:history  Esc:clear or stop  Ctrl-W:delete word  Ctrl-B:next bar  Ctrl-Shift-F:switch")),
        };
        return "[" + name + "]  " + hints;
    }

    private string Offered() => string.Concat(_buttons.Select(item => Offers(item.Source, item.Key) ? '1' : '0'));

    /// <summary>The key a title such as "Shift-Ctrl-F3-Language" names.</summary>
    public static Key KeyOf(string title)
    {
        var parts = title.Split('-');
        var modifiers = parts[..^2];
        return new Key(Enum.Parse<ConsoleKey>(parts[^2]), modifiers.Contains("Shift"), modifiers.Contains("Alt"), modifiers.Contains("Ctrl"));
    }

    private Button NewButton(string title, Key key)
    {
        var button = new Button(title, new PressCommand(this, key), ThemeService) { FocusesOnClick = false, CanFocus = false };
        button.IsDestructive = title == "F8-Delete";
        AddControl(button);
        return button;
    }

    private void Localize()
    {
        foreach (var (button, _, source) in _buttons)
        {
            var dash = source.LastIndexOf('-');
            button.Title = _localizer!.TryGet("Footer." + source[(dash + 1)..], out var label) ? source[..(dash + 1)] + label : source;
        }
        _calendar.Title = UiText.Get("HotKey.Calendar", "Calendar");
    }

    /// <summary>Picks the layer's buttons and fits them into the row, leaving room for the calendar button after them.</summary>
    private void Arrange()
    {
        var shown = _buttons.Where(item => item.Key.Shift == _layer.Shift && item.Key.Control == _layer.Control && item.Key.Alt == _layer.Alt && Offers(item.Source, item.Key))
            .Where(item => _area is null || AnywhereTitles.Contains(item.Source))
            .Select(item => item.Button).ToList();
        var budget = Math.Max(0, (int)ViewSize.Width - 13);
        var full = _area is not null ? AreaText(_area) : _dialog ?? string.Empty;
        _areaText = full.Length <= budget ? full : full[..budget];
        budget -= _areaText.Length;
        var naturals = shown.Select(button => button.Title.Length + 2).ToList();
        var widths = naturals.Sum() <= budget ? naturals : iTerminal.Presentation.Controls.StatusBar.HotKeys.FitTitlesToBudget(shown.Select(button => button.Title).ToList(), naturals, budget);
        var x = _areaText.Length;
        // Buttons squeezed to nothing but brackets say nothing: they go.
        if (widths.Any(width => width < 4))
        {
            widths = widths.Select(width => width < 4 ? 0 : width).ToList();
        }
        foreach (var (button, _, _) in _buttons)
        {
            var index = shown.IndexOf(button);
            var width = index < 0 ? 0 : widths[index];
            // Visibility is set once per pass: setting it twice moves the tree version and repaints without end.
            button.IsVisible = width > 0;
            if (width > 0)
            {
                button.Position = new Position(x, 0);
                button.ViewSize = new Size(width, 1);
                x += width;
            }
        }
        _calendar.Position = new Position(x, 0);
        _calendar.ViewSize = new Size(Math.Min(_calendar.Title.Length + 2, Math.Max(0, (int)ViewSize.Width - x)), 1);
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        Arrange();
    }

    public override void OnIdle()
    {
        // Windows can ask the keyboard itself; a terminal only says which modifiers came with the last key.
        var layer = OperatingSystem.IsWindows()
            ? (WindowsPhysicalKeyboard.IsShiftHeld(), WindowsPhysicalKeyboard.IsControlHeld(), WindowsPhysicalKeyboard.IsAltHeld())
            : RecentKeyModifiers.Current;
        var offered = Offered();
        var area = Area?.Invoke();
        var dialog = area is null ? DialogText() : null;
        if (_languageChanged || layer != _layer || offered != _offered || area != _area || dialog != _dialog)
        {
            _area = area;
            _dialog = dialog;
            _offered = offered;
            if (_languageChanged)
            {
                _languageChanged = false;
                Localize();
            }
            _layer = layer;
            Arrange();
            StateHasChanged();
        }
        base.OnIdle();
    }

    public override void Draw(IBuffer buffer)
    {
        var colors = ThemeService.CurrentColorScheme;
        var width = (int)ViewSize.Width;
        buffer.Write(ZOrder, AbsolutePosition, ViewSize, new iConsole.Display.ConxelString(new string(' ', width), colors.Foreground, colors.Background));
        if (_areaText.Length > 0)
        {
            buffer.Write(ZOrder, AbsolutePosition, new Size(_areaText.Length, 1), new iConsole.Display.ConxelString(_areaText, colors.Foreground, colors.Background));
        }
        foreach (var button in Controls.AsSnapshot().Where(control => control.IsVisible))
        {
            button.Draw(buffer);
        }
    }

    private sealed class PressCommand(KeyBar bar, Key key) : Command
    {
        public override bool CanExecute() => bar.CanPress?.Invoke(key) ?? true;

        public override Task ExecuteAsync(object? args) => bar.Press?.Invoke(key) ?? Task.CompletedTask;
    }
}
