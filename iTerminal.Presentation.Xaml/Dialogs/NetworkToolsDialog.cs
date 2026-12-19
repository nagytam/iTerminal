using System.Collections.Concurrent;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Controls.ScrollBar;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Controls;
using iConsole.Localization;
using iConsole.Model;
using iConsole.Services;
using iTerminal.Application.Services.NetworkTools;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Ping, traceroute, DNS lookups, whois, a port check and web headers for a typed host, the output as it arrives. Its layout is in
/// <c>NetworkToolsDialog.xaml</c>.
/// </summary>
public sealed partial class NetworkToolsDialog : XamlDialog
{
    internal const int MaxOutputLines = 2000;

    private static readonly NetworkToolKind[] Kinds = Enum.GetValues<NetworkToolKind>();

    public sealed record ToolChoice(NetworkToolKind Kind, string Name, string Description);

    private readonly INetworkToolService _service;
    private readonly ConcurrentQueue<string> _pending = new();

    private CancellationTokenSource? _cancellation;
    private volatile bool _running;
    private volatile string? _finishedStatus;
    private int _written;
    private Task _run = Task.CompletedTask;

    public NetworkToolsDialog(IThemeService themeService, IServiceProvider services, INetworkToolService service)
        : base(UiText.Get("Dialog.NetworkTools", "Network tools"), themeService)
    {
        _service = service;
        InitializeComponent(services);

        ToolBox.Label = UiText.Get("NetworkTools.Field.Tool", "Tool");
        ToolBox.DisplaySelector = choice => choice.Name;
        ToolBox.MaxDropDownRows = Kinds.Length;
        ToolBox.SetItems(Kinds.Select(kind => new ToolChoice(kind, NameOf(kind), DescriptionOf(kind))));
        ToolBox.SelectedIndex = 0;
        TargetBox.Label = UiText.Get("NetworkTools.Field.Target", "Target");
        OutputBox.EmptyText = UiText.Get("NetworkTools.Empty", "Choose a tool, type a target and press Enter.");
        ScrollBar.ScrollBarOrientation = Orientation.Vertical;
        ScrollBar.ScrollableModel = OutputBox.ScrollableModel;
        ShowDescription();
    }

