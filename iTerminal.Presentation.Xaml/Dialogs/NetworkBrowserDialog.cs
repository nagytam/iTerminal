using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Controls;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Shift+Alt+F8: the network browser. The host list has the focus: Enter connects to a saved connection, or fills the form for a host the
/// scan found and moves to it; the form's Enter connects. D deletes a saved connection after a y, R scans again. The password is read from
/// its box and never kept in the model. Its layout is in <c>NetworkBrowserDialog.xaml</c>.
/// </summary>
public sealed partial class NetworkBrowserDialog : XamlDialog
{
    private readonly Action<Url> _open;

    public NetworkBrowserDialog(IThemeService themeService, IServiceProvider services, NetworkBrowserModel model, Action<Url> open)
        : base("Network Browser", themeService)
    {
        ViewModel = model;
        _open = open;
        InitializeComponent(services, ViewModel);
        FormPanel.IsVisible = false;
        ViewModel.Scan();
    }

    private bool? _formShown;

    /// <summary>Shows the form while the model has a host to fill it for; when it goes, the focus returns to the list.</summary>
    private void SyncForm()
    {
        bool show = ViewModel.ShowForm;
        if (show == _formShown && FormPanel.IsVisible == show)
        {
            return;
        }
        _formShown = show;
        FormPanel.IsVisible = show;
        HostList.IsVisible = !show;
        if (!show)
        {
            HostList.SetFocus();
        }
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (ViewModel.ShowForm)
        {
            yield return ("Enter", "Connect");
            yield return ("Esc", "Back");
            yield break;
        }
        yield return ("Enter", "Connect");
        yield return ("r", "Rescan");
        yield return ("d", "Delete saved");
        yield return ("Esc", "Close");
    }

    public NetworkBrowserModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => HostList;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.9;

    // As the original: the heading, the host count, the list, and on the bottom line the status beside the keys.
    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        if (Parent is not null)
        {
            CenterInParent(Parent.ViewSize * 0.9);
        }

        var width = (int)ViewSize.Width;
        var height = (int)ViewSize.Height;
        Surface.Place(HeadingLine, 1, 1, Math.Max(1, width - 2), 1);
        Surface.Place(HostsHeadingLine, 1, 2, Math.Max(1, width - 2), 1);
        Surface.Place(HostList, 1, 3, Math.Max(1, width - 2), Math.Max(1, height - 5));
        HostList.ScrollableModel.ViewSize = HostList.ViewSize;
        Surface.Place(FormPanel, 1, 3, Math.Max(1, width - 2), 9);
        Surface.Place(StatusLine, 1, height - 2, Math.Max(1, width - 2), 1);
    }

    public override void OnIdle()
    {
        ViewModel.Tick();
        SyncForm();
        HeadingLine.Text = NetworkBrowserModel.Heading + (ViewModel.Scanning ? "  (scanning…)" : string.Empty);
        var hints = ViewModel.ShowForm
            ? "Tab:move  Enter:connect  Esc:back"
            : "Enter:connect  r:rescan  d:delete saved  Esc:close";
        StatusLine.Text = ViewModel.Status.Length == 0 ? hints : ViewModel.Status + "  │ " + hints;
        base.OnIdle();
    }

    public override void Close()
    {
        PassBox.Text = string.Empty;
        ViewModel.Dispose();
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        if (ViewModel.IsAsking && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            ViewModel.Answer(plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
            return true;
        }
        if (keyEvent.ConsoleKey == ConsoleKey.Escape && ViewModel.ShowForm && !ViewModel.IsAsking)
        {
            ViewModel.Back();
            SyncForm();
            return true;
        }
        if (plain && HostList.IsFocused)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter:
                    if (ViewModel.Choose() is { } saved)
                    {
                        Open(saved);
                    }
                    else if (ViewModel.Current is not null)
                    {
                        SyncForm();
                        UserBox.SetFocus();
                    }
                    return true;
                case ConsoleKey.D:
                    ViewModel.AskDelete();
                    return true;
                case ConsoleKey.R:
                    ViewModel.Scan();
                    return true;
                case ConsoleKey.L:
                    if (ViewModel.AskLogin())
                    {
                        SyncForm();
                        UserBox.SetFocus();
                    }
                    return true;
                case ConsoleKey.O:
                    ViewModel.AskLogout();
                    return true;
            }
        }
        if (plain && keyEvent.ConsoleKey == ConsoleKey.Enter && !HostList.IsFocused)
        {
            if (ViewModel.IsLoggingIn)
            {
                ViewModel.Login(PassBox.Text);
                PassBox.Text = string.Empty;
                HostList.SetFocus();
                return true;
            }
            if (ViewModel.Connect(PassBox.Text) is { } url)
            {
                Open(url);
            }
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    private void Open(Url url)
    {
        Close();
        _open(url);
    }
}
