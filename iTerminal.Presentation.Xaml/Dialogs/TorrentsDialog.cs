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
        : base("BitTorrent", themeService)
    {
        ViewModel = model;
        _open = open;
        InitializeComponent(services, ViewModel);
        FormPanel.IsVisible = false;
    }

    private bool? _formShown;

    /// <summary>The add form takes the place of the list while it is open, as the original's add mode does.</summary>
    private void SyncForm()
    {
        bool open = ViewModel.Adding;
        if (open == _formShown && FormPanel.IsVisible == open)
        {
            return;
        }
        _formShown = open;
        FormPanel.IsVisible = open;
        TorrentList.IsVisible = !open;
        ColumnLine.IsVisible = !open;
        HeaderLine.IsVisible = !open;
        SavedLine.IsVisible = !open;
        ProgressLine.IsVisible = !open;
        if (!open)
        {
            TorrentList.SetFocus();
        }
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (ViewModel.Adding)
        {
            yield return ("Enter", "Add the torrent");
            yield return ("Tab", "Next field");
            yield return ("Esc", "Back to the list");
            yield break;
        }
        yield return ("Up/Down", "Choose a torrent");
        yield return ("A / N", "Add a magnet link or .torrent");
        yield return ("Space", "Pause or resume");
        yield return ("D/Delete", "Remove the torrent (asks first)");
        yield return ("O", "Open the save folder in the active panel");
        yield return ("Esc", "Close");
    }

    public TorrentsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => TorrentList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(100, Parent.ViewSize.Width), Math.Min(24, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        SyncForm();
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
                    ViewModel.CloseAdd();
                    SyncForm();
                    return true;
                }
                if (keyEvent.ConsoleKey == ConsoleKey.Enter)
                {
                    if (ViewModel.Add())
                    {
                        SyncForm();
                    }
                    return true;
                }
                return await base.HandleKeyEventAsync(keyEvent);
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.A or ConsoleKey.N:
                    ViewModel.OpenAdd();
                    SyncForm();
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
