using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Display;
using iConsole.Interop;
using iConsole.Localization;
using iConsole.Services;

namespace iTerminal.Application.DevelopmentStudio.Dialogs;

/// <summary>The panel or tab a hot key bar belongs to: the bar lists the keys that do something there.</summary>
internal enum StudioHotKeyContext
{
    Default, Layout, Editor, Copilot, ExplorerSolution, ExplorerTests, ExplorerFiles, ExplorerSpecs, ExplorerWorktrees, ExplorerDocuments,
    Output, Errors, Analysis, Debug, Coverage, Profile,
}

/// <summary>
/// The Development studio's hot key bar: one row of buttons, drawn the way the main window's hot key bar draws its own. A
/// button reads "F5-Debug" (its key, a dash, the action), is as wide as its text, is clicked as a key press, and the row shows
/// the keys of the modifier held (Shift, Ctrl) the way the main bar does. A narrow row leaves out the least important buttons
/// first and keeps the keys that matter most. The keys of a button are not bound to it, so a focused button never takes a key
/// the studio would act on itself.
/// </summary>
internal sealed class StudioHotKeys : Control
{
    /// <summary>One button: the key it stands for, the modifiers, and the action's label (a key of the Footer strings).</summary>
    internal readonly record struct Entry(string Keys, ConsoleKey Key, bool Shift, bool Control, string Label, string English);

    /// <summary>
    /// The buttons that give way first when the row is too narrow, the least used first: the panel focus keys and the tabs,
    /// then the explorer's and the debugger's secondary commands. Each key still works; it is only not advertised.
    /// </summary>
    private static readonly string[] ExpendableFirst =
        ["F12-", "F9-", "F11-", "F8-", "F7-", "F6-", "F4-", "F2-", "Del-", "F3-", "S-", "O-", "P-", "N-", "U-", "K-", "V-", "M-", "D-", "C-", "T-"];

    /// <summary>The keys that stay until last: Debug, Enter, Build, Run, Esc, and Ctrl+W, which closes the studio.</summary>
    private static readonly string[] KeptLast = ["F5-", "Enter-", "B-", "R-", "Esc-", "Ctrl-W-"];

    private readonly Func<KeyEvent, Task<bool>> _dispatch;
    private readonly IThemeService _themeService;
    private readonly Dictionary<StudioHotKeyContext, List<(Entry Entry, Button Button)>> _buttons = [];
    private StudioHotKeyContext _context = StudioHotKeyContext.Default;
    private List<(Entry Entry, Button Button)> _attached = [];
    private bool _attachedAny;
    private bool _shift;
    private bool _control;

    public StudioHotKeys(Func<KeyEvent, Task<bool>> dispatch, IThemeService themeService) : base(themeService)
    {
        _dispatch = dispatch;
        _themeService = themeService;
        Name = nameof(StudioHotKeys);
    }

    /// <summary>The bar's context: the focused panel's keys. Changing it swaps the buttons the row holds.</summary>
    public StudioHotKeyContext Context
    {
        get => _context;
        set
        {
            if (_attachedAny && value == _context)
            {
                return;
            }

            foreach (var (_, button) in _attached)
            {
                RemoveControl(button);
            }

            _context = value;
            if (!_buttons.TryGetValue(value, out var buttons))
            {
                buttons = Entries(value).Select(entry => (entry, CreateButton(entry))).ToList();
                _buttons[value] = buttons;
            }

            _attached = buttons;
            _attachedAny = true;
            foreach (var (_, button) in _attached)
            {
                AddControl(button);

                // A button added after the tree was initialized has no layer yet: it takes the bar's, as the buttons made before it do.
                button.OnInitializeZOrder();
                button.OnInitializeCommands();
            }
        }
    }

    /// <summary>The titles of the buttons the row shows now, in order: "F5-Debug", "Shift-F5-Stop".</summary>
    public IReadOnlyList<string> VisibleTitles()
    {
        Arrange();
        return _attached.Where(item => item.Button.IsVisible).Select(item => item.Button.Title).ToList();
    }

