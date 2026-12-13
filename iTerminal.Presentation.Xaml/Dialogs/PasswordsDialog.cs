using iConsole.Controls;
using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Ctrl+Shift+X: the password manager. The list has the focus and takes the letter keys; N and E move to the form, where Tab steps through
/// the fields, Ctrl+S or Enter saves and Esc goes back to the list (Esc on the list closes). Its layout is in <c>PasswordsDialog.xaml</c>.
/// </summary>
public sealed partial class PasswordsDialog : XamlDialog
{
    private string _rated = string.Empty;

    public PasswordsDialog(IThemeService themeService, IServiceProvider services, PasswordsModel model)
        : base("Passwords", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        ViewModel.Load();
    }

    public PasswordsModel ViewModel { get; }

    protected override IControl? InitialFocus => PasswordList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width, Math.Min(24, Parent.ViewSize.Height));

    private IControl[] Fields => [TitleBox, UserBox, CategoryBox, PassBox, NotesBox];

    public override void OnIdle()
    {
        var typed = PassBox.Text ?? string.Empty;
        if (typed != _rated)
        {
            _rated = typed;
            ViewModel.Rate(typed);
        }
        base.OnIdle();
    }

    public override void Close()
    {
        PassBox.Text = string.Empty;
        base.Close();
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
        var at = Array.FindIndex(Fields, field => field.IsFocused);
        if (at >= 0)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.Escape)
            {
                BackToList();
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.Tab && !keyEvent.Control && !keyEvent.Alt)
            {
                Fields[(at + (keyEvent.Shift ? Fields.Length - 1 : 1)) % Fields.Length].SetFocus();
                return true;
            }
            if ((keyEvent.ConsoleKey == ConsoleKey.S && keyEvent.Control && !keyEvent.Alt) || (keyEvent.ConsoleKey == ConsoleKey.Enter && plain))
            {
                if (ViewModel.Commit(PassBox.Text ?? string.Empty))
                {
                    PassBox.Text = string.Empty;
                    PasswordList.SetFocus();
                }
                return true;
            }
            return await base.HandleKeyEventAsync(keyEvent);
        }
        if (plain && PasswordList.IsFocused && ViewModel.IsAvailable)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.N or ConsoleKey.Insert:
                    PassBox.Text = ViewModel.BeginNew();
                    TitleBox.SetFocus();
                    return true;
                case ConsoleKey.E or ConsoleKey.F2 or ConsoleKey.Enter:
                    if (ViewModel.BeginEdit() is { } password)
                    {
                        PassBox.Text = password;
                        TitleBox.SetFocus();
                    }
                    return true;
                case ConsoleKey.D or ConsoleKey.Delete:
                    ViewModel.AskDelete();
                    return true;
                case ConsoleKey.V:
                    ViewModel.ToggleReveal();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    private void BackToList()
    {
        PassBox.Text = string.Empty;
        ViewModel.CloseForm();
        ViewModel.Load();
        PasswordList.SetFocus();
    }
}
