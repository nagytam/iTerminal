using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Alt+F8: the package manager. Its layout is in <c>PackagesDialog.xaml</c>.</summary>
public sealed partial class PackagesDialog : XamlDialog
{
    public PackagesDialog(IThemeService themeService, IServiceProvider services, PackagesModel model)
        : base("Packages", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public PackagesModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => PackageList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(130, Parent.ViewSize.Width), Math.Min(24, Parent.ViewSize.Height));

    public override IEnumerable<(string Key, string Description)> GetKeyHints() => PackagesModel.KeyHints;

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
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            if (ViewModel.IsAsking)
            {
                ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
                return true;
            }
            if (QueryBox.IsFocused)
            {
                if (keyEvent.ConsoleKey is ConsoleKey.Enter or ConsoleKey.Escape)
                {
                    if (keyEvent.ConsoleKey == ConsoleKey.Enter)
                    {
                        ViewModel.Search();
                    }
                    PackageList.SetFocus();
                    return true;
                }
                return await base.HandleKeyEventAsync(keyEvent);
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter or ConsoleKey.Spacebar:
                    ViewModel.AskMainAction();
                    return true;
                case ConsoleKey.S:
                    QueryBox.SetFocus();
                    QueryBox.SelectAll();
                    return true;
                case ConsoleKey.I:
                    ViewModel.ShowInstalled();
                    return true;
                case ConsoleKey.R:
                    ViewModel.Refresh();
                    return true;
                case ConsoleKey.X:
                    ViewModel.Stop();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
