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
        FormPanel.IsVisible = false;
        PlainPassBox.IsVisible = false;
        ViewModel.Load();
    }

    private bool? _formShown;

    /// <summary>The form takes the place of the list while it is open.</summary>
    private void SyncForm()
    {
        bool open = ViewModel.FormOpen;
        if (open == _formShown && FormPanel.IsVisible == open)
        {
            return;
        }
        _formShown = open;
        FormPanel.IsVisible = open;
        PasswordList.IsVisible = !open;
        ColumnLine.IsVisible = !open;
        HeaderLine.IsVisible = !open;
        PasswordLine.IsVisible = !open;
        NotesLine.IsVisible = !open;
        if (!open)
        {
            PasswordList.SetFocus();
        }
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        // The key hints, in their order and wording.
        if (ViewModel.FormOpen)
        {
            yield return ("Ctrl+S", iConsole.Localization.UiText.Get("DialogHint.SaveEntry", "Save the entry"));
            yield return ("Tab / Up/Down", iConsole.Localization.UiText.Get("DialogHint.MoveBetweenFields", "Move between the fields"));
            yield return ("Esc", iConsole.Localization.UiText.Get("DialogHint.BackToList", "Back to the list"));
            yield break;
        }
        yield return ("Up/Down", iConsole.Localization.UiText.Get("DialogHint.ChooseEntry", "Choose an entry"));
        yield return ("N", iConsole.Localization.UiText.Get("DialogHint.AddEntry", "Add an entry"));
        yield return ("Enter/E", iConsole.Localization.UiText.Get("DialogHint.EditEntry", "Edit the entry"));
        yield return ("D", iConsole.Localization.UiText.Get("DialogHint.DeleteEntryAsks", "Delete the entry (asks first)"));
        yield return ("V", iConsole.Localization.UiText.Get("DialogHint.ShowHidePasswords", "Show or hide the passwords"));
        if (ViewModel.CanUseYubiKey)
        {
            yield return ("K", "Protect with the YubiKey, or remove that protection");
        }
    }

    public PasswordsModel ViewModel { get; }

    protected override IControl? InitialFocus => PasswordList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(80, Parent.ViewSize.Width), Math.Min(24, Parent.ViewSize.Height));

    private IControl[] Fields => [TitleBox, UserBox, CategoryBox, ActivePassBox, NotesBox];

    /// <summary>The box the password is typed in: masked, or plain while it is shown (V or Ctrl+R).</summary>
    private TextBox ActivePassBox => _revealed ? PlainPassBox : PassBox;

    private bool _revealed;

    private string Password => ActivePassBox.Text ?? string.Empty;

    private void SetPassword(string text)
    {
        PassBox.Text = text;
        PlainPassBox.Text = text;
    }

    /// <summary>V in the list, or Ctrl+R in the form: shows or hides the password, keeping what is typed.</summary>
    private void ToggleReveal()
    {
        string text = Password;
        _revealed = !_revealed;
        SetPassword(text);
        PassBox.IsVisible = !_revealed;
        PlainPassBox.IsVisible = _revealed;
    }

    private void ResetReveal()
    {
        _revealed = false;
        PassBox.IsVisible = true;
        PlainPassBox.IsVisible = false;
    }

    public override void OnIdle()
    {
        var typed = Password;
        if (typed != _rated)
        {
            _rated = typed;
            ViewModel.Rate(typed);
        }
        ViewModel.PollWork();
        SyncForm();
        base.OnIdle();
    }

    public override void Close()
    {
        SetPassword(string.Empty);
        base.Close();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        if (plain && keyEvent.ConsoleKey == ConsoleKey.U && PasswordList.IsFocused && ViewModel.CanUnlockWithYubiKey)
        {
            ViewModel.StartUnlock();
            return true;
        }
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
            if (keyEvent.ConsoleKey == ConsoleKey.R && keyEvent.Control && !keyEvent.Alt)
            {
                ToggleReveal();
                return true;
            }
            if ((keyEvent.ConsoleKey == ConsoleKey.S && keyEvent.Control && !keyEvent.Alt) || (keyEvent.ConsoleKey == ConsoleKey.Enter && plain))
            {
                if (ViewModel.Commit(Password))
                {
                    SetPassword(string.Empty);
                    ResetReveal();
                    ViewModel.CloseForm();
                    SyncForm();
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
                    SetPassword(ViewModel.BeginNew());
                    ResetReveal();
                    SyncForm();
                    TitleBox.SetFocus();
                    return true;
                case ConsoleKey.E or ConsoleKey.F2 or ConsoleKey.Enter:
                    if (ViewModel.BeginEdit() is { } password)
                    {
                        SetPassword(password);
                        ResetReveal();
                        SyncForm();
                        TitleBox.SetFocus();
                    }
                    return true;
                case ConsoleKey.D or ConsoleKey.Delete:
                    ViewModel.AskDelete();
                    return true;
                case ConsoleKey.V:
                    ViewModel.ToggleReveal();
                    ToggleReveal();
                    return true;
                case ConsoleKey.K when ViewModel.CanUseYubiKey:
                    ViewModel.AskYubiKey();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    private void BackToList()
    {
        SetPassword(string.Empty);
        ResetReveal();
        ViewModel.CloseForm();
        ViewModel.Load();
        SyncForm();
        PasswordList.SetFocus();
    }
}
