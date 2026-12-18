using iConsole.Data;
using iConsole.Localization;
using iConsole.Controls.Viewers;
using iConsole.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// F5 in the viewer: a byte offset, decimal or hexadecimal (<c>0x1F</c>, <c>1Fh</c>), and the viewer goes to the line it falls on. Enter goes
/// there and Esc closes; an offset past the end goes to the last line, and anything that is not an offset says so. Its layout is in
/// <c>GoToOffsetDialog.xaml</c>.
/// </summary>
public sealed partial class GoToOffsetDialog : FormXamlDialog
{
    private readonly ViewerModel _file;
    private readonly TextViewerControl _text;

    /// <summary>The box opens holding "0x0"; the first character typed replaces it rather than following it.</summary>
    private bool _replaceOnType = true;

    public GoToOffsetDialog(IThemeService themeService, IServiceProvider services, ViewerModel file, TextViewerControl text)
        : base(UiText.Get("Editor.GoToOffset", "Go to offset"), themeService)
    {
        _file = file;
        _text = text;
        ViewModel = new GoToOffsetModel();
        InitializeComponent(services, ViewModel);
        OffsetBox.Label = UiText.Get("Editor.Offset", "Offset");
    }

    public GoToOffsetModel ViewModel { get; }

    protected override Size? PreferredSize => new Size(64, 5);

    protected override bool IsForm => true;

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("0-9, 0x.., ..h", UiText.Get("Hint.TypeOffset", "Type the offset in decimal or hexadecimal"));
        yield return ("Enter", UiText.Get("Hint.GoToTheOffset", "Go to the offset"));
        yield return ("Esc", UiText.Get("Hint.CloseWithoutMoving", "Close without moving"));
    }

    /// <summary>Goes to the line the offset in the box falls on, and closes. False, and the reason on the dialog, when the box holds no offset.</summary>
    public override bool Accept()
    {
        if (!ViewModel.TryGetOffset(out long offset))
        {
            ViewModel.Message = GoToOffsetModel.NotAnOffset;
            MessageLine.ForegroundColor = ThemeService.CurrentColorScheme.Error;
            return false;
        }

        _text.ShowLine(_file.LineOf(offset), 0);
        ViewModel.Message = string.Empty;
        return true;
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (_replaceOnType && keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            if (keyEvent.KeyChar >= ' ' && keyEvent.KeyChar != '\u007F')
            {
                OffsetBox.Text = string.Empty;
                OffsetBox.ScrollableModel.CursorPosition.X = 0;
                OffsetBox.ScrollableModel.ScrollPosition.X = 0;
                _replaceOnType = false;
            }
            else if (keyEvent.ConsoleKey is ConsoleKey.Backspace or ConsoleKey.Delete or ConsoleKey.LeftArrow or ConsoleKey.RightArrow)
            {
                _replaceOnType = false;
            }
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }
}
