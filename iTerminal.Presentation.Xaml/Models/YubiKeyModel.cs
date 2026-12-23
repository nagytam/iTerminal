using System.Security.Cryptography;
using iConsole.Controls;
using iTerminal.Application.Services;
using iTerminal.Application.Services.YubiKey;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>What a row of the YubiKey dialog is, and so what Enter does on it.</summary>
public enum YubiKeyRowKind
{
    /// <summary>A line of information (the tool, an empty key list). Enter does nothing.</summary>
    Note,

    /// <summary>A connected key. Enter makes it the one the features use.</summary>
    Key,

    /// <summary>Slot 2's challenge-response. Enter sends a test challenge; the key must be touched if the slot asks for it.</summary>
    Slot,

    /// <summary>An OATH account stored on the key. Enter reads its one-time code.</summary>
    Account,

    /// <summary>The password manager's YubiKey protection. Enter asks, then seals the store under the key or removes that.</summary>
    Protection,

    /// <summary>Reads the keys again.</summary>
    Refresh,
}

/// <summary>One row of the dialog's list. The argument is the serial or the account name the row acts on.</summary>
public sealed record YubiKeyRow(YubiKeyRowKind Kind, string Text, string Argument = "")
{
    public override string ToString() => Text;
}

/// <summary>
/// The YubiKey dialog (the command palette's "YubiKey"): the connected keys and the one the features use, slot 2's challenge-response,
/// the OATH codes stored on the key, and the password manager's protection. Everything that waits for a key runs on a background task,
/// and <see cref="PollWork"/> lands its outcome on the idle passes.
/// </summary>
public sealed class YubiKeyModel(IYubiKeyService yubiKey, YubiKeyPasswordProtection? protection, IPasswordManager passwords) : ObservableModel
{
    public const string Hint = " Enter act  R reread the keys  Esc:close";
    private const string AskHint = " y confirms  any other key cancels";
    private const string RefreshHint = "Reading the YubiKeys…";

    private sealed record Snapshot(bool ToolInstalled, IReadOnlyList<string> Serials, string Selected, string Slots, IReadOnlyList<string> Accounts, bool Protected, string Error);

    private IReadOnlyList<YubiKeyRow> _rows = [];
    private YubiKeyRow? _current;
    private string _status = string.Empty;
    private string _header = string.Empty;
    private string _detail = string.Empty;
    private (string Question, Action Run)? _pending;
    private Task<Snapshot>? _reading;
    private Task<(string Message, bool Reread)>? _work;
    private string _carried = string.Empty;

    public IReadOnlyList<YubiKeyRow> Rows
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public YubiKeyRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    /// <summary>The line over the list: the key the features use, or that none is selected.</summary>
    public string Header
    {
        get => _header;
        private set => Set(ref _header, " " + value);
    }

    /// <summary>The slot summary of the selected key, on one line.</summary>
    public string Detail
    {
        get => _detail;
        private set => Set(ref _detail, value);
    }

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

    public string HintText => _pending is not null ? AskHint : Hint;

    public bool IsAsking => _pending is not null;

    /// <summary>True while a key is being read or waited for.</summary>
    public bool IsWaiting => _reading is not null || _work is not null;

    /// <summary>Reads the tool, the keys, the selected key's slots and OATH accounts. Starts on a background task.</summary>
    public void Refresh()
    {
        if (_reading is not null)
        {
            return;
        }

        Status = RefreshHint;
        _reading = Task.Run(ReadAsync);
        OnPropertyChanged(nameof(IsWaiting));
    }

    /// <summary>Enter on the highlighted row.</summary>
    public void Activate()
    {
        if (IsWaiting || Current is not { } row)
        {
            return;
        }

        switch (row.Kind)
        {
            case YubiKeyRowKind.Key:
                Select(row.Argument);
                break;
            case YubiKeyRowKind.Slot:
                TestSlot();
                break;
            case YubiKeyRowKind.Account:
                ReadCode(row.Argument);
                break;
            case YubiKeyRowKind.Protection:
                AskProtection();
                break;
            case YubiKeyRowKind.Refresh:
                Refresh();
                break;
        }
    }