    /// <summary>Lays the buttons of the current context and modifier layer out in one row, in the width of the bar.</summary>
    public void Arrange()
    {
        var candidates = new List<(Entry Entry, Button Button)>();
        foreach (var item in _attached)
        {
            item.Button.Title = EntryTitle(item.Entry);
            if (MatchesLayer(item.Entry))
            {
                candidates.Add(item);
            }
        }

        var budget = (int)ViewSize.Width;
        var titles = candidates.Select(item => item.Button.Title).ToList();
        var naturals = titles.Select(title => Math.Max(2, title.Length + 2)).ToList();
        var widths = naturals.Sum() <= budget
            ? naturals
            : iTerminal.Presentation.Controls.StatusBar.HotKeys.FitTitlesToBudget(titles, naturals, budget, ExpendableFirst, KeptLast);

        var shown = new HashSet<Button>();
        uint x = 0;
        for (var i = 0; i < candidates.Count; i++)
        {
            if (widths[i] <= 0)
            {
                continue;
            }

            var button = candidates[i].Button;
            shown.Add(button);
            button.ViewSize = new Size((uint)widths[i], 1);
            button.Position = new Position(x, 0);
            x += (uint)widths[i];
        }

        // A button changes its visibility only when it has to, because every change moves the tree version and repaints the screen.
        foreach (var (_, button) in _attached)
        {
            var isShown = shown.Contains(button);
            if (button.IsVisible != isShown)
            {
                button.IsVisible = isShown;
            }
        }
    }

    public override void Draw(IBuffer buffer)
    {
        Arrange();

        // The row paints its whole width, so the text left from a longer row is cleared.
        var colorScheme = ThemeService.CurrentColorScheme;
        buffer.Write(ZOrder, AbsolutePosition, ViewSize, new ConxelString(new string(' ', (int)ViewSize.Width), colorScheme.Foreground, colorScheme.Background));
        foreach (var control in Controls.AsSnapshot().Where(c => c.IsVisible))
        {
            control.Draw(buffer);
        }
    }

    public override void OnIdle()
    {
        if (OperatingSystem.IsWindows())
        {
            var shift = WindowsPhysicalKeyboard.IsShiftHeld();
            var control = WindowsPhysicalKeyboard.IsControlHeld();
            if (shift != _shift || control != _control)
            {
                _shift = shift;
                _control = control;
                StateHasChanged();
            }
        }

        base.OnIdle();
    }

    /// <summary>Exact modifiers, as the main bar matches them: a plain key is shown only with no modifier held.</summary>
    private bool MatchesLayer(Entry entry) => entry.Shift == _shift && entry.Control == _control;

    private Button CreateButton(Entry entry)
    {
        var command = new StudioHotKeyCommand(() => DispatchAsync(entry));
        return new Button(EntryTitle(entry), command, _themeService)
        {
            // Focus stays with the panels: the Tab order never lands on a button, and a key is never taken by one.
            CanFocus = false,
            IsVisible = false,
        };
    }

    private async Task DispatchAsync(Entry entry)
    {
        char keyChar = entry.Key switch
        {
            ConsoleKey.Enter => '\r',
            ConsoleKey.Escape => '\u001b',
            >= ConsoleKey.A and <= ConsoleKey.Z when !entry.Control => char.ToLowerInvariant((char)entry.Key),
            _ => '\0',
        };
        await _dispatch(new KeyEvent(keyChar, entry.Key, entry.Shift, false, entry.Control));
    }

    /// <summary>The button's title: its keys and modifiers, a dash, and the action in the language of the UI.</summary>
    private static string EntryTitle(Entry entry)
    {
        string modifiers = (entry.Control ? "Ctrl-" : string.Empty) + (entry.Shift ? "Shift-" : string.Empty);
        return modifiers + entry.Keys + "-" + UiText.Get("Footer." + entry.Label, entry.English);
    }

    private static Entry Plain(string keys, ConsoleKey key, string label, string english) => new(keys, key, false, false, label, english);

    private static Entry WithShift(string keys, ConsoleKey key, string label, string english) => new(keys, key, true, false, label, english);

    private static Entry WithControl(string keys, ConsoleKey key, string label, string english) => new(keys, key, false, true, label, english);

