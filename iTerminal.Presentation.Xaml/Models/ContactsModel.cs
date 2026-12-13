using iTerminal.Presentation.Model.Contacts;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One contact in the list: the name, then how to reach them.</summary>
public sealed record ContactRow(Contact Contact)
{
    public override string ToString() =>
        string.Join("  ", new[] { Contact.Name, Contact.Email, Contact.Phone, Contact.Company }.Where(part => part.Length > 0));
}

/// <summary>
/// Ctrl+Shift+K: the contacts: name, email, phone, company and notes. The filter keeps the contacts that hold every word of it in some field;
/// N adds a contact and E changes the highlighted one in the form below the list, whose Enter checks and saves it (a refused email or phone
/// says why, and the form stays); D removes one after a y. The highlight follows the contact when the list re-sorts or filters.
/// </summary>
public sealed class ContactsModel(ContactStore store) : ObservableModel
{
    public const string Footer = "N new  E edit  D delete  Tab filter/form  Enter save  Esc back/close";

    private IReadOnlyList<ContactRow> _rows = [];
    private ContactRow? _current;
    private string _filter = string.Empty;
    private string _status = string.Empty;
    private Contact? _editing;
    private bool _formOpen;
    private Contact? _pendingDelete;
    private string _name = string.Empty;
    private string _email = string.Empty;
    private string _phone = string.Empty;
    private string _company = string.Empty;
    private string _notes = string.Empty;

    public IReadOnlyList<ContactRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public ContactRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public string Filter
    {
        get => _filter;
        set
        {
            if (Set(ref _filter, value))
            {
                Load();
            }
        }
    }

    public string ContactName { get => _name; set => Set(ref _name, value); }

    public string Email { get => _email; set => Set(ref _email, value); }

    public string Phone { get => _phone; set => Set(ref _phone, value); }

    public string Company { get => _company; set => Set(ref _company, value); }

    public string Notes { get => _notes; set => Set(ref _notes, value); }

    public string FormHeading => !_formOpen ? "N adds a contact, E changes the highlighted one" : _editing is null ? "New contact" : $"Change {_editing.Name}";

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsAsking => _pendingDelete is not null;

    public bool IsFormOpen => _formOpen;

    /// <summary>The list read again, filtered, the highlight kept on the same contact.</summary>
    public void Load(Guid? select = null)
    {
        var keep = select ?? _current?.Contact.Id;
        Rows = [.. store.Find(_filter).Select(contact => new ContactRow(contact))];
        _current = Rows.FirstOrDefault(row => row.Contact.Id == keep) ?? Rows.FirstOrDefault();
        OnPropertyChanged(nameof(Current));
        if (!IsAsking)
        {
            Status = _filter.Length == 0 ? $"{store.Count} contacts." : $"{Rows.Count} of {store.Count} contacts match.";
        }
    }

    public void BeginNew()
    {
        _editing = null;
        Fill(new Contact(Guid.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty));
    }

    public bool BeginEdit()
    {
        if (_current?.Contact is not { } contact)
        {
            return false;
        }
        _editing = contact;
        Fill(contact);
        return true;
    }

    /// <summary>The form's Enter: the contact checked and saved; false, with the reason, when it is refused.</summary>
    public bool Commit()
    {
        var contact = new Contact(_editing?.Id ?? Guid.NewGuid(), ContactName, Email, Phone, Company, Notes).Trimmed();
        if (!contact.Validate(out var error))
        {
            Status = error;
            return false;
        }
        if (_editing is null)
        {
            store.Add(contact);
        }
        else
        {
            store.Update(contact);
        }
        var added = _editing is null;
        // A contact the filter would hide is shown anyway: it was just typed.
        if (!contact.Matches(_filter))
        {
            _filter = string.Empty;
            OnPropertyChanged(nameof(Filter));
        }
        CloseForm();
        Load(contact.Id);
        Status = added ? $"Added {contact.Name}." : $"Saved {contact.Name}.";
        return true;
    }

    public void CloseForm()
    {
        _formOpen = false;
        _editing = null;
        OnPropertyChanged(nameof(FormHeading));
    }

    public void AskDelete()
    {
        if (_current?.Contact is not { } contact)
        {
            return;
        }
        _pendingDelete = contact;
        Status = $"Delete the contact {contact.Name}? (y/n)";
    }

    public void Answer(bool yes)
    {
        if (_pendingDelete is not { } contact)
        {
            return;
        }
        _pendingDelete = null;
        if (!yes)
        {
            Status = "Kept.";
            return;
        }
        var index = _rows.ToList().FindIndex(row => row.Contact.Id == contact.Id);
        var next = (_rows.ElementAtOrDefault(index + 1) ?? _rows.ElementAtOrDefault(index - 1))?.Contact.Id;
        store.Remove(contact.Id);
        Load(next);
        Status = $"Deleted {contact.Name}.";
    }

    private void Fill(Contact contact)
    {
        ContactName = contact.Name;
        Email = contact.Email;
        Phone = contact.Phone;
        Company = contact.Company;
        Notes = contact.Notes;
        _formOpen = true;
        OnPropertyChanged(nameof(FormHeading));
        Status = "Tab moves between the fields; Enter saves, Esc cancels.";
    }
}
