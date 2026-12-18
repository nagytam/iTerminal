using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.Checksums;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Shift+Alt+F3: creates or verifies a hash manifest. Its layout is in <c>ManifestDialog.xaml</c>.</summary>
public sealed partial class ManifestDialog : XamlDialog
{
    private readonly Action<string> _finished;
    private bool _wasBusy;

    public ManifestDialog(IThemeService themeService, IServiceProvider services, ManifestModel model, Action<string> finished)
        : base("Hash manifest", themeService)
    {
        ViewModel = model;
        _finished = finished;
        InitializeComponent(services, ViewModel);
        // The rows' colours as the original's list shows them: OK green, extra yellow, the rest (changed, missing, unreadable) the error colour.
        RowList.ItemForeground = row => row.Status switch
        {
            ManifestStatus.Ok => Color.Green,
            ManifestStatus.Extra => Color.Yellow,
            _ => ThemeService.CurrentColorScheme.Error,
        };
    }

    public ManifestModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => AlgorithmBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(110, Parent.ViewSize.Width), Math.Min(34, Parent.ViewSize.Height));

    /// <summary>The key hints on the bottom border, centred, as the original's dialog frame shows them.</summary>
    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var colorScheme = ThemeService.CurrentColorScheme;
        GetColor(colorScheme, GetVisualState(), out var foreground, out _);
        var width = (int)ViewSize.Width;
        var hints = string.Join("  ", GetKeyHints().Select(hint => $"{hint.Key}:{hint.Description}"));
        var footer = (" " + hints + " ").FitHints(Math.Max(0, width - 4));
        var bottom = Border.BottomLeft + Border.Horizontal.Repeat(width - 2) + Border.BottomRight;
        var bottomLine = new ConxelString(StringHelper.AlignCenter(bottom, footer), foreground, colorScheme.Background);
        buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + ViewSize.Height - 1), new Size(bottomLine.Count, 1), bottomLine);
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("F2", "Create the manifest");
        yield return ("F3", "Verify against a manifest");
        yield return ("Esc", "Stop a running check, or close");
    }

    public override void OnIdle()
    {
        ViewModel.Tick();
        if (_wasBusy && !ViewModel.IsBusy)
        {
            _finished(ViewModel.Status);
        }
        _wasBusy = ViewModel.IsBusy;
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Cancel();
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.F2:
                    ViewModel.Create();
                    return true;
                case ConsoleKey.F3:
                    ViewModel.Verify();
                    return true;
                case ConsoleKey.Escape when ViewModel.Cancel():
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
