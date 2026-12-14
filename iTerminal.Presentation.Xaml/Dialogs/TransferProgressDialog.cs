using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// The window a copy or move shows while it runs: the row being copied, the bar, and the files and bytes done. It closes by itself when the
/// run is over; Esc cancels a run that is still going. Its layout is in <c>TransferProgressDialog.xaml</c>.
/// </summary>
public sealed partial class TransferProgressDialog : XamlDialog
{
    public TransferProgressDialog(IThemeService themeService, IServiceProvider services, TransferProgressModel model)
        : base(model.Title, themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public TransferProgressModel ViewModel { get; }

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(70, Parent.ViewSize.Width), Math.Min(7, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        if (ViewModel.Finished)
        {
            Close();
        }
        base.OnIdle();
    }

    /// <summary>Esc, or a close while the run goes on, stops it before its next row.</summary>
    public override void Close()
    {
        ViewModel.Cancel();
        base.Close();
    }
}
