using iTerminal.Application.Services.Sharing;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// File transfer: serves the selected local files over plain HTTP on the LAN and shows the address as text and as a QR code, so a phone
/// can download them. The share runs while the dialog is open. Starting and stopping happen on their own tasks.
/// </summary>
public sealed class FileTransferModel : ObservableModel, IDisposable
{
    public const string Warning = "Not encrypted: anyone on this network with the address can read the files.";

    public const string Footer = "Esc stop the share and close";

    private readonly IFileShareService _service;
    private readonly IReadOnlyList<string> _paths;
    private FileShareState? _shown;
    private string _url = string.Empty;
    private string _status = "Starting…";
    private IReadOnlyList<string> _code = [];
    private Task? _start;

    public FileTransferModel(IFileShareService service, IReadOnlyList<string> paths)
    {
        _service = service;
        _paths = paths;
        if (paths.Count == 0)
        {
            _status = "Select a file or folder first.";
        }
        else
        {
            _start = Task.Run(() => service.StartAsync(paths));
        }
    }

    public string Selection => $"Selected: {_paths.Count}";

    public string Url { get => _url; private set => Set(ref _url, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public IReadOnlyList<string> Code
    {
        get => _code;
        private set
        {
            _code = value;
            OnPropertyChanged(nameof(Code));
        }
    }

    public void Tick()
    {
        if (_start is null)
        {
            return;
        }
        var state = _service.State;
        if (ReferenceEquals(state, _shown))
        {
            return;
        }
        _shown = state;
        Url = state.Url ?? string.Empty;
        Code = state.QrModules is { } modules ? iConsole.Qr.QrTextRenderer.Render(modules) : [];
        Status = state.Status switch
        {
            FileShareStatus.Running => $"Requests served: {state.Requests}",
            FileShareStatus.Starting => "Starting…",
            FileShareStatus.Failed => state.Message switch
            {
                "FileTransfer.BindFailed" => "No port of 8080 to 8089 is free, or no LAN address was found.",
                "FileTransfer.Busy" => "A share is already running.",
                "FileTransfer.ContainsAt" => "This folder's path contains \"@/\" and cannot be shared.",
                _ => "Select a file or folder first.",
            },
            _ => "Stopped",
        };
    }

    public void Dispose()
    {
        if (_start is { } start)
        {
            _start = null;
            // The stop follows the start, so a dialog closed at once does not leave a share running.
            _ = start.ContinueWith(_ => _service.StopAsync(), TaskScheduler.Default);
        }
    }
}
