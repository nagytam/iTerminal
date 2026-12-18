using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+Shift+F10: system settings. Its layout is in <c>SystemSettingsDialog.xaml</c>.</summary>
public sealed partial class SystemSettingsDialog : XamlDialog
{
    public SystemSettingsDialog(IThemeService themeService, IServiceProvider services, SystemSettingsModel model)
        : base("System Settings", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public SystemSettingsModel ViewModel { get; }

    /// <summary>
    /// The frame is drawn in its normal colours, as the original's is: the list takes the keyboard, and a frame that counts the focused
    /// child as its own focus would draw in the focused colour.
    /// </summary>
    public override iConsole.Data.VisualState GetVisualState() => iConsole.Data.VisualState.Normal;

    protected override iConsole.Controls.IControl? InitialFocus => SettingList;

    /// <summary>The value box is drawn disabled, as the original's is, until a value is typed in it.</summary>
    public override async Task ShowAsync()
    {
        await base.ShowAsync();
        ValueBox.IsEnabled = false;
    }

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(100, Parent.ViewSize.Width), Math.Min(30, Parent.ViewSize.Height));

    /// <summary>The keys of the section are written into the bottom border, as the original does; the key bar at the foot of the screen lists all.</summary>
    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var colorScheme = ThemeService.CurrentColorScheme;
        var width = (int)ViewSize.Width;
        if (width < 6)
        {
            return;
        }
        var footer = " " + ViewModel.BorderHints + " ";
        var bottom = Border.BottomLeft + Border.Horizontal.Repeat(width - 2) + Border.BottomRight;
        var line = new ConxelString(StringHelper.AlignCenter(bottom, footer.FitHints(width - 4)), colorScheme.Foreground, colorScheme.Background);
        buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + ViewSize.Height - 1), new Size(line.Count, 1), line);
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints() => SystemSettingsModel.KeyHints;

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            if (ViewModel.IsAsking)
            {
                ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
                return true;
            }
            if (ValueBox.IsFocused)
            {
                // Enter submits the typed value and Esc leaves the box; every other key is typing.
                if (keyEvent.ConsoleKey is ConsoleKey.Enter or ConsoleKey.Escape)
                {
                    if (keyEvent.ConsoleKey == ConsoleKey.Enter)
                    {
                        ViewModel.Submit();
                    }
                    ValueBox.IsEnabled = false;
                    SettingList.SetFocus();
                    return true;
                }
                return await base.HandleKeyEventAsync(keyEvent);
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.LeftArrow:
                    ViewModel.Switch(-1);
                    return true;
                case ConsoleKey.RightArrow:
                    ViewModel.Switch(1);
                    return true;
                case ConsoleKey.Enter when ViewModel.Edit():
                case ConsoleKey.Insert when ViewModel.Add():
                    ValueBox.IsEnabled = true;
                    ValueBox.SetFocus();
                    ValueBox.SelectAll();
                    return true;
                case ConsoleKey.Enter:
                    return true;
                case ConsoleKey.Delete:
                    ViewModel.AskRemove();
                    return true;
                case ConsoleKey.S:
                    ViewModel.ToggleScope();
                    return true;
                case ConsoleKey.F5:
                    ViewModel.Load();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
