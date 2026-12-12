using iTerminal.Application.Panels;
using iConsole.Localization;
using iConsole.Controls;
using iConsole.Controls.Tabs;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Presentation.Model;
using iTerminal.Domain.Model;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Dialogs;

/// <summary>
/// How the two panels list a folder: each panel's order (what Shift+F11 sets, here for both at
/// once), and three things that hold for both — whether hidden entries are listed, whether folders
/// are kept ahead of files, and whether names are compared the way a person reads numbers.
///
/// <para>Like every page of this dialog, a change is the setting: it is written as it is made and
/// the panels behind the dialog re-order at once. There is no OK to press and nothing to lose by
/// Esc.</para>
/// </summary>
public class SettingsPanelsTabPage : TabPage
{
    private static readonly IReadOnlyList<PanelSortMode> Modes = SortDialog.Modes;

    private readonly ISettingsService _settingsService;
    private readonly IContentModelService? _contentModelService;
    private readonly ComboBox<PanelSortMode> _leftSort;
    private readonly CheckBox _leftReversed;
    private readonly ComboBox<PanelSortMode> _rightSort;
    private readonly CheckBox _rightReversed;
    private readonly CheckBox _showHidden;
    private readonly CheckBox _foldersFirst;
    private readonly CheckBox _naturalOrder;
    private readonly Label _hintLabel;
    private readonly Separator _orderRule;
    private readonly Separator _listingRule;

    /// <summary>True while the controls are being filled from the settings, so that filling them is not read as the user changing them.</summary>
    private bool _loading;

    public SettingsPanelsTabPage(
        ISettingsService settingsService,
        IContentModelService? contentModelService,
        IThemeService themeService)
        : base(iConsole.Localization.UiText.Get("SettingsTab.Panels", "6-Panels "), themeService)
    {
        HotConsoleKey = ConsoleKey.D6;
        _settingsService = settingsService ?? NullSettingsService.Instance;
        _contentModelService = contentModelService;

        _leftSort = CreateSortBox(OrderLabel("Settings.LeftOrder", "Left panel order"), themeService);
        _leftReversed = CreateCheckBox(iConsole.Localization.UiText.Get("Settings.Reversed", "Reversed"), themeService);
        _rightSort = CreateSortBox(OrderLabel("Settings.RightOrder", "Right panel order"), themeService);
        _rightReversed = CreateCheckBox(iConsole.Localization.UiText.Get("Settings.Reversed", "Reversed"), themeService);
        _showHidden = CreateCheckBox(iConsole.Localization.UiText.Get("Settings.ShowHidden", "Show hidden files and folders"), themeService);
        _foldersFirst = CreateCheckBox(iConsole.Localization.UiText.Get("Settings.FoldersFirst", "Keep folders ahead of files when sorting"), themeService);
        _naturalOrder = CreateCheckBox(iConsole.Localization.UiText.Get("Settings.NaturalOrder", "Sort numbers in names by value (file2 before file10)"), themeService);
        _hintLabel = new Label(iConsole.Localization.UiText.Get("Settings.OrderHint", "Shift+F11 changes the focused panel's order without coming here."), themeService);

        // Two titled rules group the page: what orders the panels, and what both of them list.
        _orderRule = new Separator(themeService) { Title = UiText.Get("Settings.Order", "Order") };
        _listingRule = new Separator(themeService) { Title = UiText.Get("Settings.Listing", "Listing") };

        // The first focusable control is where the cursor lands when the page is chosen.
        AddControl(_orderRule);
        AddControl(_leftSort);
        AddControl(_leftReversed);
        AddControl(_rightSort);
        AddControl(_rightReversed);
        AddControl(_listingRule);
        AddControl(_showHidden);
        AddControl(_foldersFirst);
        AddControl(_naturalOrder);
        AddControl(_hintLabel);
    }

    private ComboBox<PanelSortMode> CreateSortBox(string label, IThemeService themeService)
    {
        var box = new ComboBox<PanelSortMode>(themeService) { Label = label, DisplaySelector = PanelSort.DisplayName };
        box.SetItems(Modes);
        box.ValueChanged += OnChanged;
        return box;
    }

    /// <summary>Both order boxes are labelled to the same width, whatever the language, so their fields line up.</summary>
    private static string OrderLabel(string key, string english)
    {
        int width = Math.Max(UiText.Get("Settings.LeftOrder", "Left panel order").Length, UiText.Get("Settings.RightOrder", "Right panel order").Length);
        return UiText.Get(key, english).PadRight(width);
    }

    private CheckBox CreateCheckBox(string label, IThemeService themeService)
    {
        var box = new CheckBox(themeService) { Label = label };
        box.ValueChanged += OnChanged;
        return box;
    }

