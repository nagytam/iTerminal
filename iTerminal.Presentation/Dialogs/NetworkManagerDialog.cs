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

namespace iTerminal.Presentation.Dialogs;

/// <summary>
/// Lists the network interfaces with their status, IPv4 address and description. The filter narrows the list by name, status,
/// type or address, and the table sorts by a click on a header or from the keyboard. The details pane under the table shows the
/// selected interface's addresses, gateway, name servers, MAC, link speed, MTU and traffic. Copy address puts the selected
/// interface's IPv4 address on the clipboard.
/// </summary>
/// <remarks>
/// The interfaces are read on a worker thread every <see cref="RefreshInterval"/> while the dialog is shown, and the result is
/// picked up from <see cref="OnIdle"/>, so the control tree is only touched on the UI thread. The cursor stays on the same
/// interface from one sample to the next. <see cref="Jobs.NetworkInfoJob"/> keeps the list of interfaces itself.
/// </remarks>
public class NetworkManagerDialog : Dialog
{
    /// <summary>How often the interfaces are read while the dialog is open.</summary>
    internal static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(2);

    internal const int NameColumnWidth = 30;
    internal const int StatusColumnWidth = 12;
    internal const int AddressColumnWidth = 15;
    /// <summary>The rows the dialog keeps for its own parts: the filter and its gap, the details, the summary and the buttons.</summary>
    internal const int ChromeRows = 10;
    /// <summary>The lines of the details pane under the table.</summary>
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
    private readonly ITimeProvider _time;
    private readonly IBackgroundStartService? _backgroundStart;
    private readonly ConcurrentObservableCollection<NetworkInterfaceDetails> _rows = [];
    private readonly Table<NetworkInterfaceDetails> _table;
    private readonly ScrollBar _scrollBar;
    private readonly TextBox _textbox;
    private readonly Label[] _detailLines = new Label[DetailLineCount];
    private readonly Label _summary;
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

    public NetworkManagerDialog(
        NetworkInfoModel networkInfoModel,
        IThemeService themeService,
        IBeepService beepService,
        IDateTimeProviderService dateTimeProviderService,
        IBackgroundStartService? backgroundStart = null,
        ITimeProvider? time = null)
        : base(nameof(NetworkManagerDialog), themeService)
    {
        _backgroundStart = backgroundStart;
        _networkInfoModel = networkInfoModel ?? new NetworkInfoModel();
        _time = time ?? new SystemTimeProvider();

        Title = UiText.Get("Dialog.NetworkManager", "Network manager");
        _textbox = new TextBox(beepService, dateTimeProviderService, themeService)
        {
            Label = UiText.Get("Field.Filter", "Filter"),
            Placeholder = UiText.Get("Field.NetworkNameOrAddress", "name, status or address"),
        };
        AddControl(_textbox);

        _table = new Table<NetworkInterfaceDetails>(_rows, themeService)
        {
            EmptyText = UiText.Get("Network.Reading", " Reading the network interfaces…"),
            SortColumn = _sortColumn,
            SortDescending = _sortDescending,

            // An interface that is not up is greyed, as its row was before it became a column.
            RowForeground = network => network.IsUp ? null : ThemeService.CurrentColorScheme.DisabledForeground,
        };
        _table.SortRequested += (_, column) => SortBy(column);
        _scrollBar = new ScrollBar(themeService)
        {
            ScrollBarOrientation = Orientation.Vertical,
            ScrollableModel = _table.ScrollableModel
        };
        AddControl(_table);
        AddControl(_scrollBar);

        for (int line = 0; line < DetailLineCount; line++)
        {
            _detailLines[line] = new Label(string.Empty, themeService);
            AddControl(_detailLines[line]);
        }

        _summary = new Label(string.Empty, themeService);
        AddControl(_summary);

        // Subscribed once, here: the filter only marks the view as changed, and the next idle pass rebuilds the rows.
        _textbox.PropertyChanged += (_, _) => _viewChanged = true;
        _copyButton = new Button(UiText.Get("Button.CopyAddress", "Copy address"), new CopyAddressCommand(this), themeService);
        AddControl(_copyButton);
        _closeButton = new CloseButton(themeService);
        AddControl(_closeButton);
    }

    /// <summary>The interface under the cursor, for a test or a later command.</summary>
    internal NetworkInterfaceDetails? SelectedNetwork => _table.SelectedRow;

