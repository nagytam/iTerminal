using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The answers of a prompt, in rows of three buttons, as the original lays them out: each button a third of the row less the gaps, two
/// cells apart, and the second row two rows below the first. Each button presses its letter.
/// </summary>
public sealed class ChoiceGrid(IThemeService themeService) : Control(themeService)
{
    private const int Columns = 3;

    private readonly List<Button> _buttons = [];

    /// <summary>Appends a button that runs <paramref name="action"/> and is pressed by <paramref name="key"/>.</summary>
    public void Add(string title, char key, Action action)
    {
        var button = new Button(title, new ActionCommand(title, action), ThemeService) { HotKeyChar = key };
        _buttons.Add(button);
        AddControl(button);
    }

    public override void OnInitializeLayout()
    {
        var width = Math.Max(0, (ViewSize.Width - 4) / Columns);
        for (var i = 0; i < _buttons.Count; i++)
        {
            var column = i % Columns;
            var row = i / Columns;
            _buttons[i].Position = new Position(column * (width + 2), row * 2);
            _buttons[i].ViewSize = new Size(width, 1);
        }
        base.OnInitializeLayout();
    }

    private sealed class ActionCommand(string title, Action action) : Command
    {
        public override string Title => title;

        public override Task ExecuteAsync(object? args)
        {
            action();
            return Task.CompletedTask;
        }
    }
}
