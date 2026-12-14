using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Shift+F1: runs a command by name. Typing narrows the list, Up/Down choose without leaving the query, Enter runs. Running closes the
/// palette first: closing gives the keyboard back to the panel, and a panel's commands act on the focused panel. Its layout is in
/// <c>CommandPaletteDialog.xaml</c>.
/// </summary>
public sealed partial class CommandPaletteDialog : XamlDialog
{
    public CommandPaletteDialog(IThemeService themeService, IServiceProvider services, CommandPaletteModel model)
        : base(UiText.Get("Dialog.Commands", "Commands"), themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public CommandPaletteModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => QueryBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(
        Math.Clamp((int)Parent.ViewSize.Width - 8, 40, 100), Math.Clamp((int)Parent.ViewSize.Height - 6, 10, 26));

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        var width = Math.Max(0, (int)ViewSize.Width - 2);
        RuleLine.Text = Border.Horizontal.Repeat(width);
        DescriptionLine.ForegroundColor = ThemeService.CurrentColorScheme.DisabledForeground;
    }

    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var width = (int)ViewSize.Width;
        if (width < 4)
        {
            return;
        }
        var colors = ThemeService.CurrentColorScheme;
        GetColor(colors, GetVisualState(), out var foreground, out _);
        var bottom = Border.BottomLeft + Border.Horizontal.Repeat(width - 2) + Border.BottomRight;
        var line = new ConxelString(StringHelper.AlignCenter(bottom, ViewModel.Footer.FitHints(width - 4)), foreground, colors.Background);
        buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + ViewSize.Height - 1), new Size(line.Count, 1), line);
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Type", UiText.Get("DialogHint.FilterCommands", "Filter the commands"));
        yield return ("Up/Down", UiText.Get("DialogHint.ChooseCommand", "Choose a command"));
        yield return ("PageUp/PageDown", UiText.Get("Hint.MovePageAtATime", "Move a page at a time"));
        yield return ("Enter", UiText.Get("DialogHint.RunChosenCommand", "Run the chosen command"));
    }

    /// <summary>The list keys are claimed ahead of the query box, which keeps the keyboard so typing always narrows the list.</summary>
    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter:
                    await RunCurrentAsync();
                    return true;
                case ConsoleKey.UpArrow:
                    return Move(-1);
                case ConsoleKey.DownArrow:
                    return Move(1);
                case ConsoleKey.PageUp:
                    return Move(-CommandRows.PageSize);
                case ConsoleKey.PageDown:
                    return Move(CommandRows.PageSize);
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>The wheel moves the choice; a click on a row runs that command.</summary>
    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (mouseEvent.WheelDelta != 0 && AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            return Move(mouseEvent.WheelDelta > 0 ? -3 : 3);
        }
        if (mouseEvent.LeftClicked && CommandRows.ItemAt(mouseEvent.Position) is { } row)
        {
            ViewModel.Current = row;
            await RunCurrentAsync();
            return true;
        }
        return await base.HandleMouseEventAsync(mouseEvent);
    }

    private bool Move(int delta)
    {
        ViewModel.Move(delta);
        StateHasChanged();
        return true;
    }

    private async Task RunCurrentAsync()
    {
        if (ViewModel.Choose() is { } entry)
        {
            Close();
            await entry.Command.RunAsync(null);
        }
    }
}