    /// <summary>The answer to a question: y runs it, any other key withdraws it.</summary>
    public void Answer(bool yes)
    {
        if (_pending is not { } pending)
        {
            return;
        }

        _pending = null;
        OnPropertyChanged(nameof(IsAsking));
        OnPropertyChanged(nameof(HintText));
        if (!yes)
        {
            Status = string.Empty;
            return;
        }

        pending.Run();
    }

    /// <summary>On the idle passes: a finished read or wait lands on the list.</summary>
    public void PollWork()
    {
        if (_reading is { IsCompleted: true } reading)
        {
            _reading = null;
            OnPropertyChanged(nameof(IsWaiting));
            ApplySnapshot(reading.IsFaulted ? Empty(reading.Exception?.GetBaseException().Message ?? string.Empty) : reading.Result);
        }

        if (_work is { IsCompleted: true } work)
        {
            _work = null;
            OnPropertyChanged(nameof(IsWaiting));
            var (message, reread) = work.IsFaulted ? (work.Exception?.GetBaseException().Message ?? string.Empty, false) : work.Result;
            if (reread)
            {
                _carried = message;
                Refresh();
            }
            else
            {
                Status = message;
            }
        }
    }

    private void Select(string serial)
    {
        _work = Task.Run(() =>
        {
            yubiKey.SelectedSerial = serial;
            return ($"The features now use the YubiKey {serial}.", true);
        });
        Status = "Saving the choice.";
        OnPropertyChanged(nameof(IsWaiting));
    }

    private void TestSlot()
    {
        Status = $"Touch the YubiKey if it asks, for slot {YubiKeyKeys.Slot}.";
        _work = Task.Run(async () =>
        {
            try
            {
                await yubiKey.ChallengeResponseAsync(RandomNumberGenerator.GetBytes(YubiKeyKeys.ChallengeLength));
                return ($"Slot {YubiKeyKeys.Slot} answers: the key works for the encryption and the password manager.", false);
            }
            catch (YubiKeyException exception) when (exception.Failure == YubiKeyFailure.NotConfigured)
            {
                return ($"Slot {YubiKeyKeys.Slot} has no challenge-response credential. Set one up in YubiKey Manager; it overwrites the slot.", false);
            }
            catch (YubiKeyException exception)
            {
                return (exception.Message, false);
            }
        });
        OnPropertyChanged(nameof(IsWaiting));
    }

    private void ReadCode(string account)
    {
        Status = "Reading the code.";
        _work = Task.Run(async () =>
        {
            try
            {
                var code = await yubiKey.OathCodeAsync(account);
                return ($"{account}: {code}", false);
            }
            catch (YubiKeyException exception)
            {
                return (exception.Message, false);
            }
        });
        OnPropertyChanged(nameof(IsWaiting));
    }

    private void AskProtection()
    {
        if (protection is null)
        {
            Status = "The YubiKey protection is not available in this build.";
            return;
        }

        if (protection.IsProtected)
        {
            if (!passwords.IsUnlocked)
            {
                Status = "Unlock the password store first, in the Passwords dialog, to remove its YubiKey protection.";
                return;
            }

            Ask("Remove the YubiKey protection? The passwords then open without a key. Press y to remove it, anything else cancels.", () =>
            {
                protection.Unprotect();
                Refresh();
                Status = "The YubiKey protection is removed.";
            });
            return;
        }

        if (!(passwords.IsUnlocked || passwords.Unlock()))
        {
            Status = "The password store cannot be opened, so it cannot be protected.";
            return;
        }

        Ask("Seal the password store under the selected YubiKey? It then opens only with that key: without it the passwords are lost. Press y to seal it, anything else cancels.", () =>
        {
            Status = "Touch the YubiKey to seal the password store.";
            _work = Task.Run(async () =>
            {
                try
                {
                    await protection.ProtectAsync();
                    return ("The password store is sealed under the YubiKey.", true);
                }
                catch (Exception exception) when (exception is YubiKeyException or InvalidOperationException)
                {
                    return (exception.Message, false);
                }
            });
            OnPropertyChanged(nameof(IsWaiting));
        });
    }

