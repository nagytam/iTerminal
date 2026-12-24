using iTerminal.Application.Services.BackgroundStart;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Controls.ScrollBar;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Model;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Application.Helper;
using iTerminal.Presentation.Model;
using iTerminal.Domain.Model;
using System.Globalization;
using System.Net.NetworkInformation;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Controls;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>The network interfaces, refreshed while open, with the details of the selected one. Its layout is in <c>NetworkDialog.xaml</c>.</summary>
public sealed partial class NetworkDialog : XamlDialog
{
    internal static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(2);

    internal const int NameColumnWidth = 30;
    internal const int StatusColumnWidth = 12;
    internal const int AddressColumnWidth = 15;
    internal const int ChromeRows = 10;
    internal const int DetailLineCount = 5;

    // The columns are name, status, IPv4 and description, in that order; the description takes the width that is left.
    private const int NameColumn = 0;
    private const int StatusColumn = 1;
    private const int AddressColumn = 2;
    private const int ColumnCount = 4;
    private const int ColumnGaps = 3;
    private const int MinimumNameWidth = 8;
    private const int MinimumDescriptionWidth = 4;
    private const int CopyButtonWidth = 18;

    private readonly NetworkInfoModel _networkInfoModel;
    private readonly Models.INetworkInterfaceSource _source;
    private readonly ITimeProvider _time;
    private readonly IBackgroundStartService? _backgroundStart;
    private Label[] _detailLines = [];
    private readonly Button _copyButton;
    private readonly CloseButton _closeButton;

    // Written by the sampling worker under _gate, read on the UI thread.
    private readonly Lock _gate = new();
    private IReadOnlyList<NetworkInterfaceDetails> _latest = [];
    private int _latestVersion;
    private volatile bool _sampling;

    // A copy that failed on the clipboard, written by the clipboard's continuation and shown from OnIdle.
    private string? _copyFailure;

    // UI thread only.
    private int _shownVersion;
    private bool _viewChanged;
    private long _lastSampleStarted = -1;
    private int _sortColumn = NameColumn;
    private bool _sortDescending;
    private int _totalCount;
    private string _countText = string.Empty;
    // A message from the last command (copied, or why not), shown in place of the count until the next key.
    private string? _message;

    public NetworkDialog(
        IThemeService themeService,
        IServiceProvider services,
        NetworkInfoModel networkInfoModel,
        Models.INetworkInterfaceSource source,
        IBackgroundStartService? backgroundStart = null,
        ITimeProvider? time = null)
        : base(UiText.Get("Dialog.NetworkManager", "Network manager"), themeService)
    {
        _backgroundStart = backgroundStart;
        _networkInfoModel = networkInfoModel;
        _source = source;
        _time = time ?? new SystemTimeProvider();
        InitializeComponent(services);

        Filter.Label = UiText.Get("Field.Filter", "Filter");
        Filter.Placeholder = UiText.Get("Field.NetworkNameOrAddress", "name, status or address");
        Interfaces.EmptyText = UiText.Get("Network.Reading", " Reading the network interfaces…");
        Interfaces.SortColumn = _sortColumn;
        Interfaces.SortDescending = _sortDescending;
        // An interface that is not up is greyed, as its row was before it became a column.
        Interfaces.RowForeground = network => network.IsUp ? null : ThemeService.CurrentColorScheme.DisabledForeground;
        Interfaces.SortRequested += (_, column) => SortBy(column);
        Scroll.ScrollBarOrientation = Orientation.Vertical;
        Scroll.ScrollableModel = Interfaces.ScrollableModel;
        _detailLines = [Detail0, Detail1, Detail2, Detail3, Detail4];
        // Subscribed once, here: the filter only marks the view as changed, and the next idle pass rebuilds the rows.
        Filter.PropertyChanged += (_, _) => _viewChanged = true;
        _copyButton = new Button(UiText.Get("Button.CopyAddress", "Copy address"), new CopyAddressCommand(this), themeService);
        Board.Add(_copyButton);
        _closeButton = new CloseButton(themeService);
        Board.Add(_closeButton);
    }

    protected override iConsole.Controls.IControl? InitialFocus => Interfaces;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.9;


    internal NetworkInterfaceDetails? SelectedNetwork => Interfaces.SelectedRow;


    internal bool SamplesInBackground { get; set; } = true;



