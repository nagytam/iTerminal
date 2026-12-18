using System.Diagnostics;
using System.Runtime.InteropServices;
using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Graphics;
using iConsole.Helper;
using iConsole.Layouts;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// The start-up splash: the product, its motto, the copyright, the user and the machine, the processor and memory, the colour map and
/// the terminal protocols in use. It opens over the panels and closes after <see cref="DisplayTime"/>, or at once on Esc. Its layout is
/// in <c>SplashDialog.xaml</c>; the emblem and the protocol cells are drawn here, as the original splash draws them.
/// </summary>
public sealed partial class SplashDialog : XamlDialog
{
    /// <summary>How long the splash stays up before it closes itself. The same as the original's.</summary>
    public static readonly TimeSpan DisplayTime = TimeSpan.FromMilliseconds(4500);

    /// <summary>Rows of cells the emblem takes above the text when the terminal can draw pictures.</summary>
    private const int LogoRows = 7;

    /// <summary>The rows of text under the emblem: the seven text lines, the colour map (two rows), the heading and six rows of protocols.</summary>
    private const int TextRows = 14;

    private const int Width = 50;

    private readonly SixelOverlay? _sixelOverlay;
    private readonly Stopwatch _shown = Stopwatch.StartNew();
    private string? _logoSixel;
    private int _logoColumns;
    private int _isClosed;

    public SplashDialog(IThemeService themeService, IServiceProvider services, string? version = null)
        : base(string.IsNullOrWhiteSpace(version) ? "iTerminal BETA (XAML)" : $"iTerminal BETA (XAML) {version}", themeService)
    {
        _sixelOverlay = services.GetService<SixelOverlay>();
        InitializeComponent(services);
    }

    /// <summary>The emblem's rows when it is drawn; none where the terminal shows no pictures.</summary>
    private int Top => _logoSixel is null ? 0 : LogoRows;

    protected override Size? PreferredSize => new Size(Width, Top + TextRows + 2);

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        IsVisible = true;
    }

    public override void OnInitializeLayout()
    {
        if (_logoSixel is null && _sixelOverlay is not null && SplashLogo.TryEncode(TerminalGraphics.Current, LogoRows, out string? sixel, out int columns))
        {
            _logoSixel = sixel;
            _logoColumns = columns;
        }

        // The emblem goes above the text, which moves down by its height.
        if (Root is iConsole.Controls.StackPanel root)
        {
            root.SetRule(EmblemRows, SizeRule.Fixed(Top));
        }

        base.OnInitializeLayout();
        SetTexts();
    }

    private void SetTexts()
    {
        int inner = Math.Max(0, (int)ViewSize.Width - 2);
        WelcomeLine.Text = StringHelper.AlignCenter(" ".Repeat(inner), "Welcome to iTerminal BETA " + RuntimeInformation.FrameworkDescription);
        WelcomeLine.IsBold = true;
        MottoLine.Text = StringHelper.AlignCenter(" ".Repeat(inner), UiText.Get("Splash.Motto", "Swiss Army Terminal Knife"));
        CopyrightLine.Text = StringHelper.AlignCenter(" ".Repeat(inner), "Copyright (C) Tamas Nagy, 2024-2026");
        UserLine.Text = StringHelper.AlignCenter(" ".Repeat(inner), $"{Environment.UserName} @ {Environment.MachineName}");
        SystemInfoLine.Text = StringHelper.AlignCenter(" ".Repeat(inner),
            string.Format(UiText.Get("Splash.SystemInfo", "CPU: {0} cores, Memory: {1} GBs"), Environment.ProcessorCount, SystemHelper.GetAvailableMemoryInMBs() / 1000));
        HeadingLine.Text = StringHelper.AlignCenter(" ".Repeat(inner), UiText.Get("Splash.Protocols", "Terminal protocols"));
        HeadingLine.ForegroundColor = Color.Cyan;
    }

    public override void OnIdle()
    {
        base.OnIdle();
        // The timer of the original, read on the idle passes: the close runs on the screen's own thread, not a timer thread.
        if (_shown.Elapsed >= DisplayTime)
        {
            Close();
        }
    }

    /// <summary>
    /// Closes once. Esc closes the splash at once and the timer closes it again later; the second close must not run the close of the
    /// dialog again (it would pop the focus of whatever dialog had been opened since).
    /// </summary>
    public override void Close()
    {
        if (!BeginClose()) return;
        if (Interlocked.Exchange(ref _isClosed, 1) == 1)
        {
            return;
        }
        _sixelOverlay?.Hide(this);
        base.Close();
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);

        if (ViewSize.IsEmpty)
        {
            return;
        }

        ColorScheme colorScheme = ThemeService.CurrentColorScheme;
        DrawProtocols(buffer, colorScheme);

        if (_sixelOverlay is null || _logoSixel is null)
        {
            return;
        }

        int x = (int)AbsolutePosition.X + 1 + Math.Max(0, ((int)ViewSize.Width - 2 - _logoColumns) / 2);
        int y = (int)AbsolutePosition.Y + 1;
        var blank = new ConxelString(new string(' ', _logoColumns), colorScheme.Foreground, colorScheme.Background);
        for (int row = 0; row < LogoRows; row++)
        {
            buffer.Write(ZOrder, new Position((uint)x, (uint)(y + row)), new Size(_logoColumns, 1), blank);
        }

        _sixelOverlay.Show(this, x, y, _logoColumns, LogoRows, _logoSixel, colorScheme.Background);
    }

    /// <summary>
    /// The terminal protocols in use, in two columns: the name, then on (green) or off (grey). Drawn in the six rows of
    /// <c>ProtocolRows</c>, under the heading.
    /// </summary>
    private void DrawProtocols(IBuffer buffer, ColorScheme colorScheme)
    {
        int x = (int)ProtocolRows.AbsolutePosition.X;
        int y = (int)ProtocolRows.AbsolutePosition.Y;
        int inner = (int)ViewSize.Width - 2;
        string on = UiText.Get("Splash.StateOn", "on");
        string off = UiText.Get("Splash.StateOff", "off");
        int stateWidth = Math.Max(on.Length, off.Length);
        int columnWidth = inner / 2;
        int nameWidth = columnWidth - stateWidth - 2;

        IReadOnlyList<TerminalProtocolState> protocols = TerminalProtocols.Current();
        for (int i = 0; i < protocols.Count; i++)
        {
            int column = i % 2;
            int row = i / 2;
            TerminalProtocolState protocol = protocols[i];
            int cellX = x + column * columnWidth + 1;
            string name = (protocol.Name.Length > nameWidth ? protocol.Name[..nameWidth] : protocol.Name).PadRight(nameWidth + 1);
            string state = (protocol.IsEnabled ? on : off).PadRight(stateWidth);
            buffer.Write(ZOrder, new Position((uint)cellX, (uint)(y + row)), new Size(name.Length, 1),
                new ConxelString(name, colorScheme.Foreground, colorScheme.Background));
            buffer.Write(ZOrder, new Position((uint)(cellX + name.Length), (uint)(y + row)), new Size(state.Length, 1),
                new ConxelString(state, protocol.IsEnabled ? Color.Green : Color.DarkGray, colorScheme.Background));
        }
    }
}
