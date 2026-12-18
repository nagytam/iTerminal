using iConsole.Commands;
using iConsole.Buffers;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using Microsoft.Extensions.DependencyInjection;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+F1: the folder selector. Its layout is in <c>FolderSelectorDialog.xaml</c>.</summary>
public sealed partial class FolderSelectorDialog : XamlDialog
{
    private readonly Action<Url> _go;
    private readonly IServiceProvider _services;
    private readonly IThemeService _theme;
    private readonly Action _browse;

    public FolderSelectorDialog(IThemeService themeService, IServiceProvider services, FolderSelectorModel model, Action<Url> go, Action browse)
        : base("Folder Selector", themeService)
    {
        ViewModel = model;
        _go = go;
        _browse = browse;
        _services = services;
        _theme = themeService;
        InitializeComponent(services, ViewModel);
        AddButton.Title = "Add to favourites";
        AddButton.Command = new FavouriteCommand("Add to favourites", () => { ViewModel.AddFavourite(); return Task.CompletedTask; }, () => true);
        DeleteButton.Title = "Delete favourite";
        DeleteButton.Command = new FavouriteCommand("Delete favourite", () => { ViewModel.AskRemove(); return Task.CompletedTask; }, () => ViewModel.Rows.Count > 0);
        SelectButton.Title = "Select favourite";
        SelectButton.Command = new FavouriteCommand("Select favourite", SelectFavouriteAsync, () => ViewModel.Rows.Count > 0);
        GoButton.Command = new FavouriteCommand("Go", () => { PressGo(); return Task.CompletedTask; }, () => true);
        NewServerButton.Title = "New server…";
        NewServerButton.Command = new FavouriteCommand("New server…", AddServerAsync, () => ViewModel.IsServersPage);
        RefreshPage();
    }

    /// <summary>The page's button and its title: they change with the page, so they are set when the page is shown.</summary>
    private void RefreshPage() => GoButton.Title = ViewModel.GoTitle;

    /// <summary>Enter on a page with no favourite: goes to the folder or host the page names, or opens the network browser.</summary>
    private void PressGo()
    {
        if (ViewModel.WantsNetworkBrowser)
        {
            Close();
            _browse();
        }
        else if (ViewModel.Validate() is { } url)
        {
            Close();
            _go(url);
        }
    }

    /// <summary>One of the favourite buttons: it runs the same action as its key.</summary>
    private sealed class FavouriteCommand(string title, Func<Task> run, Func<bool> enabled) : Command
    {
        public override string Title => title;

        public override bool CanExecute() => enabled();

        public override Task ExecuteAsync(object? args) => run();
    }

    /// <summary>N on the FTP/SFTP page, or its button: shows the add-a-server form over the selector.</summary>
    private async Task AddServerAsync()
    {
        var form = new ConnectionFormModel(_services.GetRequiredService<iTerminal.Application.Services.Remote.IRemoteConnectionService>(), null);
        await ShowDialogAsync(new ConnectionFormDialog(_theme, _services, form) { Saved = _ => ViewModel.Reload() });
    }

    /// <summary>Enter on a favourite: goes to it, as the key does.</summary>
    private Task SelectFavouriteAsync()
    {
        if (ViewModel.Validate() is { } url)
        {
            Close();
            _go(url);
        }
        return Task.CompletedTask;
    }

    public FolderSelectorModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => PlaceList;

    /// <summary>Eighty per cent of the screen, centred, as the original's selector is.</summary>
    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.8;

    /// <summary>The keys sit in the bottom border, as the original sets them.</summary>
    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var colors = ThemeService.CurrentColorScheme;
        GetColor(colors, GetVisualState(), out var foreground, out _);
        var footer = " " + string.Join(" " + iConsole.Display.Border.Vertical + " ",
            UiText.Get("FolderSelector.HintGo", "Enter go"),
            UiText.Get("FolderSelector.HintMove", "Up/Down move"),
            UiText.Get("FolderSelector.HintPage", "Ctrl+Up/Down page"),
            UiText.Get("FolderSelector.HintHelp", "F1 help"),
            UiText.Get("FolderSelector.HintCancel", "Esc:cancel")) + " ";
        BorderFooter.Draw(buffer, ZOrder, AbsolutePosition, ViewSize, colors, foreground, footer);
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints() => FolderSelectorModel.KeyHints;

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    private void FocusPage()
    {
        RefreshPage();
        if (ViewModel.IsBoxPage)
        {
            PathBox.SetFocus();
            PathBox.SelectAll();
        }
        else
        {
            PlaceList.SetFocus();
        }
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.Control != keyEvent.Alt && keyEvent.ConsoleKey is >= ConsoleKey.D0 and <= ConsoleKey.D8)
        {
            ViewModel.GoToPage(keyEvent.ConsoleKey - ConsoleKey.D0);
            FocusPage();
            return true;
        }
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Alt)
        {
            if (ViewModel.IsAsking)
            {
                ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
                return true;
            }
            // In the box the arrows move the text cursor, so there the pages take Ctrl.
            var pages = keyEvent.Control || !PathBox.IsFocused;
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.LeftArrow or ConsoleKey.RightArrow when pages:
                    ViewModel.Switch(keyEvent.ConsoleKey == ConsoleKey.LeftArrow ? -1 : 1);
                    FocusPage();
                    return true;
                // As the original: Ctrl+Up and Ctrl+Down move along the strip of pages, and a plain Up or Down stays in the page's list.
                case ConsoleKey.UpArrow or ConsoleKey.DownArrow when keyEvent.Control:
                    ViewModel.Switch(keyEvent.ConsoleKey == ConsoleKey.UpArrow ? -1 : 1);
                    FocusPage();
                    return true;
                case ConsoleKey.Tab when PathBox.IsFocused && !keyEvent.Shift && !keyEvent.Control && ViewModel.Complete():
                    return true;
                case ConsoleKey.Enter when ViewModel.WantsNetworkBrowser:
                    Close();
                    _browse();
                    return true;
                case ConsoleKey.Enter:
                case ConsoleKey.G when keyEvent.Control && ViewModel.IsBoxPage:
                case ConsoleKey.C when keyEvent.Control && ViewModel.IsSshPage:
                    PressGo();
                    return true;
                // N (and Ins, which the page has always taken) adds a server on the FTP/SFTP page. Ctrl+A and Ctrl+D add and remove a favourite,
                // as the original's keys do.
                case ConsoleKey.N when !PathBox.IsFocused && !keyEvent.Control && ViewModel.IsServersPage:
                case ConsoleKey.Insert when !PathBox.IsFocused && ViewModel.IsServersPage:
                    await AddServerAsync();
                    return true;
                case ConsoleKey.A when !PathBox.IsFocused && keyEvent.Control && ViewModel.IsFavouritesPage:
                    ViewModel.AddFavourite();
                    return true;
                case ConsoleKey.D when !PathBox.IsFocused && keyEvent.Control && ViewModel.IsFavouritesPage:
                    ViewModel.AskRemove();
                    return true;
                case ConsoleKey.Spacebar when !PathBox.IsFocused:
                    ViewModel.Expand();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
