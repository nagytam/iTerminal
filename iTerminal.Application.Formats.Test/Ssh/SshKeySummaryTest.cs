using iTerminal.Application.Formats.Ssh;

namespace iTerminal.Application.Formats.Test.Ssh;

/// <summary>
/// The OpenSSH public key summary, checked on the examples in Test/FileTypes. No private key is committed: the private key
/// header is checked on a synthetic marker line, and only the header is shown.
/// </summary>
[TestClass]
public class SshKeySummaryTest
{
    private static string Sample(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "FileTypes", name));

    [TestMethod]
    public void Ed25519PublicKey_ListsTypeFingerprintAndComment()
    {
        var lines = SshKeySummary.Summarize(Sample("example.pub"));

        CollectionAssert.Contains(lines.ToList(), "Format: OpenSSH public key");
        CollectionAssert.Contains(lines.ToList(), "Key type: ssh-ed25519");
        CollectionAssert.Contains(lines.ToList(), "Fingerprint: SHA256:XIJ4Mj/kUYhK+ovceSAgFWfLKUPlyStykDrIg42y8NU");
        CollectionAssert.Contains(lines.ToList(), "Comment: iterminal-example");
    }

    [TestMethod]
    public void RsaPublicKey_ReportsTheKeySize()
    {
        var lines = SshKeySummary.Summarize(Sample("example-rsa.pub"));

        CollectionAssert.Contains(lines.ToList(), "Key type: ssh-rsa");
        CollectionAssert.Contains(lines.ToList(), "Key size: 2048 bits");
    }

    [TestMethod]
    public void OpenSshPrivateKeyHeader_IsNamedWithoutKeyMaterial()
    {
        // A synthetic unencrypted key: the magic, the cipher and KDF names, an empty KDF option, one key, and its public key
        // blob (the type and a 32-byte value). No real private key is committed.
        byte[] publicBlob = Blob("ssh-ed25519"u8.ToArray(), new byte[32]);
        byte[] body = [.. "openssh-key-v1\0"u8, .. Blob("none"u8.ToArray()), .. Blob("none"u8.ToArray()), .. Blob([]), .. Count(1), .. Blob(publicBlob)];
        string text = "-----BEGIN OPENSSH PRIVATE KEY-----\n" + Convert.ToBase64String(body) + "\n-----END OPENSSH PRIVATE KEY-----\n";

        var lines = SshKeySummary.Summarize(text);

        CollectionAssert.Contains(lines.ToList(), "Format: OpenSSH private key (one key)");
        CollectionAssert.Contains(lines.ToList(), "Encryption: none (no passphrase)");
        CollectionAssert.Contains(lines.ToList(), "Key type: ssh-ed25519");
        Assert.IsFalse(lines.Any(line => line.Contains(Convert.ToBase64String(body), StringComparison.Ordinal)));
    }

    private static byte[] Blob(byte[] value)
    {
        var result = new byte[4 + value.Length];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(result, (uint)value.Length);
        value.CopyTo(result, 4);
        return result;
    }

    private static byte[] Blob(byte[] first, byte[] second) => [.. Blob(first), .. Blob(second)];

    private static byte[] Count(uint value)
    {
        var result = new byte[4];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(result, value);
        return result;
    }
}
