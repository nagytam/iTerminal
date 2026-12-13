using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.SystemInfo;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+F11: the system report, kept current while it is open. Its layout is in <c>SystemInfoDialog.xaml</c>.</summary>
public sealed partial class SystemInfoDialog : XamlDialog
{
    public SystemInfoDialog(IThemeService themeService, IServiceProvider services, ISystemSampler sampler)
        : base("System information", themeService)
    {
        ViewModel = new SystemInfoModel(sampler);
        InitializeComponent(services, ViewModel);
        ViewModel.Start();
    }

    public SystemInfoModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => ReportList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width * 9 / 10, Parent.ViewSize.Height * 9 / 10);

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override void Close()
    {
        ViewModel.Stop();
        base.Close();
    }
}
