using iConsole.Controls;
using iTerminal.Application.Services;
using iTerminal.Application.Services.YubiKey;
using iTerminal.Domain.Model.Passwords;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One saved password in the list; the password is dots until V shows it.</summary>
public sealed record PasswordRow(PasswordEntry Entry, bool Reveal)
{
    /// <summary>The row: the category, the title and the user name. The passwords show in the form, under V.</summary>
    public override string ToString() =>
        $"{Entry.Category,-10} {Clip(Entry.Title, 30),-30} {Entry.Username}";

    private static string Clip(string text, int width) => text.Length > width ? text[..(width - 1)] + "…" : text;
}

/// <summary>
/// Ctrl+Shift+X: the saved passwords of the network connections, mail accounts and services, by title. V shows or hides the passwords; N adds
/// one and E or Enter changes one in the form below (a title is required; Ctrl+S or Enter saves, Esc goes back); D deletes after a y. The
/// store is unlocked at start-up with a key the application made; when that key is lost the dialog says so and lists nothing. K seals the
/// store under the selected YubiKey (or removes that again); a store sealed that way is opened with U, which waits for the key's touch.
/// </summary>
public sealed class PasswordsModel(IPasswordManager passwords, YubiKeyPasswordProtection? yubiKey = null) : ObservableModel
{
    public const string Empty = "Nothing saved yet. N adds a password;\nnetwork and mail passwords appear here as they are saved.";

    /// <summary>What is shown in place of a password it hides.</summary>
    private const string Mask = "••••••••";

    private const string ListHint = "Enter edit  N new  D delete  V show  Esc:close";
    private const string UnlockHint = "U unlock with the YubiKey  Esc:close";
    private const string AskHint = "y confirms  any other key cancels";
    private const string FormHint = "Tab field  Space category  Ctrl+R show password  Ctrl+S save  Esc back";

    /// <summary>The column titles over the list, aligned with <see cref="PasswordRow"/>.</summary>
    public const string ColumnHeader = "Category   Title                          Username";

    /// <summary>Whether the form is open: the list gives way to it.</summary>
    public bool FormOpen => _formOpen;

    public static readonly IReadOnlyList<string> Categories = [.. Enum.GetNames<PasswordCategory>()];

    private IReadOnlyList<PasswordRow> _rows = [];
    private PasswordRow? _current;
    private bool _reveal;
    private string _status = string.Empty;
    private string? _editing;
    private bool _formOpen;
    private (string Question, Action Run)? _pending;
    private Task<string>? _work;
    private bool _protected;
    private readonly string _listHint = yubiKey is null ? ListHint : ListHint.Replace("  Esc:close", "  K YubiKey  Esc:close", StringComparison.Ordinal);
    private string _title = string.Empty;
    private string _user = string.Empty;
    private string _category = nameof(PasswordCategory.Other);
    private string _notes = string.Empty;
    private string _strength = string.Empty;