    internal Table<NetworkInterfaceDetails> TableForTest => _table;
    internal TextBox FilterBoxForTest => _textbox;
    internal IReadOnlyList<NetworkInterfaceDetails> RowsForTest => [.. _rows.AsSnapshot()];
    internal int SortColumnForTest => _sortColumn;
    internal bool SortDescendingForTest => _sortDescending;
    internal Button CopyButtonForTest => _copyButton;
    internal string SummaryForTest => _summary.Text;
    internal IReadOnlyList<string> DetailLinesForTest() => _detailLines.Select(line => line.Text).ToList();

    /// <summary>
    /// Whether <see cref="OnIdle"/> starts the periodic read. A test turns it off, so that the interfaces it publishes are the
    /// ones shown, rather than racing a read of the machine that lands later.
    /// </summary>
    internal bool SamplesInBackground { get; set; } = true;

    /// <summary>Reads the interfaces now, on the calling thread, as the worker does. Tests use it instead of waiting for a sample.</summary>
    internal void SampleNowForTest() => Publish(ReadAll());

    /// <summary>Shows the given interfaces as the next sample, without reading the system. Tests use it for addresses a machine may lack.</summary>
    internal void PublishForTest(params NetworkInterfaceDetails[] interfaces) => Publish(interfaces);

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

        _table.EmptyText = EmptyTextNow();

        if (Interlocked.Exchange(ref _copyFailure, null) is { } failure)
        {
            _message = string.Format(CultureInfo.CurrentCulture, UiText.Get("Network.CopyFailed", "Could not copy the address: {0}"), failure);
        }

        string summary = _message ?? _countText;
        if (_summary.Text != summary)
        {
            _summary.Text = summary;
        }

