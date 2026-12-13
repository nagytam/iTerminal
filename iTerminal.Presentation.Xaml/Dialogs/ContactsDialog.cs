using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Ctrl+Shift+K: the contact manager. The list has the focus and takes the letter keys; N and E move to the form, whose Enter saves and
/// whose Esc goes back to the list (Esc on the list closes). Its layout is in <c>ContactsDialog.xaml</c>.
/// </summary>
public sealed partial class ContactsDialog : XamlDialog
{
    public ContactsDialog(IThemeService themeService, IServiceProvider services, ContactsModel model)
        : base("Contacts", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        ViewModel.Load();
    }

    public ContactsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => ContactList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width, Math.Min(24, Parent.ViewSize.Height));

    private bool InForm => NameBox.IsFocused || EmailBox.IsFocused || PhoneBox.IsFocused || CompanyBox.IsFocused || NotesBox.IsFocused;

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
        if (InForm)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.Escape)
            {
                ViewModel.CloseForm();
                ViewModel.Load();
                ContactList.SetFocus();
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.Enter && plain)
            {
                if (ViewModel.Commit())
                {
                    ContactList.SetFocus();
                }
                return true;
            }
            return await base.HandleKeyEventAsync(keyEvent);
        }
        if (plain && ContactList.IsFocused)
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
                        NameBox.SetFocus();
                    }
                    return true;
                case ConsoleKey.D or ConsoleKey.Delete:
                    ViewModel.AskDelete();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
