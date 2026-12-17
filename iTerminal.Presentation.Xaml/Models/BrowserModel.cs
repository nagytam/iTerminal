using System.Net;
using iTerminal.Application.Services.Web;
using iTerminal.Presentation.Model.Web;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>The web browser page's state over the browser model the original window uses: tabs, history, bookmarks, forms and saving.</summary>
public sealed class BrowserModel : ObservableModel
{
    /// <summary>The key hints, in the key bar as the original shows them.</summary>
    public static readonly (string Key, string Description)[] KeyHints =
    [
        ("F1", "Help"), ("Ctrl+L", "Address"), ("Tab", "Links"), ("Enter", "Open"), ("Backspace", "Back"),
        ("Ctrl+T / Ctrl+W", "New or close tab"), ("Ctrl+D", "Mark"), ("F2 / F4", "Bookmarks and lists"), ("Esc", "Close"),
    ];

    /// <summary>The title of the page in the active tab, for the dialog's title.</summary>
    public string PageTitle => Tab.Title;

    private readonly WebBrowserModel _browser;
    private string _tabs = string.Empty;
    private string _address = string.Empty;
    private string _status = string.Empty;

    internal BrowserModel(WebBrowserModel browser)
    {
        _browser = browser;
        // Coming back shows the tabs as they were left.
        if (_browser.Active.Current is null && !_browser.Active.IsLoading)
        {
            _ = _browser.NavigateAsync(_browser.Active, _browser.Store.Home);
        }
    }

    internal WebTab Tab => _browser.Active;

    public string Tabs { get => _tabs; private set => Set(ref _tabs, value); }

    public string Address { get => _address; private set => Set(ref _address, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public void Tick(int width)
    {
        if (width > 0)
        {
            WebBrowserModel.EnsureLayout(Tab, width);
        }
        var tabs = _browser.Tabs;
        Tabs = " " + string.Join("  ", tabs.Select((tab, i) => $"{i + 1} {Short(tab.Title)}")) + "  +";
        // The toolbar as the original draws it: back, forward, reload, bookmark, then the address in a box.
        string box = Tab.Url;
        int inner = Math.Max(0, width - 16);
        Address = $"◀  ▶  ⟳  ☆ [{box.PadRight(inner)}]";
        lock (Tab.Sync)
        {
            Status = Tab.IsLoading ? $"Loading {Tab.LoadingUrl}…"
                : Tab.Message.Length > 0 ? Tab.Message
                : Tab.Current is { } entry ? $"{entry.Status} {entry.StatusText}".Trim() : string.Empty;
        }
    }

    public void Go(string input)
    {
        if (input.Trim().Length > 0)
        {
            _ = _browser.NavigateAsync(Tab, input);
        }
    }

    public void Back() => _browser.GoBack(Tab);

    public void Forward() => _browser.GoForward(Tab);

    public void Home() => _ = _browser.NavigateAsync(Tab, _browser.Store.Home);

    public void Reload() => _ = _browser.ReloadAsync(Tab);

    public void Stop() => WebBrowserModel.Stop(Tab);

    public bool IsLoading => Tab.IsLoading;

    public void NewTab() => _ = _browser.NavigateAsync(_browser.NewTab(), _browser.Store.Home);

    public void CloseTab() => _browser.CloseTab(_browser.ActiveIndex);

    public void NextTab(int step) => _browser.SelectNext(step);

    public void Bookmark()
    {
        var url = Tab.Url;
        if (url.Length > 0)
        {
            WebBrowserModel.Say(Tab, _browser.Store.ToggleBookmark(url, Tab.Title) ? "Bookmarked." : "Bookmark removed.");
        }
    }

    /// <summary>The bookmarks or the visited pages, as a page of links.</summary>
    public void List(bool bookmarks)
    {
        var entries = bookmarks ? _browser.Store.Bookmarks : _browser.Store.History;
        var title = bookmarks ? "Bookmarks" : "History";
        var links = string.Concat(entries.Select(entry =>
            $"<li><a href=\"{WebUtility.HtmlEncode(entry.Url)}\">{WebUtility.HtmlEncode(entry.Title.Length > 0 ? entry.Title : entry.Url)}</a></li>"));
        var html = $"<title>{title}</title><h1>{title}</h1><ul>{links}</ul>{(entries.Count == 0 ? "<p>Nothing here yet.</p>" : string.Empty)}";
        _ = _browser.OpenAsync(Tab, new WebFetchRequest("data:text/html;charset=utf-8," + Uri.EscapeDataString(html)));
    }

    public void ToggleSource()
    {
        var tab = Tab;
        lock (tab.Sync)
        {
            tab.ShowSource = !tab.ShowSource;
            tab.LayoutWidth = 0;
            tab.Touch();
        }
    }

    public void Save()
    {
        try
        {
            WebBrowserModel.Say(Tab, $"Saved to {_browser.Save(Tab)}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            WebBrowserModel.Say(Tab, exception.Message);
        }
    }

    public void Move(bool forward, int height) => Tab.MoveFocus(forward, height);

    public void Scroll(int lines, int height) => Tab.ScrollBy(lines, height);

    /// <summary>Scrolls to the next line containing the text, from the line after the top one.</summary>
    public void Find(string text, int height)
    {
        if (text.Length == 0 || Tab.Page is not { } page)
        {
            return;
        }
        for (var step = 1; step <= page.Lines.Count; step++)
        {
            var at = (Tab.Scroll + step) % page.Lines.Count;
            if (page.Lines[at].Text.Contains(text, StringComparison.CurrentCultureIgnoreCase))
            {
                Tab.ScrollTo(at, height);
                return;
            }
        }
        WebBrowserModel.Say(Tab, $"\"{text}\" is not on this page.");
    }

    /// <summary>Enter on the focused item: follows a link, toggles or submits a control. Returns a field whose text is to be asked for.</summary>
    internal WebField? Activate(bool newTab)
    {
        var tab = Tab;
        if (tab.FocusedWebItem is not { } item)
        {
            return null;
        }
        if (!item.IsField)
        {
            _ = _browser.OpenLinkAsync(tab, item.Id, newTab);
            return null;
        }
        if (WebBrowserModel.FieldOf(tab, item) is not { Disabled: false } field)
        {
            return null;
        }
        switch (field.Kind)
        {
            case WebFieldKind.Checkbox or WebFieldKind.Radio:
                WebBrowserModel.Toggle(tab, field);
                break;
            case WebFieldKind.Reset:
                WebBrowserModel.ResetForm(tab, field);
                break;
            case WebFieldKind.Submit or WebFieldKind.Button:
                _ = _browser.SubmitAsync(tab, field);
                break;
            default:
                if (field.Options.Count > 0)
                {
                    WebBrowserModel.CycleOption(tab, field, 1);
                    break;
                }
                return field.ReadOnly ? null : field;
        }
        return null;
    }

    internal void SetValue(WebField field, string value) => WebBrowserModel.SetValue(Tab, field, value);

    private static string Short(string title) => title.Length > 18 ? title[..17] + "…" : title;
}
