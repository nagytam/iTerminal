using System.Security.Cryptography;
using iTerminal.Application.Services;

namespace iTerminal.Application.Services.YubiKey;

/// <summary>
/// The password manager's YubiKey protection: the store's key is sealed under the key's answer to a fresh challenge, so the
/// passwords open only with that YubiKey, and not with the app's own key on this machine. Each call waits for the key (and for
/// its touch), so it runs on a background task; the storage itself is <see cref="IPasswordManager"/>'s.
/// </summary>
public sealed class YubiKeyPasswordProtection(IPasswordManager passwords, IYubiKeyService yubiKey)
{
    /// <summary>Whether the store is sealed under a YubiKey's answer.</summary>
    public bool IsProtected => passwords.RequiresYubiKey;

    /// <summary>Opens a protected store with the key's answer to its stored challenge. False when that key does not open it.</summary>
    public async Task<bool> UnlockAsync(CancellationToken cancellationToken = default)
    {
        var challenge = passwords.YubiKeyChallenge()
            ?? throw new InvalidOperationException("The password manager is not protected by a YubiKey.");
        var response = await yubiKey.ChallengeResponseAsync(challenge, cancellationToken);
        return passwords.UnlockWithYubiKey(response);
    }

    /// <summary>
    /// Seals the unlocked store under the selected key. The answer is checked against the sealed copy before the app's own key is dropped
    /// (the storage does that), so a failed check leaves the store as it was.
    /// </summary>
    public async Task ProtectAsync(CancellationToken cancellationToken = default)
    {
        if (!passwords.IsUnlocked)
        {
            throw new InvalidOperationException("Unlock the password manager before protecting it with a YubiKey.");
        }

        var challenge = RandomNumberGenerator.GetBytes(YubiKeyKeys.ChallengeLength);
        var response = await yubiKey.ChallengeResponseAsync(challenge, cancellationToken);
        passwords.ProtectWithYubiKey(challenge, response);
    }

    /// <summary>Puts the app's own key back on the store, so it opens without a YubiKey again. The store must be unlocked.</summary>
    public void Unprotect() => passwords.RemoveYubiKeyProtection();
}
