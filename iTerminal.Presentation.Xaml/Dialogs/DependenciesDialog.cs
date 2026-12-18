using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>The runtime dependencies to install or update. Its layout is in <c>DependenciesDialog.xaml</c>.</summary>
public sealed partial class DependenciesDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Space", "Tick or untick the component on this step");
        yield return ("Enter", "Next step; on the last step, install what is ticked");
        yield return ("P", "Skip the component for good: it stays listed, and Enter leaves it out");
        yield return ("S", "Skip the ticked offers and close");
    }

    public DependenciesDialog(IThemeService themeService, IServiceProvider services, DependenciesModel model)
        : base("Runtime dependencies", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        ViewModel.Tick();
    }

    public DependenciesModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => DependencyList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(90, Parent.ViewSize.Width), Math.Min(16, Parent.ViewSize.Height));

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
                case ConsoleKey.Spacebar:
                    ViewModel.Toggle();
                    return true;
                case ConsoleKey.Enter:
                    ViewModel.Install();
                    return true;
                case ConsoleKey.S:
                    ViewModel.SkipVersions();
                    Close();
                    return true;
                case ConsoleKey.P:
                    ViewModel.SkipForGood();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
