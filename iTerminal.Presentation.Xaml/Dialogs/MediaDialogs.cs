using iConsole.Controls;
using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.Music;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>F3 on a picture. Its layout is in <c>PictureDialog.xaml</c>.</summary>
public sealed partial class PictureDialog : XamlDialog
{
    public PictureDialog(IThemeService themeService, IServiceProvider services, PictureModel model, string title)
        : base(title, themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        Screen.CanFocus = true;
    }

    public PictureModel ViewModel { get; }

    protected override IControl? InitialFocus => Screen;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        ViewModel.Tick((int)Screen.ViewSize.Width, (int)Screen.ViewSize.Height);
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.LeftArrow:
                    ViewModel.Step(-1);
                    return true;
                case ConsoleKey.RightArrow:
                    ViewModel.Step(1);
                    return true;
                case ConsoleKey.UpArrow:
                    ViewModel.Scroll(-1);
                    return true;
                case ConsoleKey.DownArrow:
                    ViewModel.Scroll(1);
                    return true;
                case ConsoleKey.R:
                    ViewModel.Turn(o => o.RotateClockwise());
                    return true;
                case ConsoleKey.L:
                    ViewModel.Turn(o => o.RotateCounterclockwise());
                    return true;
                case ConsoleKey.H:
                    ViewModel.Turn(o => o.MirrorHorizontal());
                    return true;
                case ConsoleKey.V:
                    ViewModel.Turn(o => o.MirrorVertical());
                    return true;
                case ConsoleKey.C:
                    ViewModel.ToggleColour();
                    return true;
                case ConsoleKey.I:
                    ViewModel.ToggleInformation();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>F3 on a video. Its layout is in <c>VideoDialog.xaml</c>.</summary>
public sealed partial class VideoDialog : XamlDialog
{
    public VideoDialog(IThemeService themeService, IServiceProvider services, VideoModel model, string title)
        : base(title, themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        Screen.CanFocus = true;
    }

    public VideoModel ViewModel { get; }

    protected override IControl? InitialFocus => Screen;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        ViewModel.Tick((int)Screen.ViewSize.Width, (int)Screen.ViewSize.Height);
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Dispose();
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            var step = TimeSpan.FromSeconds(keyEvent.Shift ? 30 : 5);
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Spacebar:
                    ViewModel.TogglePlayPause();
                    return true;
                case ConsoleKey.LeftArrow:
                    ViewModel.Seek(-step);
                    return true;
                case ConsoleKey.RightArrow:
                    ViewModel.Seek(step);
                    return true;
                case ConsoleKey.Home:
                    ViewModel.Restart();
                    return true;
                case ConsoleKey.S:
                    ViewModel.Stop();
                    return true;
                case ConsoleKey.C:
                    ViewModel.ToggleColour();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>F3 on a music file. Its layout is in <c>MusicViewerDialog.xaml</c>.</summary>
public sealed partial class MusicViewerDialog : XamlDialog
{
    private readonly IServiceProvider _services;

    public MusicViewerDialog(IThemeService themeService, IServiceProvider services, MusicViewerModel model, string title)
        : base(title, themeService)
    {
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        TagList.CanFocus = true;
    }

    public MusicViewerModel ViewModel { get; }

    protected override IControl? InitialFocus => TagList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width, Math.Min(18, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            var step = TimeSpan.FromSeconds(keyEvent.Shift ? 30 : 5);
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Spacebar:
                    ViewModel.TogglePlayPause();
                    return true;
                case ConsoleKey.Enter:
                    ViewModel.Play();
                    return true;
                case ConsoleKey.LeftArrow:
                    ViewModel.Seek(-step);
                    return true;
                case ConsoleKey.RightArrow:
                    ViewModel.Seek(step);
                    return true;
                case ConsoleKey.S:
                    ViewModel.Stop();
                    return true;
                case ConsoleKey.E:
                    await EditTagsAsync();
                    return true;
            }
            if (keyEvent.KeyChar is '+' or '-')
            {
                ViewModel.ChangeVolume(keyEvent.KeyChar == '+' ? 5 : -5);
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    private async Task EditTagsAsync()
    {
        var path = ViewModel.FilePath;
        if (!AudioTagWriter.CanWrite(path))
        {
            return;
        }
        var current = await Task.Run(() => MusicTagReader.ReadAll(path));
        var theme = (IThemeService)_services.GetService(typeof(IThemeService))!;
        await ShowDialogAsync(new TagsDialog(theme, _services, new TagsModel(path, current), Path.GetFileName(path)));
        ViewModel.Reload();
    }
}
