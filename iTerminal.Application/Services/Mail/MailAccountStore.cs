using System.Text.Json;
using iTerminal.Application.Services;
using iTerminal.Domain.Model.Mail;

namespace iTerminal.Application.Services.Mail;

/// <summary>
/// The configured accounts, kept as one JSON list in the settings table under <see cref="SettingsKey"/>. Not
/// a database table, for the reason the calendar gives: a new table would change the schema stamp.
/// </summary>
public sealed class MailAccountStore(ISettingsService settingsService)
{
    public const string SettingsKey = "MailAccounts";

    private static readonly JsonSerializerOptions Json = new();

    private List<MailAccount>? _accounts;

    /// <summary>The configured accounts. The dialog works with the first.</summary>
    public IReadOnlyList<MailAccount> Accounts
    {
        get
        {
            EnsureLoaded();
            return _accounts!.AsReadOnly();
        }
    }

    public void Save(MailAccount account)
    {
        EnsureLoaded();
        var index = _accounts!.FindIndex(a => a.Id == account.Id);
        if (index < 0)
        {
            _accounts.Add(account);
        }
        else
        {
            _accounts[index] = account;
        }

        Write();
    }

    public void Remove(string id)
    {
        EnsureLoaded();
        if (_accounts!.RemoveAll(a => a.Id == id) > 0)
        {
            Write();
        }
    }

    private void EnsureLoaded()
    {
        if (_accounts is not null)
        {
            return;
        }

        _accounts = [];
        try
        {
            var json = settingsService.Get(SettingsKey);
            if (!string.IsNullOrWhiteSpace(json))
            {
                // A null entry ("[null]") is not an account; the rest of the list is still good.
                _accounts.AddRange((JsonSerializer.Deserialize<List<MailAccount>>(json, Json) ?? []).Where(account => account is not null));
            }
        }
        catch (JsonException)
        {
            // A damaged value must not stop the mail dialog opening; the next save replaces it.
        }
    }

    private void Write()
    {
        settingsService.Set(SettingsKey, JsonSerializer.Serialize(_accounts, Json));
        settingsService.Write();
    }
}
