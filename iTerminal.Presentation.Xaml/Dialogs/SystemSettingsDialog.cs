using iConsole.Data;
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

    protected override iConsole.Controls.IControl? InitialFocus => SettingList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(98, Parent.ViewSize.Width), Math.Min(24, Parent.ViewSize.Height));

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
