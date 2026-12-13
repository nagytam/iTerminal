using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Ctrl+Shift+F2: the workspaces. Opening one closes the dialog first, so the panel it focuses keeps the focus. Its layout is in
/// <c>WorkspacesDialog.xaml</c>.
/// </summary>
public sealed partial class WorkspacesDialog : XamlDialog
{
    private readonly Action<string> _open;

    public WorkspacesDialog(IThemeService themeService, IServiceProvider services, WorkspacesModel model, Action<string> open)
        : base("Workspaces", themeService)
    {
        ViewModel = model;
        _open = open;
        InitializeComponent(services, ViewModel);
        ViewModel.Load();
    }

    public WorkspacesModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => WorkspaceList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width, Math.Min(18, Parent.ViewSize.Height));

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
        if (NameBox.IsFocused)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.Escape)
            {
                ViewModel.CancelNaming();
                WorkspaceList.SetFocus();
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.Enter && plain)
            {
                if (ViewModel.Commit())
                {
                    WorkspaceList.SetFocus();
                }
                return true;
            }
            return await base.HandleKeyEventAsync(keyEvent);
        }
        if (plain && WorkspaceList.IsFocused)
        {
            if (keyEvent.KeyChar is >= '1' and <= '9')
            {
                Open(ViewModel.NameAt(keyEvent.KeyChar - '1'));
                return true;
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter:
                    Open(ViewModel.Current?.Workspace.Name);
                    return true;
                case ConsoleKey.S:
                    ViewModel.BeginSave();
                    NameBox.SetFocus();
                    // Typing replaces the suggestion.
                    NameBox.SelectAll();
                    return true;
                case ConsoleKey.R:
                    if (ViewModel.BeginRename())
                    {
                        NameBox.SetFocus();
                        NameBox.SelectAll();
                    }
                    return true;
                case ConsoleKey.U:
                    ViewModel.AskUpdate();
                    return true;
                case ConsoleKey.D or ConsoleKey.Delete:
                    ViewModel.AskDelete();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    private void Open(string? name)
    {
        if (name is null)
        {
            return;
        }
        Close();
        _open(name);
    }
}
