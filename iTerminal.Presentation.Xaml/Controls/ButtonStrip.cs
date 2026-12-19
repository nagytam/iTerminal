using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>A row of further buttons of a form, each two cells apart and as wide as its caption needs.</summary>
public sealed class ButtonStrip(IThemeService themeService) : Control(themeService)
{
    private readonly List<(Button Button, int Width)> _buttons = [];

    public void Add(string title, Func<Task> press, int width)
    {
        var button = new Button(title, new PressCommand(title, press), ThemeService);
        _buttons.Add((button, Math.Max(width, title.Length + 2)));
        AddControl(button);
    }

    public override void OnInitializeLayout()
    {
        var x = 0;
        foreach (var (button, width) in _buttons)
        {
            button.Position = new Position(x, 0);
            button.ViewSize = new Size(Math.Max(1, Math.Min(width, ViewSize.Width - x)), 1);
            x += width + 2;
        }
        base.OnInitializeLayout();
    }

    private sealed class PressCommand(string title, Func<Task> press) : Command
    {
        public override string Title => title;

        public override Task ExecuteAsync(object? args) => press();
    }
}
