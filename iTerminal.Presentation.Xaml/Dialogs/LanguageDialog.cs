using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Ctrl+Shift+F3: the language of the interface. Up/Down move, Enter or Space applies and closes; a click only moves the cursor, so a
/// stray click cannot change the language of the whole interface. Its layout is in <c>LanguageDialog.xaml</c>.
/// </summary>
public sealed partial class LanguageDialog : FormXamlDialog
{
    private readonly INotificationService? _notifications;

    public LanguageDialog(IThemeService themeService, IServiceProvider services, ILocalizer localizer, INotificationService? notifications = null)
        : base(localizer.Get("Language.Title"), themeService)
    {
        ViewModel = new LanguageModel(localizer);
        _notifications = notifications;
        InitializeComponent(services, ViewModel);
    }

    public LanguageModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => LanguageList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(40, Parent.ViewSize.Width), Math.Min(ViewModel.Languages.Count + 3, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (ViewModel.Apply())
        {
            _notifications?.Notify(ViewModel.Current.Language.NativeName);
        }
        return true;
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.Spacebar && !keyEvent.Control && !keyEvent.Alt)
        {
            if (Accept())
            {
                Close();
            }
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
