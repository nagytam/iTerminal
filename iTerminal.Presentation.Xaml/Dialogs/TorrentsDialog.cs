using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+Shift+F1: the BitTorrent manager. Its layout is in <c>TorrentsDialog.xaml</c>.</summary>
public sealed partial class TorrentsDialog : XamlDialog
{
    private readonly Action<string> _open;

    public TorrentsDialog(IThemeService themeService, IServiceProvider services, TorrentsModel model, Action<string> open)
        : base("BitTorrent manager", themeService)
    {
        ViewModel = model;
        _open = open;
        InitializeComponent(services, ViewModel);
    }

    public TorrentsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => TorrentList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width, Math.Min(18, Parent.ViewSize.Height));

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
                ViewModel.Answer(keyEvent.KeyChar);
                return true;
            }
            if (SourceBox.IsFocused || FolderBox.IsFocused)
            {
                if (keyEvent.ConsoleKey == ConsoleKey.Escape)
                {
                    TorrentList.SetFocus();
                    return true;
                }
                if (keyEvent.ConsoleKey == ConsoleKey.Enter)
                {
                    if (ViewModel.Add())
                    {
                        TorrentList.SetFocus();
                    }
                    return true;
                }
                return await base.HandleKeyEventAsync(keyEvent);
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.A or ConsoleKey.N:
                    SourceBox.SetFocus();
                    return true;
                case ConsoleKey.Spacebar:
                    ViewModel.PauseOrResume();
                    return true;
                case ConsoleKey.D or ConsoleKey.Delete:
                    ViewModel.AskRemove();
                    return true;
                case ConsoleKey.O when ViewModel.Current is { } row:
                    Close();
                    _open(row.Item.SavePath);
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
