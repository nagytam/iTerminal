using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+Shift+B: the performance benchmark. Its layout is in <c>BenchmarkDialog.xaml</c>.</summary>
public sealed partial class BenchmarkDialog : XamlDialog
{
    public BenchmarkDialog(IThemeService themeService, IServiceProvider services, BenchmarkModel model)
        : base("Performance benchmark", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public BenchmarkModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => ScoreList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(78, Parent.ViewSize.Width), Parent.ViewSize.Height);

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

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.Enter)
            {
                ViewModel.Run();
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.Escape && ViewModel.IsRunning)
            {
                ViewModel.Stop();
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
