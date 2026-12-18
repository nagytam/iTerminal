using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Command > Compare files: two files side by side. Its layout is in <c>FileDiffDialog.xaml</c>.</summary>
public sealed partial class FileDiffDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("N/P", "Jump to the next or previous difference");
        yield return ("W", "Ignore white space");
        yield return ("C", "Ignore letter case");
        yield return ("F4", "Switch between the text and the hex view");
    }

    public FileDiffDialog(IThemeService themeService, IServiceProvider services, string left, string right)
        : base("Compare files", themeService)
    {
        ViewModel = new FileDiffModel(left, right);
        InitializeComponent(services, ViewModel);
        ViewModel.Start();
    }

    public FileDiffModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => RowList;

    /// <summary>The original's size: centred, two columns in from each side of the screen, and one row in from the top and the bottom.</summary>
    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Clamp((int)Parent.ViewSize.Width - 4, 60, 220), Math.Clamp((int)Parent.ViewSize.Height - 2, 12, 60));

    protected override void DrawChrome(iConsole.Buffers.IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var colorScheme = ThemeService.CurrentColorScheme;
        GetColor(colorScheme, GetVisualState(), out var foreground, out _);
        BorderFooter.Draw(buffer, ZOrder, AbsolutePosition, ViewSize, colorScheme, foreground, ViewModel.Footer((int)ViewSize.Width - 4));
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        if (RowList.ViewSize.Width > 0)
        {
            ViewModel.Width = (int)RowList.ViewSize.Width;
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
                case ConsoleKey.N:
                    ViewModel.Jump(next: true);
                    return true;
                case ConsoleKey.P:
                    ViewModel.Jump(next: false);
                    return true;
                case ConsoleKey.W:
                    ViewModel.ToggleWhitespace();
                    return true;
                case ConsoleKey.C:
                    ViewModel.ToggleCase();
                    return true;
                case ConsoleKey.F4:
                    ViewModel.ToggleHex();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
