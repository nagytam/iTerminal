using iConsole.Data;
using iTerminal.Application.Services.VirtualMachines;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A virtual machine in the list: a glyph and the hypervisor's own word for its state.</summary>
public sealed record MachineRow(VirtualMachine Machine)
{
    public override string ToString() =>
        $"{Glyph(Machine.State)} {Machine.Name,-28} {Machine.StateText,-14} {Machine.Hypervisor}";

    public bool Equals(MachineRow? other) => other is not null && other.Machine.Name == Machine.Name && other.Machine.Hypervisor == Machine.Hypervisor;

    public override int GetHashCode() => HashCode.Combine(Machine.Name, Machine.Hypervisor);

    public static string Glyph(VirtualMachineState state) => state switch
    {
        VirtualMachineState.Running or VirtualMachineState.Idle or VirtualMachineState.Blocked => "▶",
        VirtualMachineState.Paused or VirtualMachineState.PowerManagementSuspended => "‖",
        VirtualMachineState.ShutOff => "■",
        VirtualMachineState.InShutdown => "▽",
        VirtualMachineState.Crashed => "✗",
        _ => "?",
    };
}

/// <summary>
/// Shift+Alt+F9: the virtual machines of every hypervisor installed here (<see cref="IVirtualMachineService"/>), and what can be done to
/// each: S (or Enter on a shut-off machine) starts it, D shuts it down, Shift+X powers it off, R restarts it, P pauses or resumes, V saves
/// its state, C opens its console, F5 lists them again. Anything that stops or restarts a guest asks y/n first. Every call runs on a
/// background task; the list is read again every few seconds, since a guest changes state outside this program, and a listing overtaken
/// by a newer one is dropped. The line under the list shows the command the selected machine's next action runs.
/// </summary>
public sealed class VirtualMachinesModel(IVirtualMachineService service, Func<DateTime> now) : ObservableModel
{
    /// <summary>How often the list is read again while the dialog is open.</summary>
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(3);

    private IReadOnlyList<MachineRow> _rows = [];
    private MachineRow? _current;
    private string _status = "Reading…";
    private string _command = string.Empty;
    private string _summary = string.Empty;
    private Task<IReadOnlyList<VirtualMachine>>? _listing;
    private Task<VirtualMachineActionResult>? _action;
    private (VirtualMachine Machine, VirtualMachineAction Action)? _pending;
    private DateTime _nextRead;

    public IReadOnlyList<MachineRow> Rows
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public MachineRow? Current
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                Command = value is null ? string.Empty : Describe(value.Machine);
            }
        }
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    /// <summary>The command line the selected machine's next action runs, so the hypervisor's own interface is not hidden.</summary>
    public string Command
    {
        get => _command;
        private set => Set(ref _command, value);
    }

    /// <summary>The machines counted by state, for the title.</summary>
    public string Summary
    {
        get => _summary;
        private set => Set(ref _summary, value);
    }

    public bool IsAsking => _pending is not null;

    public static string Footer => "S start  D shut down  Shift+X power off  R restart  P pause/resume  V save  C console  F5 read again";

    public void Read()
    {
        _nextRead = now() + RefreshInterval;
        _listing = Task.Run(() => service.ListAsync());
    }

    /// <summary>Enter: starts a shut-off machine; on any other it does nothing.</summary>
    public void Enter()
    {
        if (_current?.Machine is { State: VirtualMachineState.ShutOff })
        {
            Act(VirtualMachineAction.Start);
        }
    }

    /// <summary>P: pauses a running machine and resumes a paused one.</summary>
    public void PauseOrResume()
    {
        if (_current?.Machine is { } machine)
        {
            Act(machine.State is VirtualMachineState.Paused or VirtualMachineState.PowerManagementSuspended ? VirtualMachineAction.Resume : VirtualMachineAction.Pause);
        }
    }

    /// <summary>An action on the selected machine; one that stops or restarts it asks first.</summary>
    public void Act(VirtualMachineAction action)
    {
        if (_current?.Machine is not { } machine)
        {
            return;
        }
        if (_action is not null)
        {
            Status = "Still working on the last request.";
            return;
        }
        if (action is VirtualMachineAction.Shutdown or VirtualMachineAction.PowerOff or VirtualMachineAction.Restart or VirtualMachineAction.SaveState)
        {
            _pending = (machine, action);
            Status = $"{Verb(action)} {machine.Name}? (y/n)";
            return;
        }
        Run(machine, action);
    }

    public void Answer(bool yes)
    {
        var pending = _pending;
        _pending = null;
        if (yes && pending is { } request)
        {
            Run(request.Machine, request.Action);
        }
        else
        {
            Status = "Nothing was done.";
        }
    }

    /// <summary>On the idle passes: an action's outcome, the latest listing, and the periodic reading.</summary>
    public void Tick()
    {
        if (_action is { IsCompleted: true } action)
        {
            _action = null;
            Status = action.IsFaulted ? action.Exception?.GetBaseException().Message ?? "Failed." : action.Result.Message;
            Read();
        }
        if (_listing is { IsCompleted: true } listing)
        {
            _listing = null;
            if (listing.IsFaulted)
            {
                Status = listing.Exception?.GetBaseException().Message ?? "The machines could not be listed.";
            }
            else
            {
                var at = _current;
                Rows = [.. listing.Result.Select(machine => new MachineRow(machine))];
                var next = (at is null ? null : _rows.FirstOrDefault(row => row.Equals(at))) ?? _rows.FirstOrDefault();
                // The same machine in a new state is a new record that equals the old one: it replaces it, so the actions and the
                // command line go by its new state.
                _current = next;
                OnPropertyChanged(nameof(Current));
                Command = next is null ? string.Empty : Describe(next.Machine);
                Summary = _rows.Count == 0
                    ? "no machines"
                    : string.Join(", ", _rows.GroupBy(row => row.Machine.State).Select(group => $"{group.Count()} {group.First().Machine.StateText}"));
                if (_status == "Reading…")
                {
                    Status = _rows.Count == 0 ? "No virtual machines were found." : $"{_rows.Count} machines.";
                }
            }
        }
        if (_listing is null && _action is null && now() >= _nextRead)
        {
            Read();
        }
    }

    private void Run(VirtualMachine machine, VirtualMachineAction action)
    {
        Status = $"{Verb(action)} {machine.Name}…";
        _action = Task.Run(() => service.RunAsync(machine, action));
    }

    private string Describe(VirtualMachine machine)
    {
        var next = machine.State == VirtualMachineState.ShutOff ? VirtualMachineAction.Start : VirtualMachineAction.Shutdown;
        return service.DescribeCommand(machine, next) is { } line ? $"{Verb(next)}: {line}" : string.Empty;
    }

    private static string Verb(VirtualMachineAction action) => action switch
    {
        VirtualMachineAction.Start => "Start",
        VirtualMachineAction.Shutdown => "Shut down",
        VirtualMachineAction.PowerOff => "Power off",
        VirtualMachineAction.Restart => "Restart",
        VirtualMachineAction.Pause => "Pause",
        VirtualMachineAction.Resume => "Resume",
        VirtualMachineAction.SaveState => "Save the state of",
        _ => "Open the console of",
    };
}
