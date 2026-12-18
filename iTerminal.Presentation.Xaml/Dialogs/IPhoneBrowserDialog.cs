using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Alt+F11: the iPhone browser. The device list has the focus; Enter opens the chosen device in the panel and closes, R scans again.
/// Its layout is in <c>IPhoneBrowserDialog.xaml</c>.
/// </summary>
public sealed partial class IPhoneBrowserDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", "Connect to the chosen device");
        yield return ("R", "Search for devices again");
    }

    private readonly Action<Url> _open;

    public IPhoneBrowserDialog(IThemeService themeService, IServiceProvider services, IPhoneBrowserModel model, Action<Url> open)
        : base("iPhone browser", themeService)
    {
        ViewModel = model;
        _open = open;
        InitializeComponent(services, ViewModel);
        ViewModel.Scan();
    }

    public IPhoneBrowserModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => DeviceList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(76, Parent.ViewSize.Width), Math.Min(12, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.R)
            {
                ViewModel.Scan();
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.Enter && ViewModel.ChosenUrl() is { } url)
            {
                Close();
                _open(url);
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
