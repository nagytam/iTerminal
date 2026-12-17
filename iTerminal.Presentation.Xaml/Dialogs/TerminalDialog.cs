using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>F2: the command line's commands and their output. Its layout is in <c>TerminalDialog.xaml</c>.</summary>
public sealed partial class TerminalDialog : XamlDialog
{
    public TerminalDialog(IThemeService themeService, IServiceProvider services, TerminalModel model)
        : base("Terminal", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        ViewModel.Tick();
    }

    public TerminalModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => OutputList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(80, Parent.ViewSize.Width), Math.Min(24, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        var command = ViewModel.Current?.Command;
        var title = command is null ? "Terminal" : $"Terminal - {command}";
        if (Title != title)
        {
            Title = title;
        }
        base.OnIdle();
    }
}
