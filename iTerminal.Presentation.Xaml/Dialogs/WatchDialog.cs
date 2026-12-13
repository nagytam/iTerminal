using iConsole.Data;
using iConsole.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+Shift+T: the world clock, alarms, stopwatch and timers. Its layout is in <c>WatchDialog.xaml</c>.</summary>
public sealed partial class WatchDialog : FormXamlDialog
{
    public WatchDialog(IThemeService themeService, IServiceProvider services, WatchModel model)
        : base("Watch", themeService)
    {
        ViewModel = model;
        ViewModel.Tick();
        InitializeComponent(services, ViewModel);
    }

    public WatchModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => RowList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(76, Parent.ViewSize.Width), Math.Min(20, Parent.ViewSize.Height));

    /// <summary>Enter in the box adds what it holds; the dialog stays open.</summary>
    public override bool Accept()
    {
        if (EntryBox.IsFocused && ViewModel.Add())
        {
            RowList.SetFocus();
        }
        return false;
    }

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !EntryBox.IsFocused)
        {
            if (ViewModel.IsAsking && keyEvent.ConsoleKey != ConsoleKey.Escape)
            {
                ViewModel.Answer(keyEvent.ConsoleKey == ConsoleKey.Y);
                return true;
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.LeftArrow:
                    ViewModel.Switch(-1);
                    return true;
                case ConsoleKey.RightArrow:
                    ViewModel.Switch(1);
                    return true;
                case ConsoleKey.Spacebar:
                    ViewModel.Toggle();
                    return true;
                case ConsoleKey.L:
                    ViewModel.Lap();
                    return true;
                case ConsoleKey.R:
                    ViewModel.Restart();
                    return true;
                case ConsoleKey.Delete:
                    ViewModel.AskRemove();
                    return true;
                case ConsoleKey.N or ConsoleKey.Insert when ViewModel.Page != WatchPage.Stopwatch:
                    EntryBox.SetFocus();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
