using System.Security.Cryptography;
using iTerminal.Application.Services.Encryption;
using iTerminal.Application.Services.YubiKey;
using iTerminal.Infrastructure.Services;

using iTerminal.Core.Test.Helper;

namespace iTerminal.Core.Test.Services.Encryption;

/// <summary>The YubiKey form of the file format: the key is combined with the key's answer to the file's salt.</summary>
[TestClass]
public class FileEncryptionYubiKeyTest
{
    private readonly FileEncryptionService _service = new(new FileSystemService()) { Iterations = FileEncryptionService.MinIterations, ChunkSize = 1000 };

    private static readonly byte[] KeyOne = Enumerable.Repeat((byte)3, 20).ToArray();
    private static readonly byte[] KeyTwo = Enumerable.Repeat((byte)4, 20).ToArray();

    private static YubiKeyChallengeResponder Responder(byte[] secret) =>
        (challenge, _) => Task.FromResult(HMACSHA1.HashData(secret, challenge));

    private static readonly byte[] Plain = Enumerable.Range(0, 2500).Select(i => (byte)(i * 31)).ToArray();

    private async Task<byte[]> EncryptAsync(string passphrase, YubiKeyChallengeResponder? yubiKey)
    {
        using var input = new MemoryStream(Plain);
        using var output = new MemoryStream();
        await _service.EncryptAsync(input, output, passphrase, yubiKey: yubiKey);
        return output.ToArray();
    }

    private async Task<byte[]> DecryptAsync(byte[] encrypted, string passphrase, YubiKeyChallengeResponder? yubiKey)
    {
        using var input = new MemoryStream(encrypted);
        using var output = new MemoryStream();
        await _service.DecryptAsync(input, output, passphrase, yubiKey: yubiKey);
        return output.ToArray();
    }

    [TestMethod]
    public async Task AFileWithTheYubiKeyFormOpensWithPassphraseAndKey()
    {
        var encrypted = await EncryptAsync("correct horse", Responder(KeyOne));

        Assert.AreEqual(FileEncryptionService.KdfPbkdf2AndYubiKey, encrypted[6]);
        CollectionAssert.AreEqual(Plain, await DecryptAsync(encrypted, "correct horse", Responder(KeyOne)));
    }

    [TestMethod]
    public async Task TheKeyIsAskedForTheFilesOwnSalt()
    {
        byte[]? asked = null;
        var encrypted = await EncryptAsync("passphrase", (challenge, _) =>
        {
            asked = challenge;
            return Task.FromResult(HMACSHA1.HashData(KeyOne, challenge));
        });

        CollectionAssert.AreEqual(encrypted[16..32], asked);
    }

    [TestMethod]
    public async Task AFileWithTheYubiKeyFormIsRefusedWithoutTheKey()
    {
        var encrypted = await EncryptAsync("passphrase", Responder(KeyOne));

        var exception = await AsyncThrows.ThrowsAsync<EncryptionException>(() => DecryptAsync(encrypted, "passphrase", yubiKey: null));

        Assert.AreEqual(EncryptionFailure.YubiKeyRequired, exception.Failure);
    }

    [TestMethod]
    public async Task AnotherKeyOrAWrongPassphraseIsNotAccepted()
    {
        var encrypted = await EncryptAsync("passphrase", Responder(KeyOne));

        var wrongKey = await AsyncThrows.ThrowsAsync<EncryptionException>(() => DecryptAsync(encrypted, "passphrase", Responder(KeyTwo)));
        var wrongPassphrase = await AsyncThrows.ThrowsAsync<EncryptionException>(() => DecryptAsync(encrypted, "passphrase2", Responder(KeyOne)));

        Assert.AreEqual(EncryptionFailure.WrongPassphraseOrCorrupt, wrongKey.Failure);
        Assert.AreEqual("Wrong passphrase or YubiKey, or the file is damaged.", wrongKey.Message);
        Assert.AreEqual(EncryptionFailure.WrongPassphraseOrCorrupt, wrongPassphrase.Failure);
    }

    [TestMethod]
    public async Task APassphraseOnlyFileIgnoresAKeyOffered()
    {
        var encrypted = await EncryptAsync("passphrase", yubiKey: null);
        var asked = false;

        var plain = await DecryptAsync(encrypted, "passphrase", (_, _) =>
        {
            asked = true;
            return Task.FromResult(new byte[20]);
        });

        Assert.AreEqual(FileEncryptionService.KdfPbkdf2Sha256, encrypted[6]);
        Assert.IsFalse(asked);
        CollectionAssert.AreEqual(Plain, plain);
    }

    [TestMethod]
    public async Task AKeyFailureReachesTheCaller()
    {
        var failing = new YubiKeyException(YubiKeyFailure.NoKey, "No YubiKey is connected.");

        var exception = await AsyncThrows.ThrowsAsync<YubiKeyException>(() => EncryptAsync("passphrase", (_, _) => throw failing));

        Assert.AreEqual(YubiKeyFailure.NoKey, exception.Failure);
    }
}
