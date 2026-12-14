using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Presentation.Xaml.Dialogs;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The button row of a form, as the original lays it out: the action on the left, Cancel on the right. The action does what Enter
/// does in the dialog that holds the row.
/// </summary>
public sealed class FormButtons : Control
{
    private const int ActionWidth = 17;
    private const int CancelWidth = 15;

    private readonly Button _action;
    private readonly Button _cancel;
    private string _text = string.Empty;
    private string _key = string.Empty;

    public FormButtons(IThemeService themeService)
        : base(themeService)
    {
        _action = new Button(string.Empty, new AcceptCommand(this), themeService);
        _cancel = new CancelDialogButton(themeService);
        AddControl(_action);
        AddControl(_cancel);
    }

    /// <summary>The action's label.</summary>
    public string Text
    {
        get => _text;
        set
        {
            _text = value ?? string.Empty;
            _action.Title = _text;
            ApplyHotKey();
        }
    }

    /// <summary>The letter that presses the action, where the label has it.</summary>
    public string Letter
    {
        get => _key;
        set
        {
            _key = value ?? string.Empty;
            ApplyHotKey();
        }
    }

    /// <summary>The action cannot be undone: the button says so by its colour.</summary>
    public bool IsDestructive
    {
        get => _action.IsDestructive;
        set => _action.IsDestructive = value;
    }

    private void ApplyHotKey()
    {
        if (_text.Length > 0 && _key.Length > 0)
        {
            _action.HotKeyChar = iConsole.Localization.HotKeys.VisibleIn(_text, _key[0]);
        }
    }

    public override void OnInitializeLayout()
    {
        _action.Position = new Position(0, 0);
        _action.ViewSize = new Size(Math.Min(ActionWidth, ViewSize.Width), 1);
        // Cancel ends one column nearer the frame than the fields do, as in the original.
        var left = Math.Max(ActionWidth, ViewSize.Width + 1 - CancelWidth);
        _cancel.Position = new Position(left, 0);
        _cancel.ViewSize = new Size(Math.Max(0, Math.Min(CancelWidth, ViewSize.Width + 1 - left)), 1);
        base.OnInitializeLayout();
    }

    private sealed class AcceptCommand(FormButtons row) : Command
    {
        public override string Title => row.Text;

        public override Task ExecuteAsync(object? args)
        {
            for (var parent = row.Parent; parent is not null; parent = parent.Parent)
            {
                if (parent is FormXamlDialog dialog)
                {
                    if (dialog.Accept())
                    {
                        dialog.Close();
                    }
                    break;
                }
            }
            return Task.CompletedTask;
        }
    }
}