    /// <summary>The focus, layout, menu and close keys every panel's bar keeps at its end.</summary>
    private static IEnumerable<Entry> PanelKeys(string source = "Editor") =>
    [
        Plain("F2", ConsoleKey.F2, "Explorer", "Explorer"),
        Plain("F3", ConsoleKey.F3, source, source),
        Plain("F4", ConsoleKey.F4, "Output", "Output"),
        Plain("F8", ConsoleKey.F8, "Layout", "Layout"),
        Plain("F12", ConsoleKey.F12, "Menu", "Menu"),
        WithControl(",", ConsoleKey.OemComma, "Settings", "Settings"),
        WithControl("W", ConsoleKey.W, "Close", "Close"),
    ];

    /// <summary>The Explorer's tab key, and the output panel's tab key for the tabs of the output panel.</summary>
    private static Entry ExplorerTabs => Plain("F6", ConsoleKey.F6, "Tabs", "Tabs");

    private static Entry OutputTabs => Plain("F7", ConsoleKey.F7, "Tabs", "Tabs");

    private static Entry Build => Plain("B", ConsoleKey.B, "Build", "Build");

    private static Entry Clean => Plain("C", ConsoleKey.C, "Clean", "Clean");

    private static Entry Test => Plain("T", ConsoleKey.T, "Test", "Test");

    private static Entry Run => Plain("R", ConsoleKey.R, "Run", "Run");

    private static Entry RunMain => WithControl("F5", ConsoleKey.F5, "Run", "Run");

    private static Entry Debug => Plain("F5", ConsoleKey.F5, "Debug", "Debug");

    private static Entry Cancel => Plain("X", ConsoleKey.X, "Cancel", "Cancel");

    private static Entry RefreshKey => WithControl("R", ConsoleKey.R, "Refresh", "Refresh");

