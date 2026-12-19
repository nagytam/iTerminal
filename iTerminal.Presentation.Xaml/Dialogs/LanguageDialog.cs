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
        LanguageList.Show(ViewModel);
    }

    public LanguageModel ViewModel { get; }

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(32, Parent.ViewSize.Width), Math.Min(ViewModel.Languages.Count + 4, Parent.ViewSize.Height));

    protected override string BorderFooter => $" Enter:{ViewModel.Localizer.Get("Common.Apply").ToLower(ViewModel.Localizer.Culture)}  Esc:{ViewModel.Localizer.Get("Common.Close").ToLower(ViewModel.Localizer.Culture)} ";

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        if (Root is not null)
        {
            Root.Position = new Position(2, 1);
            Root.ViewSize = new Size(Math.Max(1, ViewSize.Width - 4), ViewModel.Languages.Count);
            Root.OnInitializeLayout();
        }
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Up/Down", UiText.Get("DialogHint.ChooseLanguage", "Choose a language"));
        yield return ("Home/End", UiText.Get("DialogHint.JumpFirstLastLanguage", "Jump to the first or last language"));
        yield return ("Enter/Space", UiText.Get("DialogHint.UseChosenLanguage", "Use the chosen language"));
    }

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
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.UpArrow:
                    return MoveTo(Cursor - 1);
                case ConsoleKey.DownArrow:
                    return MoveTo(Cursor + 1);
                case ConsoleKey.Home:
                    return MoveTo(0);
                case ConsoleKey.End:
                    return MoveTo(int.MaxValue);
                case ConsoleKey.Spacebar:
                    if (Accept())
                    {
                        Close();
                    }
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>A click moves the cursor, and the wheel does; neither changes the language.</summary>
    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (mouseEvent.WheelDelta != 0 && AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            return MoveTo(Cursor + (mouseEvent.WheelDelta > 0 ? -1 : 1));
        }
        var row = (int)(mouseEvent.Position.Y - LanguageList.AbsolutePosition.Y);
        if (mouseEvent.LeftClicked && AbsoluteBoundRect.Contains(mouseEvent.Position) && row >= 0 && row < ViewModel.Languages.Count)
        {
            return MoveTo(row);
        }
        return await base.HandleMouseEventAsync(mouseEvent);
    }

    private int Cursor => ViewModel.Languages.ToList().FindIndex(row => row == ViewModel.Current);

    private bool MoveTo(int row)
    {
        ViewModel.Current = ViewModel.Languages[Math.Clamp(row, 0, ViewModel.Languages.Count - 1)];
        LanguageList.Show(ViewModel);
        return true;
    }
}
