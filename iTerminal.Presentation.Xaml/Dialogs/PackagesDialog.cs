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

    /// <summary>95 percent of the screen, centred, as the original opens.</summary>
    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.95;

    public override IEnumerable<(string Key, string Description)> GetKeyHints() => PackagesModel.KeyHints;

    public override void OnIdle()
    {
        ViewModel.OutputRows = (int)OutputView.ViewSize.Height;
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
            if (ViewModel.IsTyping)
            {
                switch (keyEvent.ConsoleKey)
                {
                    case ConsoleKey.Enter:
                        ViewModel.Search();
                        PackageList.SetFocus();
                        return true;
                    case ConsoleKey.Escape:
                        ViewModel.CancelSearch();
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
                case ConsoleKey.PageUp:
                    ViewModel.ScrollOutput(-10);
                    return true;
                case ConsoleKey.PageDown:
                    ViewModel.ScrollOutput(10);
                    return true;
                case ConsoleKey.S:
                    ViewModel.BeginSearch();
                    QueryBox.SetFocus();
                    return true;
                case ConsoleKey.I when !ViewModel.IsRunning:
                    ViewModel.ShowInstalled();
                    return true;
                case ConsoleKey.R when !ViewModel.IsRunning:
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
