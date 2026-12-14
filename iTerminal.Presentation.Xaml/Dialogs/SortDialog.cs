using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Shift+F11: the order of the active panel, by name, extension, size or date, or as the drive lists it, and whether reversed. Up/Down
/// and Enter choose; the first letter of a key chooses it at once; R reverses and leaves the dialog open, since the direction is usually
/// wanted with a key. Its layout is in <c>SortDialog.xaml</c>.
/// </summary>
public sealed partial class SortDialog : FormXamlDialog
{
    private readonly Action<PanelOrder> _apply;

    public SortDialog(IThemeService themeService, IServiceProvider services, SortModel model, Action<PanelOrder> apply)
        : base(UiText.Get("Dialog.SortBy", "Sort by"), themeService)
    {
        ViewModel = model;
        _apply = apply;
        InitializeComponent(services, ViewModel);
        Choices.Show(ViewModel);
    }

    public SortModel ViewModel { get; }

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(34, Parent.ViewSize.Width), Math.Min(11, Parent.ViewSize.Height));

    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var colors = ThemeService.CurrentColorScheme;
        GetColor(colors, GetVisualState(), out var foreground, out _);
        var width = (int)ViewSize.Width;
        var footer = UiText.Get("Sort.Footer", " Enter:apply  Esc:close ").FitHints(Math.Max(0, width - 4));
        var bottom = Border.BottomLeft + Border.Horizontal.Repeat(width - 2) + Border.BottomRight;
        var line = new ConxelString(StringHelper.AlignCenter(bottom, footer), foreground, colors.Background);
        buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + ViewSize.Height - 1), new Size(line.Count, 1), line);
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        if (Root is not null)
        {
            Root.Position = new Position(2, 1);
            Root.ViewSize = new Size(Math.Max(1, ViewSize.Width - 4), ViewModel.Choices.Count + 2);
            Root.OnInitializeLayout();
        }
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Up/Down", UiText.Get("DialogHint.MoveOverSortModes", "Move the cursor over the sort modes"));
        yield return ("Home/End", UiText.Get("DialogHint.JumpFirstLastMode", "Jump to the first or last mode"));
        yield return ("Enter", UiText.Get("DialogHint.SortByModeUnderCursor", "Sort by the mode under the cursor"));
        yield return ("Letter", UiText.Get("DialogHint.SortByLetterAtOnce", "Sort by the mode marked with that letter at once"));
        yield return ("R/Space", UiText.Get("DialogHint.ReverseSortOrder", "Reverse the sort order"));
    }

    public override bool Accept()
    {
        _apply(ViewModel.Chosen);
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
                    return Reverse();
            }
            if (char.ToLowerInvariant(keyEvent.KeyChar) == 'r')
            {
                return Reverse();
            }
            if (ViewModel.ChoiceFor(keyEvent.KeyChar) is { } choice)
            {
                return Choose(choice);
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>A click on a key applies it, one on the Reversed line flips it; the wheel moves the cursor.</summary>
    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (mouseEvent.WheelDelta != 0 && AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            return MoveTo(Cursor + (mouseEvent.WheelDelta > 0 ? -1 : 1));
        }
        if (mouseEvent.LeftClicked && mouseEvent.Position.X >= Choices.AbsolutePosition.X
            && mouseEvent.Position.X < Choices.AbsolutePosition.X + Choices.ViewSize.Width)
        {
            var row = (int)(mouseEvent.Position.Y - Choices.AbsolutePosition.Y);
            if (row >= 0 && row < ViewModel.Choices.Count)
            {
                return Choose(ViewModel.Choices[row]);
            }
            // The keys, a blank line, then the Reversed line.
            if (row == ViewModel.Choices.Count + 1)
            {
                return Reverse();
            }
        }
        return await base.HandleMouseEventAsync(mouseEvent);
    }

    private int Cursor => ViewModel.Choices.ToList().FindIndex(choice => choice == ViewModel.Current);

    private bool MoveTo(int row)
    {
        ViewModel.Current = ViewModel.Choices[Math.Clamp(row, 0, ViewModel.Choices.Count - 1)];
        Choices.Show(ViewModel);
        return true;
    }

    private bool Reverse()
    {
        ViewModel.Reverse();
        Choices.Show(ViewModel);
        return true;
    }

    private bool Choose(SortChoice choice)
    {
        ViewModel.Current = choice;
        _apply(ViewModel.Chosen);
        Close();
        return true;
    }
}
