using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Graphics;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.Music;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>F3 on a picture. Its layout is in <c>PictureDialog.xaml</c>.</summary>
public sealed partial class PictureDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Left/Right", "Previous or next picture");
        yield return ("Up/Down", "Scroll the picture");
        yield return ("R/L", "Rotate clockwise or counterclockwise");
        yield return ("H/V", "Mirror horizontally or vertically");
        yield return ("C", "Switch colour on or off");
        yield return ("I", "Show or hide the information");
        yield return ("E", "Edit the picture");
    }

    public PictureDialog(IThemeService themeService, IServiceProvider services, PictureModel model, string title)
        : base(title, themeService)
    {
        _theme = themeService;
        _services = services;
        _overlay = (SixelOverlay?)services.GetService(typeof(SixelOverlay));
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        Screen.CanFocus = true;
    }

    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;
    private readonly SixelOverlay? _overlay;
    private bool _covered;
    private bool _closed;

    public override void Close()
    {
        _closed = true;
        _overlay?.Hide(this);
        base.Close();
    }

    public PictureModel ViewModel { get; }

    protected override IControl? InitialFocus => Screen;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        ViewModel.Tick((int)Screen.ViewSize.Width, (int)Screen.ViewSize.Height);
        if (ViewModel.Bitmap is { } bitmap && !_covered && !_closed && Parent is not null)
        {
            // The terminal draws the bitmap over the blank cells, centred.
            _overlay?.Show(this, (int)Screen.AbsolutePosition.X + (int)(Screen.ViewSize.Width - bitmap.Columns) / 2,
                (int)Screen.AbsolutePosition.Y + (int)(Screen.ViewSize.Height - bitmap.Rows) / 2, bitmap.Columns, bitmap.Rows, bitmap.Data, Color.Black);
        }
        else
        {
            _overlay?.Hide(this);
        }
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
                case ConsoleKey.E when ViewModel.Editable is { } current:
                    _covered = true;
                    _overlay?.Hide(this);
                    await ShowDialogAsync(new PictureEditDialog(_theme, _services, new PictureEditModel(ViewModel.FilePath, current), () =>
                    {
                        ViewModel.Reload();
                    }));
                    _covered = false;
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>E on a picture. Its layout is in <c>PictureEditDialog.xaml</c>.</summary>
public sealed partial class PictureEditDialog : XamlDialog
{
    private readonly Action _saved;

    public PictureEditDialog(IThemeService themeService, IServiceProvider services, PictureEditModel model, Action saved)
        : base("Edit metadata", themeService)
    {
        _saved = saved;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public PictureEditModel ViewModel { get; }

    protected override IControl? InitialFocus => DescriptionBox;

    public override void OnIdle()
    {
        if (ViewModel.Tick())
        {
            Close();
            _saved();
        }
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (TabCycle.Handle(keyEvent, DescriptionBox, ArtistBox, CopyrightBox, CommentBox))
        {
            return true;
        }
        if (keyEvent is { KeyPressType: KeyPressType.Down, ConsoleKey: ConsoleKey.Enter })
        {
            ViewModel.Save();
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>F3 on a video. Its layout is in <c>VideoDialog.xaml</c>.</summary>
public sealed partial class VideoDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Space", "Play or pause");
        yield return ("Left/Right", "Seek back or forward (Shift: a long step)");
        yield return ("Home", "Back to the start");
        yield return ("+/-", "Raise or lower the volume");
        yield return ("M", "Mute or unmute");
        yield return ("S", "Stop");
        yield return ("C", "Switch colour on or off");
    }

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
                case ConsoleKey.M:
                    ViewModel.ToggleMute();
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
}

/// <summary>F3 on a music file. Its layout is in <c>MusicViewerDialog.xaml</c>.</summary>
public sealed partial class MusicViewerDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Space", "Play or pause");
        yield return ("Enter", "Play from the start");
        yield return ("Left/Right", "Seek back or forward (Shift: a long step)");
        yield return ("+/-", "Raise or lower the volume");
        yield return ("M", "Mute or unmute");
        yield return ("S", "Stop this file");
        yield return ("E", "Edit the tags");
    }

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
        ViewModel.Tick((int)ProgressLine.ViewSize.Width);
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
                case ConsoleKey.M:
                    ViewModel.ToggleMute();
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
