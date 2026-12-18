using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+S: the web browser. Its layout is in <c>BrowserDialog.xaml</c>.</summary>
public sealed partial class BrowserDialog : XamlDialog
{
    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;

    public BrowserDialog(IThemeService themeService, IServiceProvider services, BrowserModel model)
        : base("Web Browser", themeService)
    {
        _theme = themeService;
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        PageView.CanFocus = true;
    }

    public BrowserModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => PageView;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override IEnumerable<(string Key, string Description)> GetKeyHints() => BrowserModel.KeyHints;

    private int PageHeight => Math.Max(1, (int)PageView.ViewSize.Height);

    public override void OnIdle()
    {
        ViewModel.Tick((int)PageView.ViewSize.Width, PageHeight);
        // The original's title names the page: "Web Browser — <page title>".
        string title = $"Web Browser — {ViewModel.PageTitle}";
        if (Title != title)
        {
            Title = title;
        }
        PageView.Show(ViewModel.Tab);
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && await HandleAsync(keyEvent))
        {
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    private async Task<bool> HandleAsync(KeyEvent key)
    {
        var page = PageHeight;
        if (key.Control)
        {
            switch (key.ConsoleKey)
            {
                case ConsoleKey.L:
                    await PromptAsync("Address or search", ViewModel.Address, ViewModel.Go);
                    return true;
                case ConsoleKey.F:
                    await PromptAsync("Find in the page", string.Empty, text => ViewModel.Find(text, PageHeight));
                    return true;
                case ConsoleKey.T:
                    ViewModel.NewTab();
                    return true;
                case ConsoleKey.W:
                    ViewModel.CloseTab();
                    return true;
                case ConsoleKey.D:
                    ViewModel.Bookmark();
                    return true;
                case ConsoleKey.R:
                    ViewModel.Reload();
                    return true;
                case ConsoleKey.Tab or ConsoleKey.PageDown:
                    ViewModel.NextTab(1);
                    return true;
                case ConsoleKey.PageUp:
                    ViewModel.NextTab(-1);
                    return true;
                case ConsoleKey.Enter:
                    await ActivateAsync(newTab: true);
                    return true;
                default:
                    return false;
            }
        }
        switch (key.ConsoleKey)
        {
            case ConsoleKey.Escape when ViewModel.IsLoading:
                ViewModel.Stop();
                return true;
            case ConsoleKey.Tab:
                ViewModel.Move(!key.Shift, page);
                return true;
            case ConsoleKey.Enter:
                await ActivateAsync(newTab: false);
                return true;
            case ConsoleKey.UpArrow:
                ViewModel.Scroll(-1, page);
                return true;
            case ConsoleKey.DownArrow:
                ViewModel.Scroll(1, page);
                return true;
            case ConsoleKey.PageUp:
                ViewModel.Scroll(-page, page);
                return true;
            case ConsoleKey.PageDown:
                ViewModel.Scroll(page, page);
                return true;
            case ConsoleKey.Spacebar:
                ViewModel.Scroll(key.Shift ? -page : page, page);
                return true;
            case ConsoleKey.Home when key.Alt:
                ViewModel.Home();
                return true;
            case ConsoleKey.Backspace when key.Shift:
            case ConsoleKey.RightArrow when key.Alt:
                ViewModel.Forward();
                return true;
            case ConsoleKey.Backspace:
            case ConsoleKey.LeftArrow when key.Alt:
                ViewModel.Back();
                return true;
            case ConsoleKey.F2:
                ViewModel.List(bookmarks: true);
                return true;
            case ConsoleKey.F4:
                ViewModel.List(bookmarks: false);
                return true;
            case ConsoleKey.F5:
                ViewModel.Reload();
                return true;
            case ConsoleKey.F6:
                await PromptAsync("Address or search", ViewModel.Address, ViewModel.Go);
                return true;
            case ConsoleKey.F7:
                ViewModel.Save();
                return true;
            case ConsoleKey.F9:
                ViewModel.ToggleSource();
                return true;
            default:
                return false;
        }
    }

    private async Task ActivateAsync(bool newTab)
    {
        if (ViewModel.Activate(newTab) is { } field)
        {
            await PromptAsync(field.Label.Length > 0 ? field.Label : "Text", field.Value, value => ViewModel.SetValue(field, value));
        }
    }

    private Task PromptAsync(string label, string text, Action<string> accept) =>
        ShowDialogAsync(new PromptDialog(_theme, _services, "Web Browser", new PromptModel(label, text), accept));
}