        UpdateDetails();
    }

    /// <summary>"Reading…" until the first pass is over, then "no interface" when the system has none, else "no match" for the filter.</summary>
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
        _textbox.Position = new Position(1, 1);
        _textbox.ViewSize = new Size(ViewSize.Width - 2, 1);
        _textbox.ScrollableModel.ViewSize = _textbox.ViewSize;

        int height = (int)ViewSize.Height;
        int tableHeight = Math.Max(4, height - ChromeRows);
        _table.Position = new Position(1, 2);
        _table.ViewSize = new Size(ViewSize.Width - 2, tableHeight);
        // The table's own layout gives the body one row less than the header; the scroll bar follows the body.
        _table.ScrollableModel.ViewSize = new Size(_table.ViewSize.Width, Math.Max(1, _table.ViewSize.Height - 1));
        ConfigureColumns();

        _scrollBar.Position = new Position(ViewSize.Width - 1, 2);
        _scrollBar.ViewSize = new Size(1, tableHeight);

        int detailsTop = height - 2 - DetailLineCount - 1;
        for (int line = 0; line < DetailLineCount; line++)
        {
            _detailLines[line].Position = new Position(1, detailsTop + line);
            _detailLines[line].ViewSize = new Size(ViewSize.Width - 2, 1);
        }

        _summary.Position = new Position(1, ViewSize.Height - 3);
        _summary.ViewSize = new Size(ViewSize.Width - 2, 1);
        _copyButton.Position = new Position(1, ViewSize.Height - 2);
        _copyButton.ViewSize = new Size(CopyButtonWidth, 1);
        _closeButton.Position = new Position(CopyButtonWidth + 2, ViewSize.Height - 2);
        _closeButton.ViewSize = new Size(Math.Max(1, ViewSize.Width - CopyButtonWidth - 3), 1);
    }

    /// <summary>
    /// The name takes the width that is left after the status and the address, and the description takes the rest. Each column
    /// is cut to its width, so a long filter-driver name cannot push the status into the next column.
    /// </summary>
    private void ConfigureColumns()
    {
        int width = (int)_table.ViewSize.Width;
        int nameWidth = Math.Clamp(width / 3, MinimumNameWidth, NameColumnWidth);
        int descriptionWidth = Math.Max(MinimumDescriptionWidth, width - nameWidth - StatusColumnWidth - AddressColumnWidth - ColumnGaps);

        _table.Columns.Clear();
        _table.Columns.Add(new ColumnDefinition<NetworkInterfaceDetails>(UiText.Get("Network.Column.Name", "Name"), nameWidth, n => n.Name));
        _table.Columns.Add(new ColumnDefinition<NetworkInterfaceDetails>(UiText.Get("Network.Column.Status", "Status"), StatusColumnWidth,
            n => NetworkStatusText.Of(n.Status)));
        _table.Columns.Add(new ColumnDefinition<NetworkInterfaceDetails>(UiText.Get("Network.Column.Ipv4", "IPv4"), AddressColumnWidth,
            n => n.Ipv4Address ?? "-"));
        _table.Columns.Add(new ColumnDefinition<NetworkInterfaceDetails>(UiText.Get("Network.Column.Description", "Description"), descriptionWidth,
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

    private IReadOnlyList<NetworkInterfaceDetails> ReadAll() =>
        [.. _networkInfoModel.Networks.AsSnapshot().Select(network => NetworkInterfaceDetails.Read(network.Name, network.NetworkInterface))];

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

        string filter = _textbox.Text;
        List<NetworkInterfaceDetails> shown = [.. Sorted(latest.Where(n => n.Matches(filter)))];
        _totalCount = latest.Count;
        _countText = string.Format(CultureInfo.CurrentCulture, UiText.Get("Network.Shown", "{0} of {1} interfaces, {2} up"),
            shown.Count, latest.Count, latest.Count(n => n.IsUp));

        // The cursor stays on the same interface while it is listed; otherwise it keeps its row number, clamped.
        string? selectedName = _table.SelectedRow?.Name;
        _table.SortColumn = _sortColumn;
        _table.SortDescending = _sortDescending;
        _rows.ReplaceAll(shown);

        long cursor = selectedName is not null ? shown.FindIndex(n => n.Name == selectedName) : -1;
        if (cursor < 0)
        {
            cursor = Math.Clamp(_table.ScrollableModel.CursorPosition.Y, 0, Math.Max(0, shown.Count - 1));
        }

        _table.ScrollableModel.CursorPosition.Y = cursor;
        _table.ScrollableModel.ScrollToVisible();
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

    /// <summary>Sorts by <paramref name="column"/>. Choosing the column that is already sorted reverses the order; a new column starts ascending.</summary>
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

    /// <summary>
    /// Writes the selected interface's details into the pane. Only the text is set, and only when it changed, so an idle pass
    /// that finds nothing new does not repaint the pane.
    /// </summary>
    private void UpdateDetails()
    {
        IReadOnlyList<string> lines = DetailLines(_table.SelectedRow);
        for (int line = 0; line < DetailLineCount; line++)
        {
            if (_detailLines[line].Text != lines[line])
            {
                _detailLines[line].Text = lines[line];
            }
        }
    }

    /// <summary>The five lines of the details pane for <paramref name="network"/>, or five empty lines when there is no selection.</summary>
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
    /// Puts the selected interface's IPv4 address on the clipboard. The copy is asynchronous, so a clipboard that refuses it
    /// reports the reason from <see cref="OnIdle"/> rather than from the key handler.
    /// </summary>
    private void CopySelectedAddress()
    {
        if (_table.SelectedRow?.Ipv4Address is not { } address)
        {
            _message = UiText.Get("Network.NoAddress", "This interface has no IPv4 address.");
            return;
        }

        _message = string.Format(CultureInfo.CurrentCulture, UiText.Get("Network.Copied", "Copied {0} to the clipboard."), address);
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
        yield return ("Ctrl+C", UiText.Get("DialogHint.CopyNetworkAddress", "Copy the IPv4 address of the selected interface (table focused)"));
    }

    private sealed class CopyAddressCommand(NetworkManagerDialog dialog) : Command
    {
        public override string Title => UiText.Title("Copy address");

        public override bool CanExecute() => dialog._table.SelectedRow?.Ipv4Address is not null;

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

        if (_textbox.IsFocused
            && keyEvent.ConsoleKey is ConsoleKey.UpArrow or ConsoleKey.DownArrow or ConsoleKey.PageUp or ConsoleKey.PageDown)
        {
            return await _table.HandleKeyEventAsync(keyEvent);
        }

        // Home and End belong to the filter's cursor, so Ctrl+Home and Ctrl+End reach the first and the last interface.
        if (_textbox.IsFocused && keyEvent.Control && !keyEvent.Alt
            && keyEvent.ConsoleKey is ConsoleKey.Home or ConsoleKey.End)
        {
            return await _table.HandleKeyEventAsync(new KeyEvent(keyEvent.KeyChar, keyEvent.ConsoleKey, false, false, false));
        }

        // Ctrl+C copies the address of the row under the cursor; the filter keeps its own Ctrl+C for the text it holds.
        if (_table.IsFocused && keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey == ConsoleKey.C)
        {
            CopySelectedAddress();
            return true;
        }

        // Ctrl+Left and Ctrl+Right stay with the filter's word movement while it has focus.
        if (_table.IsFocused && keyEvent.Control && !keyEvent.Alt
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
