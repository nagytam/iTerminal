using iTerminal.Application.Services.Bluetooth;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One device and its state.</summary>
public sealed record BluetoothRow(BluetoothDevice Device)
{
    public override string ToString() =>
        $"{Device.Name,-28} {Device.Address}  {(Device.IsConnected ? "connected" : Device.IsPaired ? "paired" : string.Empty)}";
}

/// <summary>
/// Ctrl+Shift+J: the Bluetooth devices. C connects or disconnects, P pairs, S scans, R reads again, Del asks and forgets. Every call runs
/// on its own task and lands in <see cref="Tick"/>; one change runs at a time.
/// </summary>
public sealed class BluetoothModel : ObservableModel
{
    public const string Footer = "C connect/disconnect  P pair  S scan  R reread  Del forget";

    private readonly IBluetoothService _service;
    private IReadOnlyList<BluetoothRow> _rows = [];
    private BluetoothRow? _current;
    private string _status = string.Empty;
    private Task<BluetoothListing>? _listing;
    private Task<BluetoothOutcome>? _change;
    private string _done = string.Empty;
    private BluetoothDevice? _forgetting;

    public BluetoothModel(IBluetoothService service)
    {
        _service = service;
        if (service.IsSupported)
        {
            _status = "Reading the devices…";
            Read();
        }
        else
        {
            _status = "Bluetooth is not supported on this system.";
        }
    }

    public IReadOnlyList<BluetoothRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public BluetoothRow? Current { get => _current; set => Set(ref _current, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsAsking => _forgetting is not null;

    public void Read()
    {
        if (_service.IsSupported)
        {
            _listing = Task.Run(() => _service.ListAsync());
        }
    }

    public void ToggleConnection()
    {
        if (_current?.Device is { } device)
        {
            if (device.IsConnected)
            {
                Change($"Disconnecting {device.Name}…", $"{device.Name} is disconnected.", () => _service.DisconnectAsync(device.Address));
            }
            else
            {
                Change($"Connecting {device.Name}…", $"{device.Name} is connected.", () => _service.ConnectAsync(device.Address));
            }
        }
    }

    public void Pair()
    {
        if (_current?.Device is { } device)
        {
            Change($"Pairing with {device.Name}…", $"Paired with {device.Name}.", () => _service.PairAsync(device.Address));
        }
    }

    public void Scan() => Change("Scanning…", "The scan has finished.", () => _service.ScanAsync());

    public void AskForget()
    {
        if (_service.CanChange && _change is null && _current?.Device is { } device)
        {
            _forgetting = device;
            Status = $"Forget {device.Name}? (y/n)";
        }
    }

    public void Answer(bool yes)
    {
        if (_forgetting is not { } device)
        {
            return;
        }
        _forgetting = null;
        Status = string.Empty;
        if (yes)
        {
            Change($"Forgetting {device.Name}…", $"{device.Name} was forgotten.", () => _service.RemoveAsync(device.Address));
        }
    }

    public void Tick()
    {
        if (_change is { IsCompleted: true } changed)
        {
            _change = null;
            Status = changed.IsFaulted ? changed.Exception!.GetBaseException().Message
                : changed.Result.Message.Length > 0 ? changed.Result.Message : changed.Result.Succeeded ? _done : "That did not work.";
            Read();
        }
        if (_listing is { IsCompleted: true } listed)
        {
            _listing = null;
            if (listed.IsFaulted || listed.Result.Error is not null)
            {
                Status = listed.IsFaulted ? listed.Exception!.GetBaseException().Message : listed.Result.Error!;
                return;
            }
            var keep = _current?.Device.Address;
            Rows = [.. listed.Result.Devices.Select(device => new BluetoothRow(device))];
            _current = Rows.FirstOrDefault(row => row.Device.Address == keep) ?? Rows.FirstOrDefault();
            OnPropertyChanged(nameof(Current));
            if (Status == "Reading the devices…")
            {
                Status = $"{Rows.Count} devices.";
            }
        }
    }

    private void Change(string running, string done, Func<Task<BluetoothOutcome>> change)
    {
        if (!_service.CanChange)
        {
            Status = "Devices can only be listed on this system.";
            return;
        }
        if (_change is null)
        {
            Status = running;
            _done = done;
            _change = Task.Run(change);
        }
    }
}
