using iConsole.Controls;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The menu that opens at the pointer, the Menu key or Shift+F10 over a panel's row, and the bottom bar's switch menu: its entries in a
/// frame over the screen, the highlight moved with Up, Down, Home and End, a letter that starts an entry's title moving to it. Enter
/// and a click on an entry choose it, Esc and a click outside close it. It is modal: while it is shown the screen passes it every key
/// and mouse event first. The screen puts it on and takes it off the tree, and sets <see cref="Finished"/>. Its layout is in
/// <c>ContextMenuPopUp.xaml</c>.
/// </summary>
public sealed partial class ContextMenuPopUp : XamlPanel
{
    public ContextMenuPopUp(IThemeService themeService, IServiceProvider services, ContextMenuModel model)
        : base(themeService)
    {
        Model = model;
        CanFocus = true;
        InitializeComponent(services, Model);
        ViewSize = model.ViewSize;
        Rows.ScrollableModel.CursorPosition.Y = Math.Max(0, model.Selected);
    }

    /// <summary>The entries and the highlight.</summary>
    public ContextMenuModel Model { get; }

    /// <summary>
    /// Called with the entry chosen, or null when the menu was dismissed. The screen takes the menu off the tree before it runs the
    /// entry, so the entry can open a dialog.
    /// </summary>
    public Func<ContextMenuItem?, Task>? Finished { get; set; }

    /// <summary>Whether the screen has the menu on its tree.</summary>
    public bool IsShown { get; set; }

    /// <summary>Puts the top-left corner at <paramref name="point"/>, moved where it fits on the screen.</summary>
    public void PlaceAt(Position point, Size screen)
    {
        var at = PopoverPlacement.PlaceAtPoint(point, ViewSize, screen);
        var maxX = Math.Max(0, screen.Width - ViewSize.Width);
        var maxY = Math.Max(0, screen.Height - ViewSize.Height);
        Position = new Position(Math.Clamp(at.X, 0, maxX), Math.Clamp(at.Y, 0, maxY));
    }

    /// <summary>Puts the menu above the controls on the screen, so it is never drawn under the panels.</summary>
    public override void OnInitializeZOrder()
    {
        ZOrder = Parent is { Parent: null } screen ? ZOrderAboveVisibleControls(screen) : (Parent?.ZOrder + 1) ?? 1;
        foreach (var control in Controls.AsArray())
        {
            control.OnInitializeZOrder();
        }
        StateHasChanged();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (!IsShown)
        {
            yield break;
        }

        yield return ("Up/Down", UiText.Get("Hint.MoveOverItems", "Move over the items"));
        yield return ("Home/End", UiText.Get("Hint.FirstOrLastItem", "First or last item"));
        yield return ("Enter/Space", UiText.Get("Hint.RunOrOpenSubmenu", "Run the item, or open its submenu"));
        yield return ("Esc", UiText.Get("Hint.CloseMenu", "Close the menu"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return true;
        }

        // Ctrl and Alt chords are not the menu's: they go on to the screen, as the original's menu lets them.
        if (keyEvent.Control || keyEvent.Alt)
        {
            return false;
        }

        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.UpArrow:
                Model.Move(-1);
                break;
            case ConsoleKey.DownArrow:
                Model.Move(1);
                break;
            case ConsoleKey.Home:
                Model.First();
                break;
            case ConsoleKey.End:
                Model.Last();
                break;
            case ConsoleKey.Escape when !keyEvent.Shift:
                await FinishAsync(null);
                return true;
            case ConsoleKey.Enter or ConsoleKey.Spacebar:
                if (Model.Chosen is { } chosen)
                {
                    await FinishAsync(chosen);
                }
                return true;
            default:
                if (!keyEvent.Shift && char.IsLetterOrDigit(keyEvent.KeyChar))
                {
                    Model.JumpToLetter(keyEvent.KeyChar);
                }
                break;
        }

        Sync();
        return true;
    }

    /// <summary>
    /// The menu is modal: a click outside it closes it, and every other event stops here, so nothing under it is clicked. Over it, a
    /// pointer that rests on an entry highlights it, and a left click chooses it.
    /// </summary>
    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (!AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            if (mouseEvent.LeftClicked || mouseEvent.RightClicked)
            {
                await FinishAsync(null);
            }

            return true;
        }

        var row = mouseEvent.Position.Y - Rows.AbsolutePosition.Y + Rows.ScrollableModel.ScrollPosition.Y;
        var index = row >= 0 && row < Model.Items.Count ? (int)row : -1;
        if (mouseEvent.IsHover || mouseEvent.IsDrag)
        {
            if (index >= 0 && index != Model.Selected && Model.Items[index].CanSelect)
            {
                Model.Highlight(index);
                Sync();
            }

            return true;
        }

        if (mouseEvent.LeftClicked && !mouseEvent.IsRelease && index >= 0 && Model.Items[index].CanSelect)
        {
            Model.Highlight(index);
            await FinishAsync(Model.Chosen);
        }

        return true;
    }

    /// <summary>The highlight, drawn by the list after it moves: the cursor follows the model, and the row is kept in view.</summary>
    private void Sync()
    {
        Rows.ScrollableModel.CursorPosition.Y = Math.Max(0, Model.Selected);
        Rows.ScrollableModel.ScrollToVisibleVertical();
        StateHasChanged();
    }

    private async Task FinishAsync(ContextMenuItem? item)
    {
        if (Finished is { } finished)
        {
            await finished(item);
        }
    }

    private int ZOrderAboveVisibleControls(IControl screen)
    {
        int highest = 0;
        foreach (var control in screen.Controls.AsArray())
        {
            if (control is not null && !ReferenceEquals(control, this) && control.IsVisible)
            {
                highest = Math.Max(highest, control.GetMaxZOrder());
            }
        }

        return Math.Max(screen.ZOrder + 1, highest + 1);
    }
}