    public PanelSort LeftSort
    {
        get => Read(_leftSort, _leftReversed);
        set => Write(_leftSort, _leftReversed, value);
    }

    public PanelSort RightSort
    {
        get => Read(_rightSort, _rightReversed);
        set => Write(_rightSort, _rightReversed, value);
    }

    public PanelViewOptions ViewOptions
    {
        get => new(_showHidden.IsChecked, _foldersFirst.IsChecked, _naturalOrder.IsChecked);
        set
        {
            _showHidden.IsChecked = value.ShowHidden;
            _foldersFirst.IsChecked = value.FoldersFirst;
            _naturalOrder.IsChecked = value.NaturalOrder;
        }
    }

    private static PanelSort Read(ComboBox<PanelSortMode> box, CheckBox reversed)
    {
        var mode = box.SelectedIndex >= 0 && box.SelectedIndex < Modes.Count ? Modes[box.SelectedIndex] : PanelSortMode.AsListed;

        // The drive's own order has no reverse: a box left ticked beside it means nothing.
        return new PanelSort(mode, mode != PanelSortMode.AsListed && reversed.IsChecked);
    }

    private static void Write(ComboBox<PanelSortMode> box, CheckBox reversed, PanelSort sort)
    {
        box.SelectedIndex = Math.Max(0, Modes.ToList().IndexOf(sort.Mode));
        reversed.IsChecked = sort.Descending;
    }

    public override Task OnInitializeAsync()
    {
        Load();
        return base.OnInitializeAsync();
    }

    /// <summary>Fills the page from what is saved — which Shift+F11 may have changed since it was last shown.</summary>
    public void Load()
    {
        _loading = true;
        try
        {
            LeftSort = PanelSort.Parse(_settingsService.Get(PanelSort.SettingsKey(ContentModelService.Left)));
            RightSort = PanelSort.Parse(_settingsService.Get(PanelSort.SettingsKey(ContentModelService.Right)));
            ViewOptions = PanelViewOptionsSettings.Load(_settingsService);
        }
        finally
        {
            _loading = false;
        }
    }

    private void OnChanged(object? sender, EventArgs e)
    {
        if (!_loading)
        {
            Apply();
        }
    }

    /// <summary>Saves what the page shows and puts the open panels in that order.</summary>
    public void Apply()
    {
        var left = LeftSort;
        var right = RightSort;
        var options = ViewOptions;
        _settingsService.Set(PanelSort.SettingsKey(ContentModelService.Left), left.Serialize());
        _settingsService.Set(PanelSort.SettingsKey(ContentModelService.Right), right.Serialize());
        options.Save(_settingsService);

        foreach (var model in _contentModelService?.ContentModels?.AsSnapshot() ?? [])
        {
            if (model is not ISortableContentModel sortable)
            {
                continue;
            }

            sortable.SetViewOptions(options);
            if (model.Name == ContentModelService.Left)
            {
                sortable.SetSort(left);
            }
            else if (model.Name == ContentModelService.Right)
            {
                sortable.SetSort(right);
            }
        }
    }

    /// <summary>The rows the page needs with its blank spacer rows: below this height they are dropped.</summary>
    private const int RoomyHeight = 11;

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();

        const int ReversedWidth = 14;
        var sortWidth = Math.Max(20, ViewSize.Width - ReversedWidth - 2);

        // A page is as tall as the dialog allows, which on a short terminal is fewer rows than it has controls: the ones below the page
        // were painted over the dialog's frame. Short pages lose their blank spacer rows first, and a control that still has no row
        // gets no height, so it paints nothing.
        var height = (int)ViewSize.Height;
        var gap = height < RoomyHeight ? 0 : 1;

        void Place(Control control, long x, int y, long width)
        {
            control.Position = new Position(x, y);
            control.ViewSize = new Size(width, y < height ? 1 : 0);
        }

        Place(_orderRule, 0, 0, ViewSize.Width);

        var leftRow = 1;
        var rightRow = leftRow + 1 + gap;
        Place(_leftSort, 0, leftRow, sortWidth);
        Place(_leftReversed, sortWidth + 2, leftRow, ReversedWidth);
        Place(_rightSort, 0, rightRow, sortWidth);
        Place(_rightReversed, sortWidth + 2, rightRow, ReversedWidth);

        var listingRow = rightRow + 1 + gap;
        Place(_listingRule, 0, listingRow, ViewSize.Width);

        var row = listingRow + 1;
        foreach (var checkBox in new[] { _showHidden, _foldersFirst, _naturalOrder })
        {
            Place(checkBox, 0, row++, ViewSize.Width);
        }

        Place(_hintLabel, 0, row + gap, ViewSize.Width);
    }
}
