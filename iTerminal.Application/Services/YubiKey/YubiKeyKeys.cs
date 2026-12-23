using System.Security.Cryptography;
using System.Text;

namespace iTerminal.Application.Services.YubiKey;

/// <summary>
/// The key derivation the YubiKey features share. A YubiKey answer is a secret of the key, not a password: it is combined with
/// the file's or the vault's own random salt through HKDF-SHA256, so the same answer serves every file and every purpose
/// without the outputs being related.
/// </summary>
public static class YubiKeyKeys
{
    /// <summary>The slot whose HMAC-SHA1 challenge-response the features use. Slot 2 is the one YubiKey Manager sets up by default for it.</summary>
    public const int Slot = 2;

    /// <summary>The length of an HMAC-SHA1 answer.</summary>
    public const int ResponseLength = 20;

    /// <summary>The length of a fresh challenge. Within the 64 bytes the key accepts.</summary>
    public const int ChallengeLength = 32;

    /// <summary>The length of a derived key: AES-256.</summary>
    public const int KeyLength = 32;

    /// <summary>A 32-byte key from <paramref name="secret"/>, <paramref name="salt"/> and the purpose the key is for.</summary>
    public static byte[] DeriveKey(ReadOnlySpan<byte> secret, ReadOnlySpan<byte> salt, string purpose)
    {
        var key = new byte[KeyLength];
        HKDF.DeriveKey(HashAlgorithmName.SHA256, secret, key, salt, Encoding.UTF8.GetBytes(purpose));
        return key;
    }
}
