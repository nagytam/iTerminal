using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Command > Compare files: two files side by side. Its layout is in <c>FileDiffDialog.xaml</c>.</summary>
public sealed partial class FileDiffDialog : XamlDialog
{
    public FileDiffDialog(IThemeService themeService, IServiceProvider services, string left, string right)
        : base("Compare files", themeService)
    {
        ViewModel = new FileDiffModel(left, right);
        InitializeComponent(services, ViewModel);
        ViewModel.Start();
    }

    public FileDiffModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => RowList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width, Parent.ViewSize.Height);

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        if (RowList.ViewSize.Width > 0)
        {
            ViewModel.Width = (int)RowList.ViewSize.Width;
        }
    }

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.N:
                    ViewModel.Jump(next: true);
                    return true;
                case ConsoleKey.P:
                    ViewModel.Jump(next: false);
                    return true;
                case ConsoleKey.W:
                    ViewModel.ToggleWhitespace();
                    return true;
                case ConsoleKey.C:
                    ViewModel.ToggleCase();
                    return true;
                case ConsoleKey.F4:
                    ViewModel.ToggleHex();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
