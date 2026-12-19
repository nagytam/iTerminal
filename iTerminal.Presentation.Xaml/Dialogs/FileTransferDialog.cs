using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>File transfer to a phone. Its layout is in <c>FileTransferDialog.xaml</c>.</summary>
public sealed partial class FileTransferDialog : XamlDialog
{
    public FileTransferDialog(IThemeService themeService, IServiceProvider services, FileTransferModel model)
        : base("File transfer", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public FileTransferModel ViewModel { get; }

    // The whole screen: the code is only drawn when all of it fits.
    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Dispose();
        base.Close();
    }
}
