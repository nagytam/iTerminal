namespace iTerminal.Application.Services.YubiKey;

/// <summary>Why a YubiKey operation failed. The dialog and the file operations word their message from it.</summary>
public enum YubiKeyFailure
{
    /// <summary>The <c>ykman</c> command-line tool (YubiKey Manager) is not installed or not on the PATH.</summary>
    ToolMissing,

    /// <summary>No YubiKey is connected.</summary>
    NoKey,

    /// <summary>Several YubiKeys are connected and none is selected.</summary>
    Ambiguous,

    /// <summary>The key has no challenge-response credential in slot 2.</summary>
    NotConfigured,

    /// <summary>The key was asked and did not answer: the touch did not come, the key was pulled out, or the tool refused.</summary>
    Failed,
}

/// <summary>A YubiKey operation that did not complete. It is an <see cref="InvalidOperationException"/>, so the file operations that already catch that type report it.</summary>
public sealed class YubiKeyException(YubiKeyFailure failure, string message) : InvalidOperationException(message)
{
    public YubiKeyFailure Failure { get; } = failure;
}

/// <summary>
/// Asks the YubiKey for its HMAC-SHA1 answer to a challenge (slot 2). The answer is 20 bytes and is the secret the features
/// derive their keys from. It may wait for a touch, so it is always awaited on a background task.
/// </summary>
public delegate Task<byte[]> YubiKeyChallengeResponder(byte[] challenge, CancellationToken cancellationToken);

/// <summary>
/// The YubiKey features: which key is used, the challenge-response answer that protects files and the password manager, and the
/// one-time codes stored on the key (OATH). It talks to the key through YubiKey Manager's <c>ykman</c> command, never directly to the
/// USB device, so no native library is shipped. Nothing here configures a key: a slot is set up by the user in YubiKey Manager.
/// </summary>
public interface IYubiKeyService
{
    /// <summary>The serial number of the key the features use. Null means the only connected key, which is an error when several are connected.</summary>
    string? SelectedSerial { get; set; }

    /// <summary>Whether <c>ykman</c> runs at all.</summary>
    Task<bool> IsToolInstalledAsync(CancellationToken cancellationToken = default);

    /// <summary>The serial numbers of the connected keys; empty when none is connected.</summary>
    Task<IReadOnlyList<string>> ListSerialsAsync(CancellationToken cancellationToken = default);

    /// <summary>The slot summary of the selected key, as YubiKey Manager prints it (bounded).</summary>
    Task<string> DescribeSlotsAsync(CancellationToken cancellationToken = default);

    /// <summary>The 20-byte HMAC-SHA1 answer of slot 2 to <paramref name="challenge"/> (1 to 64 bytes).</summary>
    Task<byte[]> ChallengeResponseAsync(byte[] challenge, CancellationToken cancellationToken = default);

    /// <summary>The names of the OATH accounts stored on the selected key.</summary>
    Task<IReadOnlyList<string>> ListOathAccountsAsync(CancellationToken cancellationToken = default);

    /// <summary>The current one-time code of one OATH account, as typed (six to eight digits).</summary>
    Task<string> OathCodeAsync(string account, CancellationToken cancellationToken = default);
}