    public IReadOnlyList<PasswordRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
            OnPropertyChanged(nameof(Header));
        }
    }

    public PasswordRow? Current
    {
        get => _current;
        set
        {
            Set(ref _current, value);
            NotifyDetail();
        }
    }

    /// <summary>The status over the list: how many are saved, and that the store is unlocked.</summary>
    public string Header => IsAvailable ? $" {_rows.Count} saved  ·  unlocked" : string.Empty;

    /// <summary>The highlighted password, masked until V shows it, under the list.</summary>
    public string PasswordDetail => _current is { } row ? " Password: " + (row.Reveal ? row.Entry.Password : Mask) : string.Empty;

    /// <summary>The highlighted entry's notes, under the password; empty when it has none.</summary>
    public string NotesDetail => _current is { Entry.Notes.Length: > 0 } row ? " Notes: " + row.Entry.Notes : string.Empty;

    /// <summary>The key hints inside the box, on the row above the footer: the list's, the form's, the question's, or the unlock's while the store is closed.</summary>
    public string Hint => " " + (IsAsking ? AskHint : _formOpen ? FormHint : !IsAvailable && _protected && yubiKey is not null ? UnlockHint : _listHint);

    /// <summary>Whether K can act: the YubiKey features are available in this build.</summary>
    public bool CanUseYubiKey => yubiKey is not null;

    /// <summary>Whether U can open the store: it is sealed under a YubiKey, is closed, and no key is being waited for.</summary>
    public bool CanUnlockWithYubiKey => yubiKey is not null && _protected && !IsAvailable && _work is null;

    /// <summary>True while a YubiKey is being waited for (a touch, or the key being plugged in).</summary>
    public bool IsWaiting => _work is not null;

    private void NotifyDetail()
    {
        OnPropertyChanged(nameof(PasswordDetail));
        OnPropertyChanged(nameof(NotesDetail));
    }

    public string EntryTitle { get => _title; set => Set(ref _title, value); }

    public string UserName { get => _user; set => Set(ref _user, value); }

    public string Category { get => _category; set => Set(ref _category, value); }

    public string Notes { get => _notes; set => Set(ref _notes, value); }

    /// <summary>How strong the typed password is, as the strength meter rates it.</summary>
    public string Strength
    {
        get => _strength;
        private set => Set(ref _strength, value);
    }

    public string FormHeading => !_formOpen ? "N adds a password, E changes the highlighted one" : _editing is null ? "New password" : $"Change {_title}";

    public string Status
    {
        get => _status;
        private set
        {
            Set(ref _status, value);
            OnPropertyChanged(nameof(StatusText));
        }
    }

    /// <summary>The status line with the box's inset.</summary>
    public string StatusText => " " + _status;

    public bool IsAsking => _pending is not null;

    public bool IsAvailable { get; private set; }

    /// <summary>The store unlocked (it normally is) and the list read; a lost key leaves it empty and says so.</summary>
    public void Load(string? select = null)
    {
        _protected = yubiKey is { IsProtected: true };
        IsAvailable = passwords.IsUnlocked || (!_protected && passwords.Unlock());
        if (!IsAvailable)
        {
            Rows = [];
            Status = _protected
                ? "Sealed under a YubiKey. Press U and touch the key to open the store."
                : "The password store cannot be opened: the key iTerminal made for it is gone.";
            return;
        }
        var keep = select ?? _current?.Entry.Id;
        Rows = [.. passwords.List().OrderBy(entry => entry.Title, StringComparer.CurrentCultureIgnoreCase).Select(entry => new PasswordRow(entry, _reveal))];
        _current = Rows.FirstOrDefault(row => row.Entry.Id == keep) ?? Rows.FirstOrDefault();
        OnPropertyChanged(nameof(Current));
        NotifyDetail();
        if (!IsAsking)
        {
            Status = string.Empty;
        }
    }

    /// <summary>V: the passwords shown or hidden.</summary>
    public void ToggleReveal()
    {
        _reveal = !_reveal;
        Load();
        Status = _reveal ? "Passwords shown; V hides them." : "Passwords hidden.";
    }

    /// <summary>N: an empty form. Returns the password the password box starts with.</summary>
    public string BeginNew()
    {
        _editing = null;
        EntryTitle = string.Empty;
        UserName = string.Empty;
        Category = nameof(PasswordCategory.Other);
        Notes = string.Empty;
        Open("A new saved password. Ctrl+S saves it, Esc goes back.");
        return string.Empty;
    }

    /// <summary>E: the highlighted password in the form; null when there is none. Returns the password the password box starts with.</summary>
    public string? BeginEdit()
    {
        if (_current?.Entry is not { } entry)
        {
            return null;
        }
        _editing = entry.Id;
        EntryTitle = entry.Title;
        UserName = entry.Username;
        Category = entry.Category.ToString();
        Notes = entry.Notes;
        Open("Ctrl+S saves, Ctrl+R shows the password, Esc goes back.");
        return entry.Password;
    }

    /// <summary>The strength line for what the password box holds.</summary>
    public void Rate(string password) =>
        Strength = password.Length == 0 ? string.Empty : $"Strength: {StrengthMeter.Rate(password)}";

    /// <summary>Ctrl+S or Enter in the form: saved, or false with the reason.</summary>
    public bool Commit(string password)
    {
        var title = _title.Trim();
        if (title.Length == 0)
        {
            Status = "Give the password a title, so it can be found in the list.";
            return false;
        }
        var id = _editing ?? Guid.NewGuid().ToString("N");
        try
        {
            passwords.Save(new PasswordEntry
            {
                Id = id,
                Title = title,
                Username = _user.Trim(),
                Category = Enum.TryParse<PasswordCategory>(_category, out var category) ? category : PasswordCategory.Other,
                Password = password,
                Notes = _notes,
            });
        }
        catch (InvalidOperationException exception)
        {
            Status = exception.Message;
            return false;
        }
        CloseForm();
        Load(id);
        Status = $"Saved \"{title}\".";
        return true;
    }

    public void CloseForm()
    {
        _formOpen = false;
        _editing = null;
        Strength = string.Empty;
        OnPropertyChanged(nameof(FormOpen));
        OnPropertyChanged(nameof(FormHeading));
        OnPropertyChanged(nameof(Hint));
    }

    public void AskDelete()
    {
        if (_current?.Entry is not { } entry)
        {
            return;
        }
        Ask($"Delete \"{entry.Title}\"? Press y to delete, anything else cancels.", () =>
        {
            passwords.Delete(entry.Id);
            Load();
            Status = $"Deleted \"{entry.Title}\".";
        });
    }

    /// <summary>K: protects the unlocked store with the selected YubiKey, or removes that protection after a y.</summary>
    public void AskYubiKey()
    {
        if (yubiKey is null || _work is not null)
        {
            return;
        }
        if (!passwords.IsUnlocked)
        {
            Status = "Unlock the password store first.";
            return;
        }
        if (yubiKey.IsProtected)
        {
            Ask("Remove the YubiKey protection? The passwords then open without a key. Press y to remove it, anything else cancels.", () =>
            {
                yubiKey.Unprotect();
                _protected = false;
                Load();
                Status = "The YubiKey protection is removed.";
            });
            return;
        }
        Ask("Protect the passwords with the selected YubiKey? They then open only with that key: without it they are lost. Press y to protect them, anything else cancels.", StartProtect);
    }

    /// <summary>U: opens the sealed store with the YubiKey. The wait for the key runs in the background; <see cref="PollWork"/> lands the outcome.</summary>
    public void StartUnlock()
    {
        if (yubiKey is null || !CanUnlockWithYubiKey)
        {
            return;
        }
        Status = "Touch the YubiKey to open the password store.";
        _work = Task.Run(() => UnlockWorkAsync(yubiKey));
        OnPropertyChanged(nameof(IsWaiting));
    }

    private void StartProtect()
    {
        if (yubiKey is null)
        {
            return;
        }
        Status = "Touch the YubiKey to protect the password store.";
        _work = Task.Run(() => ProtectWorkAsync(yubiKey));
        OnPropertyChanged(nameof(IsWaiting));
    }

    /// <summary>On the idle passes: the outcome of a YubiKey wait, once it has landed on the list.</summary>
    public void PollWork()
    {
        if (_work is not { IsCompleted: true } done)
        {
            return;
        }
        _work = null;
        var message = done.IsFaulted ? done.Exception?.GetBaseException().Message ?? string.Empty : done.Result;
        OnPropertyChanged(nameof(IsWaiting));
        Load();
        Status = message;
    }

    private static async Task<string> UnlockWorkAsync(YubiKeyPasswordProtection protection)
    {
        try
        {
            return await protection.UnlockAsync()
                ? "Unlocked with the YubiKey."
                : "That YubiKey does not open this password store.";
        }
        catch (YubiKeyException exception)
        {
            return exception.Message;
        }
    }

    private static async Task<string> ProtectWorkAsync(YubiKeyPasswordProtection protection)
    {
        try
        {
            await protection.ProtectAsync();
            return "Protected: the passwords now open only with the selected YubiKey.";
        }
        catch (Exception exception) when (exception is YubiKeyException or InvalidOperationException)
        {
            return exception.Message;
        }
    }

    private void Ask(string question, Action run)
    {
        _pending = (question, run);
        Status = question;
        OnPropertyChanged(nameof(IsAsking));
        OnPropertyChanged(nameof(Hint));
    }

    public void Answer(bool yes)
    {
        if (_pending is not { } pending)
        {
            return;
        }
        _pending = null;
        OnPropertyChanged(nameof(IsAsking));
        OnPropertyChanged(nameof(Hint));
        if (!yes)
        {
            Status = string.Empty;
            return;
        }
        pending.Run();
    }

    private void Open(string status)
    {
        _formOpen = true;
        OnPropertyChanged(nameof(FormOpen));
        OnPropertyChanged(nameof(FormHeading));
        OnPropertyChanged(nameof(Hint));
        Status = status;
    }
}
