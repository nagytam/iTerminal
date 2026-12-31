using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>A game. Its layout is in <c>GameDialog.xaml</c>.</summary>
public sealed partial class GameDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints() => ViewModel.KeyHints;

    public GameDialog(IThemeService themeService, IServiceProvider services, GameModel model, string title)
        : base(title, themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        Board.CanFocus = true;
    }

    public GameModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => Board;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Dispose();
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            // Esc answers "no" to the new-game question; only the next one closes the window.
            if (keyEvent.ConsoleKey == ConsoleKey.Escape && ViewModel.IsAsking)
            {
                ViewModel.KeepGame();
                return true;
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.LeftArrow:
                    ViewModel.Move(-1, 0);
                    return true;
                case ConsoleKey.RightArrow:
                    ViewModel.Move(1, 0);
                    return true;
                case ConsoleKey.UpArrow:
                    ViewModel.Move(0, -1);
                    return true;
                case ConsoleKey.DownArrow:
                    ViewModel.Move(0, 1);
                    return true;
                case ConsoleKey.Enter or ConsoleKey.Spacebar:
                    ViewModel.Activate();
                    return true;
            }
            if (keyEvent.ConsoleKey != ConsoleKey.Escape && !char.IsControl(keyEvent.KeyChar) && ViewModel.Type(keyEvent.KeyChar))
            {
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