    public override void OnIdle()
    {
        base.OnIdle();

        long now = _time.MonotonicMilliseconds;
        if (SamplesInBackground && !_sampling && (_lastSampleStarted < 0 || now - _lastSampleStarted >= RefreshInterval.TotalMilliseconds))
        {
            StartSample(now);
        }

        int version;
        lock (_gate)
        {
            version = _latestVersion;
        }

        // Nothing is shown before the first sample lands, so the list does not flash "no interface" while it waits.
        if (version > 0 && (version != _shownVersion || _viewChanged))
        {
            _shownVersion = version;
            _viewChanged = false;
            Rebuild();
        }

        Interfaces.EmptyText = EmptyTextNow();

        if (Interlocked.Exchange(ref _copyFailure, null) is { } failure)
        {
            _message = string.Format(CultureInfo.CurrentCulture, UiText.Get("Network.CopyFailed", "Could not copy the address: {0}"), failure);
        }

        string summary = _message ?? _countText;
        if (Summary.Text != summary)
        {
            Summary.Text = summary;
        }

        UpdateDetails();
    }

    private string EmptyTextNow()
    {
        if (!_networkInfoModel.IsLoaded)
        {
            return UiText.Get("Network.Reading", " Reading the network interfaces…");
        }

        return _totalCount == 0
            ? UiText.Get("Network.None", " No network interfaces found.")
            : UiText.Get("Network.NoMatch", " No interface matches the filter.");
    }

    public override async Task ShowAsync()
    {
        // The interfaces are read when the manager is opened, or as configured (BackgroundStart.NetworkInfo).
        _backgroundStart?.Request(BackgroundServices.NetworkInfo);
        await base.ShowAsync();
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();

        if (Parent != null)
        {
            CenterInParent(Parent.ViewSize * 0.9);
        }

        // Row 1 is the filter; the table fills the rows down to the details; the details, the summary and the buttons take the bottom.
        Surface.Place(Filter, 1, 1, ViewSize.Width - 2, 1);
        Filter.ScrollableModel.ViewSize = Filter.ViewSize;

        int height = (int)ViewSize.Height;
        int tableHeight = Math.Max(4, height - ChromeRows);
        Surface.Place(Interfaces, 1, 2, ViewSize.Width - 2, tableHeight);
        // The table's own layout gives the body one row less than the header; the scroll bar follows the body.
        Interfaces.ScrollableModel.ViewSize = new Size(Interfaces.ViewSize.Width, Math.Max(1, Interfaces.ViewSize.Height - 1));
        ConfigureColumns();

        Surface.Place(Scroll, ViewSize.Width - 1, 2, 1, tableHeight);

        int detailsTop = height - 2 - DetailLineCount - 1;
        for (int line = 0; line < DetailLineCount; line++)
        {
            Surface.Place(_detailLines[line], 1, detailsTop + line, ViewSize.Width - 2, 1);
        }

        Surface.Place(Summary, 1, ViewSize.Height - 3, ViewSize.Width - 2, 1);
        Surface.Place(_copyButton, 1, ViewSize.Height - 2, CopyButtonWidth, 1);
        Surface.Place(_closeButton, CopyButtonWidth + 2, ViewSize.Height - 2, Math.Max(1, ViewSize.Width - CopyButtonWidth - 3), 1);
    }

    private void ConfigureColumns()
    {
        int width = (int)Interfaces.ViewSize.Width;
        int nameWidth = Math.Clamp(width / 3, MinimumNameWidth, NameColumnWidth);
        int descriptionWidth = Math.Max(MinimumDescriptionWidth, width - nameWidth - StatusColumnWidth - AddressColumnWidth - ColumnGaps);

        Interfaces.Columns.Clear();
        Interfaces.Columns.Add(new ColumnDefinition<NetworkInterfaceDetails>(UiText.Get("Network.Column.Name", "Name"), nameWidth, n => n.Name));
        Interfaces.Columns.Add(new ColumnDefinition<NetworkInterfaceDetails>(UiText.Get("Network.Column.Status", "Status"), StatusColumnWidth,
            n => NetworkStatusText.Of(n.Status)));
        Interfaces.Columns.Add(new ColumnDefinition<NetworkInterfaceDetails>(UiText.Get("Network.Column.Ipv4", "IPv4"), AddressColumnWidth,
            n => n.Ipv4Address ?? "-"));
        Interfaces.Columns.Add(new ColumnDefinition<NetworkInterfaceDetails>(UiText.Get("Network.Column.Description", "Description"), descriptionWidth,
            n => n.Description));
    }

    private void StartSample(long now)
    {
        _sampling = true;
        _lastSampleStarted = now;
        _ = Task.Run(() =>
        {
            try
            {
                Publish(ReadAll());
            }
            finally
            {
                _sampling = false;
            }
        });
    }

    private IReadOnlyList<NetworkInterfaceDetails> ReadAll() => _source.Read();

    private void Publish(IReadOnlyList<NetworkInterfaceDetails> interfaces)
    {
        lock (_gate)
        {
            _latest = interfaces;
            _latestVersion++;
        }
    }

