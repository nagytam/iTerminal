using iTerminal.Application.Services;
using iTerminal.Domain.Data;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One iOS device in the iPhone browser's list.</summary>
public sealed record DeviceRow(IPhoneDeviceInfo Device)
{
    public override string ToString() => $"{Device.DisplayName}  {Device.Udid}";
}

/// <summary>
/// Alt+F11: the iOS devices reachable over USB. The scan runs off the key handler (the device service calls native code) and lands in
/// <see cref="Tick"/>; R scans again, and Enter opens the chosen device as an <c>iphone://&lt;udid&gt;/</c> drive in the panel.
/// </summary>
public sealed class IPhoneBrowserModel(IIPhoneDeviceService devices) : ObservableModel
{
    public const string Footer = "Enter open as a drive  R scan again  Esc close";

    public const string NoDevices = "No iOS devices found. Connect an iPhone, unlock it and trust this computer, then press R.";

    private Task<IReadOnlyList<IPhoneDeviceInfo>>? _scan;
    private IReadOnlyList<DeviceRow> _rows = [];
    private DeviceRow? _current;
    private string _status = string.Empty;

    public IReadOnlyList<DeviceRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public DeviceRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsScanning => _scan is not null;

    /// <summary>Looks for devices again; a scan already running is left to finish.</summary>
    public void Scan()
    {
        if (_scan is not null)
        {
            return;
        }
        Status = "Looking for devices…";
        _scan = Task.Run(devices.GetDevices);
    }

    /// <summary>The scan's result, once it is in.</summary>
    public void Tick()
    {
        if (_scan is not { IsCompleted: true } scan)
        {
            return;
        }
        _scan = null;
        if (scan.IsFaulted)
        {
            Status = $"Device scan error: {scan.Exception?.GetBaseException().Message}";
            return;
        }
        var previous = _current?.Device.Udid;
        Rows = [.. scan.Result.Select(device => new DeviceRow(device))];
        _current = Rows.FirstOrDefault(row => row.Device.Udid == previous) ?? Rows.FirstOrDefault();
        OnPropertyChanged(nameof(Current));
        Status = Rows.Count == 0 ? NoDevices : $"{Rows.Count} device{(Rows.Count == 1 ? string.Empty : "s")} found.";
    }

    /// <summary>The drive URL of the chosen device, or null when there is none.</summary>
    public iConsole.Data.Url? ChosenUrl() =>
        _current is { } row ? new iConsole.Data.Url($"{iConsole.Data.Container.IPHONE}{row.Device.Udid}/") : null;
}