    protected override IControl? InitialFocus => ToolBox;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.8;



    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        int inner = (int)ViewSize.Width - 2;
        int height = (int)ViewSize.Height - 2;
        if (inner > 0 && height > 0)
        {
            int width = Math.Max(6, inner - 2);
            Surface.Place(ToolBox, 1, 1, width, 1);
            Surface.Place(TargetBox, 1, 2, width, 1);
            TargetBox.ScrollableModel.ViewSize = TargetBox.ViewSize;
            Surface.Place(DescriptionLabel, 1, 3, Math.Max(1, inner - 2), 1);
            // The output takes every row between the description and the status line, with the scroll bar on its right edge.
            int outputHeight = Math.Max(1, height - 5);
            Surface.Place(OutputBox, 1, 4, Math.Max(1, inner - 1), outputHeight);
            OutputBox.ScrollableModel.ViewSize = OutputBox.ViewSize;
            Surface.Place(ScrollBar, inner, 4, 1, outputHeight);
            Surface.Place(StatusLabel, 1, height, Math.Max(1, inner - 2), 1);
        }
    }


    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (_running)
        {
            yield return ("Esc", UiText.Get("NetworkTools.Hint.Stop", "Stop the run"));
            yield break;
        }

        yield return ("Enter", UiText.Get("NetworkTools.Hint.Run", "Run the tool"));
        yield return ("Esc", UiText.Get("Common.Close", "Close"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        bool plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        if (plain && keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.Enter && !ToolBox.IsOpen)
        {
            Run();
            StateHasChanged();
            return true;
        }

        // Esc stops a run first; the next Esc closes the dialog.
        if (plain && keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.Escape && _running)
        {
            CancelRun();
            StateHasChanged();
            return true;
        }

        bool handled = await base.HandleKeyEventAsync(keyEvent);
        StateHasChanged();
        return handled;
    }

    public override void OnIdle()
    {
        // The outcome is read before the queue is drained: every line is queued before the outcome is set, so none is missed.
        string? finished = _finishedStatus;
        DrainOutput();
        if (finished is not null)
        {
            _finishedStatus = null;
            StatusLabel.Text = finished;
            ShowDescription();
        }

        base.OnIdle();
    }

    public override void Close()
    {
        if (!BeginClose()) return;
        CancelRun();
        base.Close();
    }

    internal void Run()
    {
        if (_running)
        {
            return;
        }

        string target = TargetBox.Text.Trim();
        if (target.Length == 0 || ToolBox.SelectedItem is not { } choice)
        {
            StatusLabel.Text = UiText.Get("NetworkTools.Status.NeedTarget", "Type a host name or an address first.");
            return;
        }

        OutputBox.Lines.Clear();
        _written = 0;
        while (_pending.TryDequeue(out _))
        {
            // Reading to the end is the whole job; there is nothing to do per item.
        }

        _finishedStatus = null;
        _running = true;
        StatusLabel.Text = UiText.Get("NetworkTools.Status.Running", "Running…");
        ShowDescription();

        _cancellation?.Dispose();
        CancellationTokenSource cancellation = _cancellation = new CancellationTokenSource();
        CancellationToken token = cancellation.Token;
        NetworkToolKind kind = choice.Kind;
        _run = Task.Run(async () =>
        {
            string outcome;
            try
            {
                await _service.RunAsync(kind, target, line => _pending.Enqueue(line), token);
                outcome = UiText.Get("NetworkTools.Status.Done", "Finished.");
            }
            catch (OperationCanceledException)
            {
                outcome = UiText.Get("NetworkTools.Status.Stopped", "Stopped.");
            }
            catch (Exception exception)
            {
                // A bad target or an unexpected failure says so on the status line rather than leaving "Running…" up.
                outcome = exception.Message;
            }
            finally
            {
                _running = false;
            }

            _finishedStatus = outcome;
        }, CancellationToken.None);
    }

    private void CancelRun()
    {
        _cancellation?.Cancel();
    }

    private void DrainOutput()
    {
        while (_pending.TryDequeue(out string? line))
        {
            if (_written == MaxOutputLines)
            {
                OutputBox.Lines.Add(UiText.Get("NetworkTools.Output.Cut", "… the output is longer; the first lines are kept."));
                _written++;
            }
            else if (_written < MaxOutputLines)
            {
                OutputBox.Lines.Add(line);
                _written++;
            }
        }
    }

    private void ShowDescription()
    {
        DescriptionLabel.Text = ToolBox.SelectedItem?.Description ?? string.Empty;
    }

    private static string NameOf(NetworkToolKind kind) => kind switch
    {
        NetworkToolKind.Ping => UiText.Get("NetworkTools.Tool.Ping", "Ping"),
        NetworkToolKind.Traceroute => UiText.Get("NetworkTools.Tool.Traceroute", "Traceroute"),
        NetworkToolKind.DnsLookup => UiText.Get("NetworkTools.Tool.DnsLookup", "DNS lookup"),
        NetworkToolKind.ReverseDns => UiText.Get("NetworkTools.Tool.ReverseDns", "Reverse DNS"),
        NetworkToolKind.Whois => UiText.Get("NetworkTools.Tool.Whois", "Whois"),
        NetworkToolKind.PortCheck => UiText.Get("NetworkTools.Tool.PortCheck", "Port check"),
        NetworkToolKind.HttpHeaders => UiText.Get("NetworkTools.Tool.HttpHeaders", "HTTP headers"),
        NetworkToolKind.Scan => UiText.Get("NetworkTools.Tool.Scan", "Subnet scan"),
        _ => kind.ToString(),
    };

    private static string DescriptionOf(NetworkToolKind kind) => kind switch
    {
        NetworkToolKind.Ping => UiText.Get("NetworkTools.Tool.Ping.Description", "Send echo requests to a host and time the replies."),
        NetworkToolKind.Traceroute => UiText.Get("NetworkTools.Tool.Traceroute.Description", "Show the routers between this computer and a host."),
        NetworkToolKind.DnsLookup => UiText.Get("NetworkTools.Tool.DnsLookup.Description", "Resolve a host name to its addresses."),
        NetworkToolKind.ReverseDns => UiText.Get("NetworkTools.Tool.ReverseDns.Description", "Find the host name registered for an IP address."),
        NetworkToolKind.Whois => UiText.Get("NetworkTools.Tool.Whois.Description", "Ask the registry who holds a domain or an address."),
        NetworkToolKind.PortCheck => UiText.Get("NetworkTools.Tool.PortCheck.Description", "See whether a TCP port on a host accepts connections. Type host:port."),
        NetworkToolKind.HttpHeaders => UiText.Get("NetworkTools.Tool.HttpHeaders.Description", "Request a web address and show the response headers."),
        NetworkToolKind.Scan => UiText.Get("NetworkTools.Tool.Scan.Description", "Ping every address in a subnet such as 192.168.1.0/24 and list the hosts that answer."),
        _ => string.Empty,
    };
}