    private void Rebuild()
    {
        IReadOnlyList<NetworkInterfaceDetails> latest;
        lock (_gate)
        {
            latest = _latest;
        }

        string filter = Filter.Text;
        List<NetworkInterfaceDetails> shown = [.. Sorted(latest.Where(n => n.Matches(filter)))];
        _totalCount = latest.Count;
        _countText = string.Format(CultureInfo.CurrentCulture, UiText.Get("Network.Shown", "{0} of {1} interfaces, {2} up"),
            shown.Count, latest.Count, latest.Count(n => n.IsUp));

        // The cursor stays on the same interface while it is listed; otherwise it keeps its row number, clamped.
        string? selectedName = Interfaces.SelectedRow?.Name;
        Interfaces.SortColumn = _sortColumn;
        Interfaces.SortDescending = _sortDescending;
        Interfaces.Rows.ReplaceAll(shown);

        long cursor = selectedName is not null ? shown.FindIndex(n => n.Name == selectedName) : -1;
        if (cursor < 0)
        {
            cursor = Math.Clamp(Interfaces.ScrollableModel.CursorPosition.Y, 0, Math.Max(0, shown.Count - 1));
        }

        Interfaces.ScrollableModel.CursorPosition.Y = cursor;
        Interfaces.ScrollableModel.ScrollToVisible();
    }

    private IEnumerable<NetworkInterfaceDetails> Sorted(IEnumerable<NetworkInterfaceDetails> networks) => _sortColumn switch
    {
        NameColumn => Order(networks, n => n.Name, StringComparer.CurrentCultureIgnoreCase),
        StatusColumn => Order(networks, n => NetworkStatusText.Of(n.Status), StringComparer.CurrentCultureIgnoreCase),
        AddressColumn => Order(networks, n => n.Ipv4SortKey()),
        _ => Order(networks, n => n.Description, StringComparer.CurrentCultureIgnoreCase),
    };

    private IEnumerable<NetworkInterfaceDetails> Order<TKey>(IEnumerable<NetworkInterfaceDetails> networks, Func<NetworkInterfaceDetails, TKey> key, IComparer<TKey>? comparer = null) =>
        _sortDescending
            ? networks.OrderByDescending(key, comparer).ThenBy(n => n.Name, StringComparer.CurrentCultureIgnoreCase)
            : networks.OrderBy(key, comparer).ThenBy(n => n.Name, StringComparer.CurrentCultureIgnoreCase);

    private void SortBy(int column)
    {
        if (column == _sortColumn)
        {
            _sortDescending = !_sortDescending;
        }
        else
        {
            _sortColumn = column;
            _sortDescending = false;
        }

        _viewChanged = true;
    }

    private void UpdateDetails()
    {
        IReadOnlyList<string> lines = DetailLines(Interfaces.SelectedRow);
        for (int line = 0; line < DetailLineCount; line++)
        {
            if (_detailLines[line].Text != lines[line])
            {
                _detailLines[line].Text = lines[line];
            }
        }
    }

