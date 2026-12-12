using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using iTerminal.Application.Formats.Asn1;

namespace iTerminal.Application.Formats.Ssh;

/// <summary>
/// The summary the F3 viewer puts above an SSH key file: the key type, the size of an RSA key, the SHA-256 fingerprint
/// that <c>ssh-keygen -l</c> prints, the comment, and for a private key whether it is protected by a passphrase. The
/// summary reads the public part and the header of a private key. It never prints key material, and it never tries a
/// passphrase.
/// </summary>
public static class SshKeySummary
{
    private const string OpenSshPrivateBegin = "-----BEGIN OPENSSH PRIVATE KEY-----";
    private const string OpenSshMagic = "openssh-key-v1";

    /// <summary>True when the file name is a key file the summary applies to: a public key, a PuTTY key, or an OpenSSH default key name.</summary>
    public static bool Applies(string fileName)
    {
        string name = Path.GetFileName(fileName);
        string extension = Path.GetExtension(name);
        return extension.Equals(".pub", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".ppk", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("id_", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The summary lines. Throws <see cref="FormatException"/> when the text holds no SSH key.</summary>
    public static IReadOnlyList<string> Summarize(string text)
    {
        string trimmed = text.TrimStart('﻿', ' ', '\t', '\r', '\n');
        if (trimmed.StartsWith("PuTTY-User-Key-File-", StringComparison.Ordinal))
        {
            return PuttyKey(trimmed);
        }

        if (trimmed.StartsWith(OpenSshPrivateBegin, StringComparison.Ordinal))
        {
            return OpenSshPrivateKey(trimmed);
        }

        if (trimmed.StartsWith("-----BEGIN ", StringComparison.Ordinal))
        {
            return LegacyPemKey(trimmed);
        }

        if (trimmed.StartsWith("ssh-", StringComparison.Ordinal) || trimmed.StartsWith("ecdsa-", StringComparison.Ordinal)
            || trimmed.StartsWith("sk-", StringComparison.Ordinal))
        {
            return PublicKeyLine(trimmed);
        }

        throw new FormatException("the text holds no SSH key");
    }

    private static IReadOnlyList<string> PublicKeyLine(string text)
    {
        string line = text.Split('\n')[0].Trim();
        string[] parts = line.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2)
        {
            throw new FormatException("a public key line has a type and a key");
        }

        byte[] blob = DecodeBase64(parts[1]);
        var lines = new List<string>
        {
            "Format: OpenSSH public key",
            "Key type: " + KeyTypeOf(blob),
        };
        AddKeySize(lines, blob);
        lines.Add("Fingerprint: " + Fingerprint(blob));
        lines.Add("Comment: " + (parts.Length > 2 ? parts[2] : "none"));
        return lines;
    }

    private static IReadOnlyList<string> OpenSshPrivateKey(string text)
    {
        string body = Body(text, OpenSshPrivateBegin, "-----END OPENSSH PRIVATE KEY-----");
        byte[] data = DecodeBase64(body);
        if (data.Length < OpenSshMagic.Length + 1 || Encoding.ASCII.GetString(data, 0, OpenSshMagic.Length) != OpenSshMagic)
        {
            throw new FormatException("the OpenSSH key has no magic header");
        }

        int offset = OpenSshMagic.Length + 1;
        string cipher = ReadString(data, ref offset);
        string kdf = ReadString(data, ref offset);
        ReadBytes(data, ref offset);
        uint keyCount = ReadUInt32(data, ref offset);
        byte[] publicKey = ReadBytes(data, ref offset);

        var lines = new List<string>
        {
            "Format: OpenSSH private key (" + (keyCount == 1 ? "one key" : keyCount + " keys") + ")",
            "Key type: " + KeyTypeOf(publicKey),
            "Encryption: " + (cipher == "none" ? "none (no passphrase)" : cipher + ", passphrase protected (" + kdf + ")"),
        };
        AddKeySize(lines, publicKey);
        lines.Add("Fingerprint: " + Fingerprint(publicKey));
        return lines;
    }

    private static IReadOnlyList<string> LegacyPemKey(string text)
    {
        int labelEnd = text.IndexOf("-----", 11, StringComparison.Ordinal);
        if (labelEnd < 0)
        {
            throw new FormatException("the PEM label is not complete");
        }

        string label = text[11..labelEnd];
        if (!label.EndsWith("PRIVATE KEY", StringComparison.Ordinal))
        {
            throw new FormatException("the PEM block is not a private key");
        }

        string keyType = label.Replace("PRIVATE KEY", string.Empty).Trim() switch
        {
            "RSA" => "RSA",
            "EC" => "ECDSA",
            "DSA" => "DSA",
            "ENCRYPTED" => "PKCS #8 (encrypted)",
            _ => "PKCS #8",
        };
        bool encrypted = label == "ENCRYPTED" || text.Contains("Proc-Type: 4,ENCRYPTED", StringComparison.Ordinal);
        return
        [
            "Format: PEM private key (" + label + ")",
            "Key type: " + keyType,
            "Encryption: " + (encrypted ? "passphrase protected" : "none"),
        ];
    }

    private static IReadOnlyList<string> PuttyKey(string text)
    {
        string[] lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        string header = lines[0];
        string version = header.Substring("PuTTY-User-Key-File-".Length, 1);
        string algorithm = header[(header.IndexOf(':') + 1)..].Trim();
        string encryption = Field(lines, "Encryption") ?? "none";
        string comment = Field(lines, "Comment") ?? string.Empty;
        int publicCount = int.TryParse(Field(lines, "Public-Lines"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int count) ? count : 0;
        var publicBase64 = new StringBuilder();
        int start = Array.FindIndex(lines, line => line.StartsWith("Public-Lines:", StringComparison.Ordinal)) + 1;
        for (int i = start; i < lines.Length && i < start + publicCount; i++)
        {
            publicBase64.Append(lines[i].Trim());
        }

        var summary = new List<string>
        {
            "Format: PuTTY private key (version " + version + ")",
            "Key type: " + algorithm,
            "Encryption: " + (encryption == "none" ? "none (no passphrase)" : encryption + ", passphrase protected"),
        };
        if (comment.Length > 0)
        {
            summary.Add("Comment: " + comment);
        }

        if (publicBase64.Length > 0)
        {
            byte[] blob = DecodeBase64(publicBase64.ToString());
            AddKeySize(summary, blob);
            summary.Add("Fingerprint: " + Fingerprint(blob));
        }

        return summary;
    }

    private static string? Field(string[] lines, string name)
    {
        string prefix = name + ": ";
        foreach (string line in lines)
        {
            if (line.StartsWith(prefix, StringComparison.Ordinal))
            {
                return line[prefix.Length..];
            }
        }

        return null;
    }

    /// <summary>The key type named at the start of a public key blob (an SSH string).</summary>
    private static string KeyTypeOf(byte[] blob)
    {
        int offset = 0;
        return ReadString(blob, ref offset);
    }

    /// <summary>For an RSA key, the modulus size in bits; nothing for other types.</summary>
    private static void AddKeySize(List<string> lines, byte[] blob)
    {
        int offset = 0;
        string type = ReadString(blob, ref offset);
        if (type != "ssh-rsa")
        {
            return;
        }

        _ = ReadBytes(blob, ref offset);
        byte[] modulus = ReadBytes(blob, ref offset);
        int skip = 0;
        while (skip < modulus.Length - 1 && modulus[skip] == 0)
        {
            skip++;
        }

        int bits = (modulus.Length - skip - 1) * 8;
        for (int first = modulus[skip]; first != 0; first >>= 1)
        {
            bits++;
        }

        lines.Add($"Key size: {bits} bits");
    }

    /// <summary>The SHA-256 fingerprint in the form <c>ssh-keygen -l</c> prints.</summary>
    private static string Fingerprint(byte[] blob) =>
        "SHA256:" + Convert.ToBase64String(SHA256.HashData(blob)).TrimEnd('=');

    private static string Body(string text, string begin, string end)
    {
        int start = text.IndexOf(begin, StringComparison.Ordinal) + begin.Length;
        int stop = text.IndexOf(end, start, StringComparison.Ordinal);
        if (stop < 0)
        {
            throw new FormatException("the key block is not complete");
        }

        return text[start..stop];
    }

    private static byte[] DecodeBase64(string text)
    {
        string clean = new(text.Where(c => !char.IsWhiteSpace(c)).ToArray());
        try
        {
            return Convert.FromBase64String(clean);
        }
        catch (FormatException)
        {
            throw new FormatException("the key is not base64");
        }
    }

    private static uint ReadUInt32(byte[] data, ref int offset)
    {
        if (offset + 4 > data.Length)
        {
            throw new FormatException("the key ends inside a length");
        }

        uint value = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
        offset += 4;
        return value;
    }

    /// <summary>An SSH string: a 32-bit length, then the bytes.</summary>
    private static byte[] ReadBytes(byte[] data, ref int offset)
    {
        uint length = ReadUInt32(data, ref offset);
        if (length > data.Length - offset)
        {
            throw new FormatException("the key ends inside a field");
        }

        byte[] value = data[offset..(offset + (int)length)];
        offset += (int)length;
        return value;
    }

    private static string ReadString(byte[] data, ref int offset) => Encoding.ASCII.GetString(ReadBytes(data, ref offset));
}
