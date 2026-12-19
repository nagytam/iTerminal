using iConsole.Localization;
using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Model;
using iConsole.Services;
using iTerminal.Presentation.Model.UnitConverter;
using iTerminal.Presentation.Controls;

using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Controls;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Alt+Shift+F5: the unit converter, a category, a unit to convert from and one to convert to. Its layout is in <c>UnitConverterDialog.xaml</c>.</summary>
public sealed partial class UnitConverterDialog : SplitPaneXamlDialog
{
    private sealed class UnitConverterActionCommand(Action action) : Command
    {
        public override Task ExecuteAsync(object? args)
        {
            action();
            return Task.CompletedTask;
        }
    }

    private readonly UnitConverterEngine _engine = new();


    private readonly Button _swapButton;

    public UnitConverterDialog(IThemeService themeService, IServiceProvider services)
        : base(iConsole.Localization.UiText.Get("Dialog.UnitConverter", "Unit Converter"), themeService)
    {
        InitializeComponent(services);
        CategoryList.Model.TransformItem = TransformCategory;
        FromList.Model.TransformItem = TransformUnit;
        ToList.Model.TransformItem = TransformUnit;
        ValueBox.Label = iConsole.Localization.UiText.Get("Label.Value", "Value");
        ValueBox.Text = _engine.InputText;
        _swapButton = new Button(iConsole.Localization.UiText.Get("Button.Swap", "Swap"), new UnitConverterActionCommand(SwapUnits), themeService) { HotKeyChar = 'S' };
        Board.Add(_swapButton);
        CategoryList.Items.ReplaceAll(Enum.GetValues<UnitCategory>());
        CategoryList.UpdateModel();
        RepopulateUnitLists();
    }

    protected override IControl? InitialFocus => ValueBox;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.85;


    private int _categoryTextWidth;

    private ListItem<UnitCategory> TransformCategory(UnitCategory category, CancellationToken cancellationToken)
    {
        string name = UnitCatalog.GetCategoryName(category);
        if (_categoryTextWidth > 2 && name.Length > _categoryTextWidth - 1)
        {
            name = name[..(_categoryTextWidth - 2)] + "…";
        }

        return new(category) { Value = name, IsEnabled = true };
    }

    private int _unitTextWidth;

    private ListItem<UnitDefinition> TransformUnit(UnitDefinition unit, CancellationToken cancellationToken)
    {
        string text = $"{unit.Name} ({unit.Symbol})";
        if (_unitTextWidth > 2 && text.Length > _unitTextWidth - 1)
        {
            text = text[..(_unitTextWidth - 2)] + "…";
        }

        return new(unit) { Value = text, IsEnabled = true };
    }

    private void RepopulateUnitLists()
    {
        FromList.Items.ReplaceAll(_engine.Units.ToList());
        ToList.Items.ReplaceAll(_engine.Units.ToList());
        FromList.UpdateModel();
        ToList.UpdateModel();
        SyncListCursorsFromEngine();
    }

    private void SyncListCursorsFromEngine()
    {
        FromList.ScrollableModel.CursorPosition.Y = _engine.FromUnitIndex;
        ToList.ScrollableModel.CursorPosition.Y = _engine.ToUnitIndex;
    }