    internal static IReadOnlyList<string> DetailLines(NetworkInterfaceDetails? network)
    {
        if (network is null)
        {
            return [string.Empty, string.Empty, string.Empty, string.Empty, string.Empty];
        }

        static string Join(IReadOnlyList<string> values) => values.Count == 0 ? "-" : string.Join(", ", values);
        static string Bytes(long? value) => value is { } bytes ? bytes.ToFileSize().Replace("  ", " ").Trim() : "-";

        return
        [
            string.IsNullOrWhiteSpace(network.Description) ? "-" : network.Description,
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Network.Detail.Addresses", "IPv4 {0}   IPv6 {1}"),
                Join(network.Ipv4Addresses), Join(network.Ipv6Addresses)),
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Network.Detail.Gateway", "Gateway {0}   DNS {1}"),
                Join(network.GatewayAddresses), Join(network.DnsServers)),
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Network.Detail.Link", "MAC {0}   Speed {1}   MTU {2}"),
                network.MacAddress ?? "-",
                network.SpeedBitsPerSecond is { } speed ? NetworkInterfaceDetails.FormatSpeed(speed) : "-",
                network.Mtu is { } mtu ? mtu.ToString(CultureInfo.InvariantCulture) : "-"),
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Network.Detail.Traffic", "Received {0}   Sent {1}"),
                Bytes(network.BytesReceived), Bytes(network.BytesSent)),
        ];
    }

    /// <summary>
    /// The value Ctrl+C copies for an interface: its first IPv4 address, else its first IPv6 address, its first gateway or its
    /// MAC address, so an interface without IPv4 (a tunnel, a VPN) still has something to copy. Null when it has none.
    /// </summary>
    public static (string Field, string Value)? CopyableField(NetworkInterfaceDetails network)
    {
        if (network.Ipv4Address is { } ipv4)
        {
            return (UiText.Get("Network.Field.Ipv4", "IPv4"), ipv4);
        }

        if (network.Ipv6Addresses.Count > 0)
        {
            return (UiText.Get("Network.Field.Ipv6", "IPv6"), network.Ipv6Addresses[0]);
        }

        if (network.GatewayAddresses.Count > 0)
        {
            return (UiText.Get("Network.Field.Gateway", "gateway"), network.GatewayAddresses[0]);
        }

        return string.IsNullOrWhiteSpace(network.MacAddress) ? null : (UiText.Get("Network.Field.Mac", "MAC"), network.MacAddress);
    }

    private void CopySelectedAddress()
    {
        if (Interfaces.SelectedRow is not { } row || CopyableField(row) is not { } field)
        {
            _message = UiText.Get("Network.NoAddress", "This interface has no address to copy.");
            return;
        }

        string address = field.Value;
        _message = string.Format(CultureInfo.CurrentCulture, UiText.Get("Network.CopiedField", "Copied {0} {1} to the clipboard."), field.Field, address);
        Task copy = TextClipboard.Current.SetTextAsync(address, CancellationToken.None);
        _ = copy.ContinueWith(task =>
        {
            if (task.IsFaulted)
            {
                Interlocked.Exchange(ref _copyFailure, task.Exception?.GetBaseException().Message ?? string.Empty);
            }
        }, TaskScheduler.Default);
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Type", UiText.Get("DialogHint.FilterNetworks", "Filter the interfaces by name, status or address"));
        yield return ("Up/Down", UiText.Get("DialogHint.MoveOverNetworks", "Move over the interfaces, even from the filter box"));
        yield return ("PageUp/PageDown", UiText.Get("Hint.MovePageAtATime", "Move a page at a time"));
        yield return ("Ctrl+Home/End", UiText.Get("DialogHint.JumpFirstLastNetwork", "Jump to the first or last interface"));
        yield return ("Ctrl+Left/Right", UiText.Get("DialogHint.NetworkSortColumn", "Choose the column to sort by (table focused)"));
        yield return ("Ctrl+Down", UiText.Get("DialogHint.NetworkSortDirection", "Reverse the sort order"));
        yield return ("Ctrl+C", UiText.Get("DialogHint.CopyNetworkField", "Copy the IPv4 address of the selected interface, else its IPv6 address, gateway or MAC (table focused)"));
    }

    private sealed class CopyAddressCommand(NetworkDialog dialog) : Command
    {
        public override string Title => UiText.Title("Copy address");

        public override bool CanExecute() => dialog.Interfaces.SelectedRow is { } row && CopyableField(row) is not null;

        public override Task ExecuteAsync(object? args)
        {
            dialog.CopySelectedAddress();
            return Task.CompletedTask;
        }
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        // Any key ends the message of the last command, so it does not linger over the counts.
        _message = null;

        // Esc with filter text clears it first; the next Esc closes the dialog.
        if (keyEvent.ConsoleKey == ConsoleKey.Escape && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift
            && Filter.Text.Length > 0)
        {
            Filter.Text = string.Empty;
            return true;
        }

        if (Filter.IsFocused
            && keyEvent.ConsoleKey is ConsoleKey.UpArrow or ConsoleKey.DownArrow or ConsoleKey.PageUp or ConsoleKey.PageDown)
        {
            return await Interfaces.HandleKeyEventAsync(keyEvent);
        }

        // Home and End belong to the filter's cursor, so Ctrl+Home and Ctrl+End reach the first and the last interface.
        if (Filter.IsFocused && keyEvent.Control && !keyEvent.Alt
            && keyEvent.ConsoleKey is ConsoleKey.Home or ConsoleKey.End)
        {
            return await Interfaces.HandleKeyEventAsync(new KeyEvent(keyEvent.KeyChar, keyEvent.ConsoleKey, false, false, false));
        }

        // Ctrl+C copies the address of the row under the cursor; the filter keeps its own Ctrl+C for the text it holds.
        if (Interfaces.IsFocused && keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey == ConsoleKey.C)
        {
            CopySelectedAddress();
            return true;
        }

        // Ctrl+Left and Ctrl+Right stay with the filter's word movement while it has focus.
        if (Interfaces.IsFocused && keyEvent.Control && !keyEvent.Alt
            && keyEvent.ConsoleKey is ConsoleKey.LeftArrow or ConsoleKey.RightArrow)
        {
            int step = keyEvent.ConsoleKey == ConsoleKey.RightArrow ? 1 : ColumnCount - 1;
            SortBy((_sortColumn + step) % ColumnCount);
            return true;
        }

        if (keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey == ConsoleKey.DownArrow)
        {
            SortBy(_sortColumn);
            return true;
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }
}
