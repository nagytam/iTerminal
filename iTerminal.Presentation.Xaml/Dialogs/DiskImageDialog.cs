using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Mounts or unmounts a disk image. Its layout is in <c>DiskImageDialog.xaml</c>.</summary>
public sealed partial class DiskImageDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", "Mount the image");
        yield return ("F8", "Unmount the image");
    }

    private readonly Action<string> _done;

    public DiskImageDialog(IThemeService themeService, IServiceProvider services, DiskImageModel model, Action<string> done)
        : base("Disk image", themeService)
    {
        ViewModel = model;
        _done = done;
        InitializeComponent(services, ViewModel);
        MountButton.Title = "Mount";
        MountButton.Command = new DialogButtonCommand("Mount", () => { ViewModel.Run(mount: true); return Task.CompletedTask; });
        UnmountButton.Title = "Unmount";
        UnmountButton.Command = new DialogButtonCommand("Unmount", () => { ViewModel.Run(mount: false); return Task.CompletedTask; });
        CancelButton.Title = "Cancel";
        CancelButton.HotKeyChar = iConsole.Localization.HotKeys.VisibleIn(CancelButton.Title, 'c');
        CancelButton.Command = new DialogButtonCommand("Cancel", () => { Close(); return Task.CompletedTask; });
    }

    public DiskImageModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => PathBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(90, Parent.ViewSize.Width), Math.Min(11, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        if (ViewModel.Done is { } done)
        {
            _done(done);
            Close();
        }
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.Enter)
            {
                ViewModel.Run(mount: true);
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.F8)
            {
                ViewModel.Run(mount: false);
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
