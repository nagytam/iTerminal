using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Ctrl+Shift+H: the environment variables editor. The list has the focus and takes the letter keys; N and E move to the form, whose Enter
/// sets the variable and whose Esc goes back to the list (Esc on the list closes). Its layout is in <c>EnvironmentDialog.xaml</c>.
/// </summary>
public sealed partial class EnvironmentDialog : XamlDialog
{
    public EnvironmentDialog(IThemeService themeService, IServiceProvider services, EnvironmentModel model)
        : base("Environment variables", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        ViewModel.Read();
    }

    public EnvironmentModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => VariableList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width, Math.Min(22, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        if (ViewModel.IsAsking && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            ViewModel.Answer(plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
            return true;
        }
        if (NameBox.IsFocused || ValueBox.IsFocused)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.Escape)
            {
                ViewModel.CloseForm();
                VariableList.SetFocus();
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.Enter && plain)
            {
                if (ViewModel.Commit())
                {
                    VariableList.SetFocus();
                }
                return true;
            }
            // A variable being changed keeps its name: the name box takes no typing then.
            if (NameBox.IsFocused && ViewModel.IsEditingExisting && keyEvent.ConsoleKey is not (ConsoleKey.Tab or ConsoleKey.DownArrow or ConsoleKey.UpArrow))
            {
                return true;
            }
            return await base.HandleKeyEventAsync(keyEvent);
        }
        if (plain && VariableList.IsFocused)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.N or ConsoleKey.Insert:
                    ViewModel.BeginNew();
                    NameBox.SetFocus();
                    return true;
                case ConsoleKey.E or ConsoleKey.F2 or ConsoleKey.Enter:
                    if (ViewModel.BeginEdit())
                    {
                        ValueBox.SetFocus();
                    }
                    return true;
                case ConsoleKey.D or ConsoleKey.Delete:
                    ViewModel.AskDelete();
                    return true;
                case ConsoleKey.S:
                    ViewModel.NextScope();
                    return true;
                case ConsoleKey.R:
                    ViewModel.Read();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
