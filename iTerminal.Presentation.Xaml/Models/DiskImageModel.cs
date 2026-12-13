using iConsole.Data;
using iTerminal.Application.Services.Drives;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Command > Mount image: attaches an ISO, VHD or VHDX as a drive (Enter), or detaches one that was (F8), through
/// <see cref="IDriveActionsService"/>. Opened with the image under the cursor filled in. The action runs on a background task; the dialog
/// closes when it worked and keeps the message when it did not.
/// </summary>
public sealed class DiskImageModel(IDriveActionsService drives, string path) : ObservableModel
{
    private string _path = path;
    private string _message = "An .iso, .vhd or .vhdx file.";
    private Task<DriveActionResult>? _work;

    public string ImagePath
    {
        get => _path;
        set => Set(ref _path, value ?? string.Empty);
    }

    public string Message
    {
        get => _message;
        private set => Set(ref _message, value);
    }

    public static string Footer => "Enter mount  F8 unmount  Esc cancel";

    /// <summary>What the last action said once it worked; the dialog closes on it.</summary>
    public string? Done { get; private set; }

    public bool IsBusy => _work is not null;

    public void Run(bool mount)
    {
        if (_work is not null)
        {
            return;
        }
        if (!drives.IsSupported)
        {
            Message = "Disk images are mounted on Windows and Linux.";
            return;
        }
        var image = _path.Trim();
        if (image.Length == 0)
        {
            Message = "Type the path of an .iso, .vhd or .vhdx file.";
            return;
        }
        if (!DriveActionsService.IsImage(image))
        {
            Message = "Only .iso, .vhd and .vhdx files can be mounted.";
            return;
        }
        if (!File.Exists(image))
        {
            Message = $"{image} is not there.";
            return;
        }
        Message = mount ? "Mounting…" : "Unmounting…";
        _work = Task.Run(() => mount ? drives.MountImageAsync(image) : drives.UnmountImageAsync(image));
    }

    public void Tick()
    {
        if (_work is not { IsCompleted: true } work)
        {
            return;
        }
        _work = null;
        var result = work.IsFaulted ? new DriveActionResult(false, work.Exception?.GetBaseException().Message ?? "Failed.") : work.Result;
        if (result.Success)
        {
            Done = result.Message;
        }
        else
        {
            Message = result.Message;
        }
    }
}