    /// <summary>The keys of one context, in the order the bar lists them: the context's own first, then the panel keys.</summary>
    internal static IReadOnlyList<Entry> Entries(StudioHotKeyContext context)
    {
        var keys = new List<Entry>();
        switch (context)
        {
            case StudioHotKeyContext.Layout:
                return [new Entry("Esc", ConsoleKey.Escape, false, false, "Done", "Done")];

            case StudioHotKeyContext.Editor:
                keys.AddRange(
                [
                    Debug,
                    WithShift("F5", ConsoleKey.F5, "Stop", "Stop"),
                    Plain("F9", ConsoleKey.F9, "Break", "Break"),
                    Plain("F10", ConsoleKey.F10, "Step", "Step"),
                    Plain("F11", ConsoleKey.F11, "Into", "Into"),
                    WithShift("F11", ConsoleKey.F11, "Out", "Out"),
                    RefreshKey,
                ]);
                break;

            case StudioHotKeyContext.Copilot:
                keys.AddRange(
                [
                    Plain("Enter", ConsoleKey.Enter, "Send", "Send"),
                    WithControl("N", ConsoleKey.N, "New", "New"),
                    WithControl("X", ConsoleKey.X, "Stop", "Stop"),
                    WithControl("K", ConsoleKey.K, "Definitions", "Definitions"),
                ]);
                return keys.Concat(PanelKeys("Source")).ToList();

            case StudioHotKeyContext.ExplorerSolution:
                keys.AddRange([Plain("Enter", ConsoleKey.Enter, "Open", "Open"), Build, Clean, Test, Run, RunMain, Debug,
                    Plain("D", ConsoleKey.D, "Config", "Config"), Plain("M", ConsoleKey.M, "Main", "Main"),
                    Plain("V", ConsoleKey.V, "SDK", "SDK"), Plain("K", ConsoleKey.K, "SDKs", "SDKs"),
                    Plain("N", ConsoleKey.N, "Analyze", "Analyze"), Plain("U", ConsoleKey.U, "NuGet", "NuGet"),
                    Plain("S", ConsoleKey.S, "SBOM", "SBOM"), Plain("O", ConsoleKey.O, "Coverage", "Coverage"),
                    Plain("P", ConsoleKey.P, "Profile", "Profile"), RefreshKey, ExplorerTabs]);
                break;

            case StudioHotKeyContext.ExplorerTests:
                keys.AddRange([Plain("Enter", ConsoleKey.Enter, "Run", "Run"), Build, Clean, Test, Run, RunMain, Debug,
                    Plain("D", ConsoleKey.D, "Config", "Config"), Plain("M", ConsoleKey.M, "Main", "Main"), RefreshKey, ExplorerTabs]);
                break;

            case StudioHotKeyContext.ExplorerFiles:
                keys.AddRange([Plain("Enter", ConsoleKey.Enter, "Open", "Open"), RunMain, Debug,
                    Plain("V", ConsoleKey.V, "SDK", "SDK"), Plain("K", ConsoleKey.K, "SDKs", "SDKs"), RefreshKey, ExplorerTabs]);
                break;

            case StudioHotKeyContext.ExplorerSpecs:
                keys.AddRange([Plain("Enter", ConsoleKey.Enter, "Open", "Open"), RefreshKey, ExplorerTabs]);
                break;

            case StudioHotKeyContext.ExplorerWorktrees:
                keys.AddRange([Plain("Enter", ConsoleKey.Enter, "Chat", "Chat"), Plain("Del", ConsoleKey.Delete, "Remove", "Remove"), ExplorerTabs]);
                break;

            case StudioHotKeyContext.ExplorerDocuments:
                keys.AddRange([Plain("Enter", ConsoleKey.Enter, "Expand", "Expand"), RefreshKey, ExplorerTabs]);
                break;

            case StudioHotKeyContext.Output:
                keys.AddRange([Build, Clean, Test, Run, Debug, WithShift("F5", ConsoleKey.F5, "Stop", "Stop"), Cancel, OutputTabs]);
                break;

            case StudioHotKeyContext.Errors:
                keys.AddRange([Plain("Enter", ConsoleKey.Enter, "Open", "Open"), Cancel, OutputTabs]);
                break;

            case StudioHotKeyContext.Analysis:
                keys.AddRange([Plain("Enter", ConsoleKey.Enter, "Open", "Open"), Plain("N", ConsoleKey.N, "Analyze", "Analyze"), Cancel, OutputTabs]);
                break;

            case StudioHotKeyContext.Debug:
                keys.AddRange([Plain("Del", ConsoleKey.Delete, "Remove", "Remove"), Plain("F5", ConsoleKey.F5, "Start", "Start"),
                    WithShift("F5", ConsoleKey.F5, "Stop", "Stop"), Plain("F9", ConsoleKey.F9, "Break", "Break"),
                    Plain("F10", ConsoleKey.F10, "Step", "Step"), Plain("F11", ConsoleKey.F11, "Into", "Into"),
                    WithShift("F11", ConsoleKey.F11, "Out", "Out"), OutputTabs]);
                break;

            case StudioHotKeyContext.Coverage:
                keys.AddRange([Plain("G", ConsoleKey.G, "Open", "Open"), Plain("O", ConsoleKey.O, "Coverage", "Coverage"), Cancel, OutputTabs]);
                break;

            case StudioHotKeyContext.Profile:
                keys.AddRange([Plain("P", ConsoleKey.P, "Profile", "Profile"), Cancel, OutputTabs]);
                break;

            default:
                keys.AddRange([Debug, Build, Clean, Test, Run, Plain("D", ConsoleKey.D, "Config", "Config"),
                    Plain("V", ConsoleKey.V, "SDK", "SDK"), Plain("K", ConsoleKey.K, "SDKs", "SDKs"),
                    Plain("N", ConsoleKey.N, "Analyze", "Analyze"), Plain("U", ConsoleKey.U, "NuGet", "NuGet"),
                    Plain("S", ConsoleKey.S, "SBOM", "SBOM"), Plain("O", ConsoleKey.O, "Coverage", "Coverage"),
                    Plain("P", ConsoleKey.P, "Profile", "Profile"), Plain("F9", ConsoleKey.F9, "Break", "Break"),
                    Plain("F10", ConsoleKey.F10, "Step", "Step"), Plain("F11", ConsoleKey.F11, "Into", "Into"),
                    WithShift("F5", ConsoleKey.F5, "Stop", "Stop"), WithShift("F11", ConsoleKey.F11, "Out", "Out"),
                    RunMain, RefreshKey, ExplorerTabs]);
                break;
        }

        return keys.Concat(PanelKeys()).ToList();
    }

    /// <summary>The action a button runs: the key the button names, pressed in the studio.</summary>
    private sealed class StudioHotKeyCommand(Func<Task> action) : Command
    {
        public override string Title => string.Empty;

        public override Task ExecuteAsync(object? args) => action();
    }
}
