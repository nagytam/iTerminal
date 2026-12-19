using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>A keypad: its buttons in rows of <see cref="Columns"/>, spread over the room there is.</summary>
public sealed class KeyGrid(IThemeService themeService) : Control(themeService)
{
    public int Columns { get; set; } = 4;

    /// <summary>Appends a key; the grid sizes them all, so a size asked for is not used.</summary>
    public void Add(IControl control, iConsole.Layouts.SizeRule? rule = null) => AddControl(control);

    public override void OnInitializeLayout()
    {
        var buttons = Controls.AsSnapshot().OfType<Button>().ToList();
        if (buttons.Count > 0 && ViewSize.Width > 0 && ViewSize.Height > 0)
        {
            var columns = Math.Max(1, Columns);
            var rows = (int)Math.Ceiling(buttons.Count / (double)columns);
            var cellWidth = Math.Max(1, (int)ViewSize.Width / columns);
            var cellHeight = Math.Max(1, (int)ViewSize.Height / Math.Max(1, rows));
            for (var i = 0; i < buttons.Count; i++)
            {
                buttons[i].Position = new Position(i % columns * cellWidth, i / columns * cellHeight);
                buttons[i].ViewSize = new Size(Math.Max(1, cellWidth - 1), 1);
            }
        }
        base.OnInitializeLayout();
    }

    /// <summary>A key's label can change (the base in use, the angle unit): it is read again before drawing.</summary>
    public override void Draw(IBuffer buffer)
    {
        foreach (var button in Controls.AsSnapshot().OfType<Button>())
        {
            if (button.Commands.FirstOrDefault() is iConsole.Commands.Command { Title: var title } && button.Title != title)
            {
                button.Title = title;
            }
        }
        base.Draw(buffer);
    }
}
