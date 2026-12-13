using System.Collections.Concurrent;
using iTerminal.Application.Services.NetworkTools;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One tool of the list, with what it does.</summary>
public sealed record ToolChoice(NetworkToolKind Kind, string Name, string Description)
{
    public override string ToString() => Name;
}

/// <summary>
/// Tools > Network tools: ping, traceroute, DNS and reverse DNS lookups, whois, a port check, the headers of a web address and a subnet
/// scan, for a target typed in the box. Enter runs the tool, Esc stops a run that is going. The run is a background task that queues its
/// lines; <see cref="Tick"/> moves them into the output.
/// </summary>
public sealed class NetworkToolsModel : ObservableModel, IDisposable
{
    public const string Footer = "Tab tool/target/output  Enter run  Esc stop/close";

    private const int MaxOutputLines = 2000;

    public static readonly IReadOnlyList<ToolChoice> Tools =
    [
        new(NetworkToolKind.Ping, "Ping", "Send echo requests to a host and time the replies."),
        new(NetworkToolKind.Traceroute, "Traceroute", "Show the routers between this computer and a host."),
        new(NetworkToolKind.DnsLookup, "DNS lookup", "Resolve a host name to its addresses."),
        new(NetworkToolKind.ReverseDns, "Reverse DNS", "Find the host name registered for an IP address."),
        new(NetworkToolKind.Whois, "Whois", "Ask the registry who holds a domain or an address."),
        new(NetworkToolKind.PortCheck, "Port check", "See whether a TCP port accepts connections. Type host:port."),
        new(NetworkToolKind.HttpHeaders, "HTTP headers", "Request a web address and show the response headers."),
        new(NetworkToolKind.Scan, "Subnet scan", "Ping every address in a subnet such as 192.168.1.0/24."),
    ];

    private readonly INetworkToolService _service;
    private readonly ConcurrentQueue<string> _pending = new();
    private readonly List<string> _lines = [];
    private IReadOnlyList<string> _output = [];
    private ToolChoice _tool = Tools[0];
    private string _target = string.Empty;
    private string _status = Tools[0].Description;
    private CancellationTokenSource? _cancellation;
    private Task<string>? _run;

    public NetworkToolsModel(INetworkToolService service) => _service = service;

    public ToolChoice Tool
    {
        get => _tool;
        set
        {
            if (Set(ref _tool, value) && !IsRunning)
            {
                Status = value.Description;
            }
        }
    }

    public string Target { get => _target; set => Set(ref _target, value); }

    public IReadOnlyList<string> Output
    {
        get => _output;
        private set
        {
            _output = value;
            OnPropertyChanged(nameof(Output));
        }
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsRunning => _run is not null;

    public void Run()
    {
        if (_run is not null)
        {
            return;
        }
        var target = _target.Trim();
        if (target.Length == 0)
        {
            Status = "Type a host name or an address first.";
            return;
        }
        _lines.Clear();
        _pending.Clear();
        Output = [];
        Status = "Running…";
        _cancellation?.Dispose();
        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        var kind = _tool.Kind;
        _run = Task.Run(async () =>
        {
            try
            {
                await _service.RunAsync(kind, target, _pending.Enqueue, token);
                return "Finished.";
            }
            catch (OperationCanceledException)
            {
                return "Stopped.";
            }
            catch (Exception exception)
            {
                return exception.Message;
            }
        }, CancellationToken.None);
    }

    public void Stop() => _cancellation?.Cancel();

    public void Tick()
    {
        // The end is read before the queue is drained: every line is queued before the run ends, so none is missed.
        var finished = _run is { IsCompleted: true } done ? done.Result : null;
        var changed = false;
        while (_pending.TryDequeue(out var line))
        {
            if (_lines.Count < MaxOutputLines)
            {
                _lines.Add(line);
                changed = true;
            }
        }
        if (changed)
        {
            Output = [.. _lines];
        }
        if (finished is not null)
        {
            _run = null;
            Status = finished;
        }
    }

    public void Dispose()
    {
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        _cancellation = null;
    }
}
