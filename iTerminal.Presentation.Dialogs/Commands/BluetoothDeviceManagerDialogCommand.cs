using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iTerminal.Presentation.Dialogs.Bluetooth;

namespace iTerminal.Presentation.Commands;

[CommandKind(DialogCommandKind.BluetoothDeviceManagerDialog)]
public class BluetoothDeviceManagerDialogCommand(BluetoothDeviceManagerDialog bluetoothDeviceManagerDialog) : ShowDialogCommand<BluetoothDeviceManagerDialog>(bluetoothDeviceManagerDialog)
{
    public override string Title => "Bluetooth devices";
    public override string Description => "Scan for, connect, pair and forget Bluetooth devices.";

    public override Key? Key { get; init; } =
        new Key(ConsoleKey.J, true, false, true);
}
