using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>A row of buttons, one column in and two apart, as the original's dialogs lay theirs out.</summary>
public sealed class ActionRow(IThemeService themeService) : Control(themeService)
{
    private readonly List<Button> _buttons = [];

    /// <summary>Appends a button that runs <paramref name="action"/>.</summary>
    public void Add(string text, Action action)
    {
        var button = new Button(text, new ActionCommand(text, action), ThemeService);
        _buttons.Add(button);
        AddControl(button);
    }

    public override void OnInitializeLayout()
    {
        var left = 1;
        foreach (var button in _buttons)
        {
            var width = button.Title.Length + 4;
            button.Position = new Position(left, 0);
            button.ViewSize = new Size(Math.Max(0, Math.Min(width, ViewSize.Width - left)), 1);
            left += width + 2;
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
