using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>The music tag editor, for MP3 and FLAC. Its layout is in <c>TagsDialog.xaml</c>.</summary>
public sealed partial class TagsDialog : FormXamlDialog
{
    public TagsDialog(IThemeService themeService, IServiceProvider services, TagsModel model, string name)
        : base($"Tags — {name}", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public TagsModel ViewModel { get; }

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(70, Parent.ViewSize.Width), Math.Min(13, Parent.ViewSize.Height));

    /// <summary>Enter starts the save; the dialog closes when it has gone through.</summary>
    public override bool Accept()
    {
        ViewModel.Save();
        return false;
    }

    public override void OnIdle()
    {
        if (ViewModel.Tick())
        {
            Close();
            return;
        }
        base.OnIdle();
    }
}

/// <summary>The text of a JPEG or a PNG. Its layout is in <c>ImageTextDialog.xaml</c>.</summary>
public sealed partial class ImageTextDialog : FormXamlDialog
{
    public ImageTextDialog(IThemeService themeService, IServiceProvider services, ImageTextModel model, string name)
        : base($"Image text — {name}", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public ImageTextModel ViewModel { get; }

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(70, Parent.ViewSize.Width), Math.Min(10, Parent.ViewSize.Height));

    public override bool Accept()
    {
        ViewModel.Save();
        return false;
    }

    public override void OnIdle()
    {
        if (ViewModel.Tick())
        {
            Close();
            return;
        }
        base.OnIdle();
    }
}
