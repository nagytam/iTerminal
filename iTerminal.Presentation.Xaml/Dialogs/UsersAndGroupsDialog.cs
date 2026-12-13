using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>The local users and groups. Its layout is in <c>UsersAndGroupsDialog.xaml</c>.</summary>
public sealed partial class UsersAndGroupsDialog : XamlDialog
{
    public UsersAndGroupsDialog(IThemeService themeService, IServiceProvider services, UsersAndGroupsModel model)
        : base("Users and groups", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public UsersAndGroupsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => AccountList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(78, Parent.ViewSize.Width), Math.Min(20, Parent.ViewSize.Height));

    private bool InBox => NameBox.IsFocused || FullNameBox.IsFocused || SecretBox.IsFocused || GroupBox.IsFocused;

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            if (ViewModel.IsAsking)
            {
                ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
                return true;
            }
            if (InBox)
            {
                // Enter makes the change and Esc drops it; every other key is typing.
                if (keyEvent.ConsoleKey is ConsoleKey.Enter or ConsoleKey.Escape)
                {
                    if (keyEvent.ConsoleKey == ConsoleKey.Enter)
                    {
                        ViewModel.Submit(SecretBox.Text ?? string.Empty);
                    }
                    else
                    {
                        ViewModel.Cancel();
                    }
                    SecretBox.Text = string.Empty;
                    AccountList.SetFocus();
                    return true;
                }
                return await base.HandleKeyEventAsync(keyEvent);
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.LeftArrow or ConsoleKey.RightArrow:
                    ViewModel.Switch();
                    return true;
                case ConsoleKey.N or ConsoleKey.Insert:
                    Enter(AccountEntry.Add);
                    return true;
                case ConsoleKey.E:
                    Enter(AccountEntry.Edit);
                    return true;
                case ConsoleKey.P:
                    Enter(AccountEntry.Password);
                    return true;
                case ConsoleKey.A:
                    Enter(AccountEntry.AddMember);
                    return true;
                case ConsoleKey.R:
                    Enter(AccountEntry.RemoveMember);
                    return true;
                case ConsoleKey.D or ConsoleKey.Delete:
                    ViewModel.AskDelete();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    private void Enter(AccountEntry entry)
    {
        if (!ViewModel.Begin(entry))
        {
            return;
        }
        SecretBox.Text = string.Empty;
        var box = entry switch
        {
            AccountEntry.Password => (iConsole.Controls.IControl)SecretBox,
            AccountEntry.AddMember or AccountEntry.RemoveMember => GroupBox,
            AccountEntry.Edit when FullName => FullNameBox,
            _ => NameBox,
        };
        box.SetFocus();
        if (box == FullNameBox)
        {
            FullNameBox.SelectAll();
        }
        else if (box == NameBox)
        {
            NameBox.SelectAll();
        }
    }

    // Editing a user changes the full name; editing a group, its name.
    private bool FullName => ViewModel.Heading.StartsWith('[');
}