    private void Ask(string question, Action run)
    {
        _pending = (question, run);
        Status = question;
        OnPropertyChanged(nameof(IsAsking));
        OnPropertyChanged(nameof(HintText));
    }

    private async Task<Snapshot> ReadAsync()
    {
        var tool = await ReadToolAsync();
        if (!tool)
        {
            return Empty("YubiKey Manager (the ykman command) is not installed or is not on the PATH.");
        }

        try
        {
            var serials = await yubiKey.ListSerialsAsync();
            var selected = yubiKey.SelectedSerial ?? string.Empty;
            if (serials.Count == 0)
            {
                return new Snapshot(true, serials, selected, string.Empty, [], protection?.IsProtected ?? false, "No YubiKey is connected. Plug one in, then press R.");
            }

            var slots = string.Empty;
            IReadOnlyList<string> accounts = [];
            var error = string.Empty;
            try
            {
                slots = Condense(await yubiKey.DescribeSlotsAsync());
                accounts = await yubiKey.ListOathAccountsAsync();
            }
            catch (YubiKeyException exception)
            {
                error = exception.Message;
            }

            return new Snapshot(true, serials, selected, slots, accounts, protection?.IsProtected ?? false, error);
        }
        catch (YubiKeyException exception)
        {
            return Empty(exception.Message, tool: true);
        }
    }

    private async Task<bool> ReadToolAsync()
    {
        try
        {
            return await yubiKey.IsToolInstalledAsync();
        }
        catch (Exception exception) when (exception is YubiKeyException or InvalidOperationException)
        {
            return false;
        }
    }

    private static Snapshot Empty(string error, bool tool = false) =>
        new(tool, [], string.Empty, string.Empty, [], false, error);

    private void ApplySnapshot(Snapshot snapshot)
    {
        var rows = new List<YubiKeyRow>
        {
            new(YubiKeyRowKind.Note, snapshot.ToolInstalled
                ? "YubiKey Manager (ykman) is installed."
                : "ykman is missing: install YubiKey Manager from yubico.com or with pip (yubikey-manager)."),
        };
        var selected = snapshot.Selected;
        foreach (var serial in snapshot.Serials)
        {
            var mark = serial == selected ? "  (used by the features)" : serial.Length > 0 && selected.Length == 0 && snapshot.Serials.Count == 1 ? "  (the only key)" : string.Empty;
            rows.Add(new YubiKeyRow(YubiKeyRowKind.Key, $"Key {serial}{mark}", serial));
        }

        if (snapshot.ToolInstalled && snapshot.Serials.Count > 0)
        {
            rows.Add(new YubiKeyRow(YubiKeyRowKind.Slot, $"Slot {YubiKeyKeys.Slot}: test the challenge-response"));
            rows.AddRange(snapshot.Accounts.Select(account => new YubiKeyRow(YubiKeyRowKind.Account, $"Code: {account}", account)));
        }

        rows.Add(new YubiKeyRow(YubiKeyRowKind.Protection, snapshot.Protected
            ? "Password manager: sealed under the YubiKey (Enter removes that)"
            : "Password manager: opens with the app's own key (Enter seals it under the YubiKey)"));
        rows.Add(new YubiKeyRow(YubiKeyRowKind.Refresh, "Reread the keys"));

        Rows = rows;
        Current = rows.FirstOrDefault(row => row.Kind == YubiKeyRowKind.Key && row.Argument == selected) ?? rows.FirstOrDefault();
        Header = snapshot.Serials.Count == 0
            ? "No YubiKey connected"
            : selected.Length == 0
                ? (snapshot.Serials.Count == 1 ? $"The only key, {snapshot.Serials[0]}, is used" : "No key is selected: choose one of the keys")
                : $"The features use the key {selected}";
        Detail = snapshot.Slots;
        Status = _carried.Length > 0 ? _carried : snapshot.Error;
        _carried = string.Empty;
    }

    /// <summary>The slot summary as one line: the lines of YubiKey Manager's output joined with a separator.</summary>
    private static string Condense(string text) =>
        string.Join("  ·  ", text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
}