    private void SwapUnits()
    {
        _engine.SwapUnits();
        SyncListCursorsFromEngine();
        StateHasChanged();
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();

        var iw = Math.Max(0, (int)ViewSize.Width - 2);
        var ih = Math.Max(0, (int)ViewSize.Height - 2);
        if (iw > 0 && ih > 0)
        {
            const int headerRows = 3;
            const int footerRows = 3;
            var listHeight = Math.Max(1, ih - headerRows - footerRows);
            var listY = 1 + headerRows;

            var categoryWidth = Math.Max(10, Math.Min(22, iw / 3));
            var unitsWidth = Math.Max(1, iw - categoryWidth);
            var fromWidth = Math.Max(1, unitsWidth / 2);
            var toWidth = Math.Max(1, unitsWidth - fromWidth);

            Surface.Place(CategoryList, 1, listY, categoryWidth, listHeight);

            Surface.Place(FromList, 1 + categoryWidth, listY, fromWidth, listHeight);

            Surface.Place(ToList, 1 + categoryWidth + fromWidth, listY, toWidth, listHeight);

            if (categoryWidth != _categoryTextWidth)
            {
                _categoryTextWidth = categoryWidth;
                CategoryList.Items.ReplaceAll(Enum.GetValues<UnitCategory>());
                CategoryList.UpdateModel();
            }

            int unitTextWidth = Math.Min(fromWidth, toWidth);
            if (unitTextWidth != _unitTextWidth)
            {
                _unitTextWidth = unitTextWidth;
                RepopulateUnitLists();
            }

            var inputY = listY + listHeight + 1;
            var inputWidth = Math.Max(1, iw - 12);
            Surface.Place(ValueBox, 1, inputY, inputWidth, 1);
            ValueBox.ScrollableModel.ViewSize = ValueBox.ViewSize;

            Surface.Place(_swapButton, 1 + inputWidth + 1, inputY, 10, 1);
        }
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Tab", UiText.Get("DialogHint.MoveCategoryUnitsValue", "Move between the category, the units and the value"));
        yield return ("Esc", iConsole.Localization.UiText.Get("Common.Close", "Close"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.ConsoleKey == ConsoleKey.Escape && !keyEvent.Control && !keyEvent.Shift && !keyEvent.Alt)
        {
            Close();
            return true;
        }

        var handled = await base.HandleKeyEventAsync(keyEvent);
        SyncEngineFromControls();
        return handled;
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        bool handled = await base.HandleMouseEventAsync(mouseEvent);
        if (handled)
        {
            SyncEngineFromControls();
        }

        return handled;
    }

    private void SyncEngineFromControls()
    {
        var categories = CategoryList.ListModel.ListItems;
        var categoryIndex = (int)CategoryList.ScrollableModel.CursorPosition.Y;
        if (categoryIndex >= 0 && categoryIndex < categories.Count)
        {
            var category = categories[categoryIndex].Item;
            if (category != _engine.Category)
            {
                _engine.SetCategory(category);
                RepopulateUnitLists();
            }
        }

        var fromIndex = (int)FromList.ScrollableModel.CursorPosition.Y;
        if (fromIndex != _engine.FromUnitIndex)
        {
            _engine.SetFromUnit(fromIndex);
        }

        var toIndex = (int)ToList.ScrollableModel.CursorPosition.Y;
        if (toIndex != _engine.ToUnitIndex)
        {
            _engine.SetToUnit(toIndex);
        }

        if (ValueBox.Text != _engine.InputText)
        {
            _engine.SetInputText(ValueBox.Text);
        }

        StateHasChanged();
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);

        if (ViewSize.IsEmpty)
        {
            return;
        }

        var colorScheme = ThemeService.CurrentColorScheme;
        var ix = (int)AbsolutePosition.X + 1;
        var iy = (int)AbsolutePosition.Y + 1;
        var iw = (int)ViewSize.Width - 2;
        var ih = (int)ViewSize.Height - 2;
        if (iw <= 0 || ih <= 0)
        {
            return;
        }

        WriteLine(buffer, ix, iy, iw, string.Format(iConsole.Localization.UiText.Get("Units.Heading", "Unit Converter — {0}"), UnitCatalog.GetCategoryName(_engine.Category)), colorScheme.Foreground, colorScheme.Background);

        var resultLine = ResultLine();
        var resultColor = string.IsNullOrEmpty(_engine.ResultText) ? colorScheme.Error : colorScheme.SelectedFocusedForeground;
        WriteLine(buffer, ix, iy + 1, iw, resultLine, resultColor, colorScheme.Background);

        // One heading per list, over the list itself and highlighted while it has focus. The three
        // lists stood side by side under a single band carrying the category name, and nothing said
        // which of the two unit lists was "from" and which "to".
        var categoryWidth = (int)CategoryList.ViewSize.Width;
        var fromWidth = (int)FromList.ViewSize.Width;
        var toWidth = iw - categoryWidth - fromWidth;
        DrawSectionHeader(buffer, ix, iy + 2, categoryWidth, UiText.Get("Units.Category", "Category"), CategoryList.IsFocused, colorScheme);
        DrawSectionHeader(buffer, ix + categoryWidth, iy + 2, fromWidth, UiText.Get("Units.From", "From"), FromList.IsFocused, colorScheme);
        DrawSectionHeader(buffer, ix + categoryWidth + fromWidth, iy + 2, toWidth, UiText.Get("Units.To", "To"), ToList.IsFocused, colorScheme);

        var footerY = iy + ih - 1;
        WriteLine(buffer, ix, footerY, iw, KeyHints.FitHints(iw), colorScheme.Foreground, colorScheme.Background);
    }

    internal static string KeyHints => iConsole.Localization.UiText.Get("Hints.UnitConverter", "Tab:next list  Up/Down:choose  type a value  Ctrl+S:swap units  Esc:close");

    internal string ResultLine()
    {
        var fromUnit = _engine.Units[_engine.FromUnitIndex];
        var toUnit = _engine.Units[_engine.ToUnitIndex];
        if (string.IsNullOrEmpty(_engine.ResultText))
        {
            return string.IsNullOrWhiteSpace(_engine.InputText)
                ? string.Format(UiText.Get("Units.TypeValue", "Type a value in {0} to convert it to {1}."), fromUnit.Name, toUnit.Name)
                : string.Format(UiText.Get("Units.NotANumber", "\"{0}\" is not a number."), _engine.InputText);
        }

        return $"{_engine.InputText} {fromUnit.Symbol}  =  {_engine.ResultText} {toUnit.Symbol}";
    }

}
