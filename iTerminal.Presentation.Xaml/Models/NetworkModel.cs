using System.Net.NetworkInformation;
using iConsole.Data;
using iTerminal.Presentation.Model;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>The network interfaces the network manager lists, each read whole.</summary>
public interface INetworkInterfaceSource
{
    IReadOnlyList<NetworkInterfaceDetails> Read();
}

/// <summary>The interfaces the application's network job keeps, each read again for its addresses and traffic.</summary>
public sealed class NetworkInfoInterfaceSource(NetworkInfoModel networks) : INetworkInterfaceSource
{
    public IReadOnlyList<NetworkInterfaceDetails> Read() =>
        [.. networks.Networks.AsSnapshot().Select(network => NetworkInterfaceDetails.Read(network.Name, network.NetworkInterface))];
}

/// <summary>An interface in the table.</summary>
public sealed record InterfaceRow(NetworkInterfaceDetails Details)
{
    public override string ToString() =>
        $"{(Details.IsUp ? "●" : "○")} {Fit(Details.Name, 16),-16} {Details.Status,-8} {Fit(Details.Type.ToString(), 12),-12} {Details.Ipv4Address ?? "-",-15} {Details.Description}";

    public bool Equals(InterfaceRow? other) => other is not null && other.Details.Name == Details.Name;

    public override int GetHashCode() => Details.Name.GetHashCode(StringComparison.Ordinal);

    private static string Fit(string text, int width) => text.Length > width ? text[..(width - 1)] + "…" : text;
}

/// <summary>
/// Ctrl+F5: the network interfaces with their status, type, IPv4 address and description; the filter narrows them by any of those, and
/// the details under the table show the selected one's addresses, gateway, name servers, MAC, speed, MTU and traffic. C copies its IPv4
/// address. The interfaces are read on a background task every few seconds while the dialog is open, and the cursor stays on its
/// interface from one reading to the next.
/// </summary>
public sealed class NetworkModel(INetworkInterfaceSource source, iConsole.Services.ITextClipboardService clipboard, Func<DateTime> now) : ObservableModel
{
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(2);

    private IReadOnlyList<NetworkInterfaceDetails> _all = [];
    private IReadOnlyList<InterfaceRow> _rows = [];
    private InterfaceRow? _current;
    private IReadOnlyList<string> _details = [];
    private string _filter = string.Empty;
    private string _status = "Reading…";
    private Task<IReadOnlyList<NetworkInterfaceDetails>>? _reading;
    private DateTime _nextRead;

    public static string Header => $"  {"Name",-16} {"Status",-8} {"Type",-12} {"IPv4",-15} Description";

    public static string Footer => "C copy the address  Tab filter  Esc close";

    public IReadOnlyList<InterfaceRow> Rows
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public InterfaceRow? Current
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                Details = Describe(value?.Details);
            }
        }
    }

    public IReadOnlyList<string> Details
    {
        get => _details;
        private set => Set(ref _details, value);
    }

    public string Filter
    {
        get => _filter;
        set
        {
            if (Set(ref _filter, value ?? string.Empty))
            {
                Show(userChange: true);
            }
        }
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public void Read()
    {
        _nextRead = now() + RefreshInterval;
        _reading = Task.Run(source.Read);
    }

    /// <summary>C: the selected interface's IPv4 address on the clipboard.</summary>
    public async Task CopyAddressAsync()
    {
        if (_current?.Details.Ipv4Address is not { } address)
        {
            Status = "This interface has no IPv4 address.";
            return;
        }
        await clipboard.SetTextAsync(address);
        Status = $"Copied {address}.";
    }

    public void Tick()
    {
        if (_reading is { IsCompleted: true } reading)
        {
            _reading = null;
            if (reading.IsFaulted)
            {
                Status = reading.Exception?.GetBaseException().Message ?? "The interfaces could not be read.";
            }
            else
            {
                _all = reading.Result;
                Show(userChange: false);
            }
        }
        if (_reading is null && now() >= _nextRead)
        {
            Read();
        }
    }

    /// <summary>The rows for the filter. A periodic reading keeps what the user last caused (a copy) in the status line; a new filter does not.</summary>
    private void Show(bool userChange)
    {
        var at = _current;
        Rows = [.. _all.Where(details => details.Matches(_filter)).Select(details => new InterfaceRow(details))];
        // The same interface read again is a new record equal to the old one: it replaces it, and its details are read again.
        _current = (at is null ? null : _rows.FirstOrDefault(row => row.Equals(at))) ?? _rows.FirstOrDefault();
        OnPropertyChanged(nameof(Current));
        Details = Describe(_current?.Details);
        if (userChange || !_status.StartsWith("Copied", StringComparison.Ordinal))
        {
            var up = _all.Count(details => details.IsUp);
            Status = _filter.Trim().Length == 0
                ? $"{_all.Count} interfaces, {up} up."
                : $"{_rows.Count} of {_all.Count} interfaces match \"{_filter.Trim()}\".";
        }
    }

    private static IReadOnlyList<string> Describe(NetworkInterfaceDetails? details)
    {
        if (details is null)
        {
            return ["No interface matches."];
        }
        static string Join(IReadOnlyList<string> values) => values.Count == 0 ? "-" : string.Join(", ", values);
        return
        [
            $"{details.Name}: {details.Description}",
            $"IPv4 {Join(details.Ipv4Addresses)}   IPv6 {Join(details.Ipv6Addresses)}",
            $"Gateway {Join(details.GatewayAddresses)}   DNS {Join(details.DnsServers)}",
            $"MAC {details.MacAddress ?? "-"}   Speed {(details.SpeedBitsPerSecond is { } speed ? NetworkInterfaceDetails.FormatSpeed(speed) : "-")}   MTU {details.Mtu?.ToString() ?? "-"}",
            $"Received {iTerminal.Presentation.Xaml.Models.VolumeRow.Size(details.BytesReceived)}   Sent {iTerminal.Presentation.Xaml.Models.VolumeRow.Size(details.BytesSent)}",
        ];
    }
}
