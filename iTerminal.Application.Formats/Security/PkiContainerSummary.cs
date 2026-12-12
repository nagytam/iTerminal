using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using iTerminal.Application.Formats.Asn1;

namespace iTerminal.Application.Formats.Security;

/// <summary>
/// The summary the F3 viewer shows for the PKI containers that are not single certificates: a certificate revocation
/// list (<c>.crl</c>), a certification request (<c>.csr</c>), a PKCS #7 / CMS message (<c>.p7b</c>, <c>.p7s</c>,
/// <c>.p7m</c>, <c>.p7c</c>) and a PKCS #12 archive (<c>.p12</c>, <c>.pfx</c>). Each is read from its DER bytes, or from
/// the first block of its PEM text. The summary never checks a signature, never opens an encrypted part and never asks
/// for a password: the encrypted parts are counted, and their contents are not shown.
/// </summary>
public static class PkiContainerSummary
{
    /// <summary>The extensions the viewer summarizes.</summary>
    public static readonly IReadOnlySet<string> Extensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "crl", "csr", "p7b", "p7s", "p7m", "p7c", "p12", "pfx" };

    private const int MaxListed = 50;

    private const string ContentDataOid = "1.2.840.113549.1.7.1";
    private const string ContentSignedDataOid = "1.2.840.113549.1.7.2";
    private const string ContentEnvelopedDataOid = "1.2.840.113549.1.7.3";
    private const string ContentDigestedDataOid = "1.2.840.113549.1.7.5";
    private const string ContentEncryptedDataOid = "1.2.840.113549.1.7.6";
    private const string SubjectAlternativeNameOid = "2.5.29.17";
    private const string ReasonCodeOid = "2.5.29.21";
    private const string ExtensionRequestOid = "1.2.840.113549.1.9.14";
    private const string X509CertificateBagOid = "1.2.840.113549.1.12.10.1.3";

    /// <summary>True when the file name has one of the extensions the viewer summarizes.</summary>
    public static bool Applies(string fileName) =>
        Extensions.Contains(Path.GetExtension(fileName).TrimStart('.'));

    /// <summary>
    /// The lines to show. Throws <see cref="FormatException"/> when the bytes do not have the structure the extension
    /// names, so the caller can show the file as text instead.
    /// </summary>
    public static IReadOnlyList<string> Summarize(string fileName, byte[] content)
    {
        string extension = Path.GetExtension(fileName).TrimStart('.').ToLowerInvariant();
        byte[] der = content;
        string format = "DER";
        if (PemReader.IsPem(content))
        {
            (string _, byte[] block) = PemReader.DecodeFirst(content) ?? throw new FormatException("the PEM block is not complete");
            der = block;
            format = "PEM";
        }

        return extension switch
        {
            "crl" => Crl(der, format),
            "csr" => Request(der, format),
            "p7b" or "p7s" or "p7m" or "p7c" => Pkcs7(der, format),
            "p12" or "pfx" => Pkcs12(der, format),
            _ => throw new FormatException("the extension is not a PKI container"),
        };
    }

    private static IReadOnlyList<string> Crl(byte[] der, string format)
    {
        IReadOnlyList<DerNode> parts = Sequence(DerReader.ReadOne(der), "a certificate revocation list").Children();
        if (parts.Count != 3)
        {
            throw new FormatException("a certificate revocation list has three parts");
        }

        IReadOnlyList<DerNode> tbs = Sequence(parts[0], "the list to be signed").Children();
        int i = 0;
        long? version = tbs.Count > 0 && tbs[0].Tag == DerReader.Integer ? DerReader.ReadLong(tbs[i++]) : null;
        string signature = AlgorithmOf(tbs[i++]);
        string issuer = DerReader.ReadName(tbs[i++]);
        DateTimeOffset thisUpdate = DerReader.ReadTime(tbs[i++]);
        DateTimeOffset? nextUpdate = null;
        if (i < tbs.Count && tbs[i].Tag is DerReader.UtcTime or DerReader.GeneralizedTime)
        {
            nextUpdate = DerReader.ReadTime(tbs[i++]);
        }

        IReadOnlyList<DerNode> revoked = [];
        if (i < tbs.Count && tbs[i].Tag == DerReader.Sequence)
        {
            revoked = tbs[i++].Children();
        }

        int extensionCount = 0;
        if (i < tbs.Count && tbs[i].Tag == 0xA0)
        {
            extensionCount = DerReader.ReadOne(tbs[i].Content).Children().Count;
        }

        var lines = new List<string>
        {
            "Format: X.509 certificate revocation list (" + format + ")",
            "Version: " + (version is null ? "v1" : "v" + (version + 1)),
            "Signature algorithm: " + DerReader.AlgorithmName(signature),
            "Issuer: " + issuer,
            "This update: " + Utc(thisUpdate),
            "Next update: " + (nextUpdate is null ? "not set" : Utc(nextUpdate.Value)),
            "Revoked certificates: " + revoked.Count,
        };

        for (int r = 0; r < revoked.Count && r < MaxListed; r++)
        {
            IReadOnlyList<DerNode> entry = revoked[r].Children();
            string serial = DerReader.ReadHexInteger(entry[0]);
            string when = entry.Count > 1 ? Utc(DerReader.ReadTime(entry[1])) : "unknown";
            string? reason = entry.Count > 2 ? ReasonOf(entry[2]) : null;
            lines.Add($"  serial {serial}, revoked {when}" + (reason is null ? string.Empty : ", reason " + reason));
        }

        if (revoked.Count > MaxListed)
        {
            lines.Add($"  ... and {revoked.Count - MaxListed} more");
        }

        lines.Add("CRL extensions: " + extensionCount);
        return lines;
    }

    /// <summary>The CRL reason code of an entry extension list, when the entry gives one.</summary>
    private static string? ReasonOf(DerNode extensions)
    {
        foreach (DerNode extension in extensions.Children())
        {
            IReadOnlyList<DerNode> parts = extension.Children();
            if (parts.Count < 2 || DerReader.ReadOid(parts[0]) != ReasonCodeOid)
            {
                continue;
            }

            DerNode value = DerReader.ReadOne(parts[^1].Content);
            if (value.Tag != DerReader.Enumerated)
            {
                return null;
            }

            return DerReader.ReadLong(value) switch
            {
                0 => "unspecified",
                1 => "keyCompromise",
                2 => "CACompromise",
                3 => "affiliationChanged",
                4 => "superseded",
                5 => "cessationOfOperation",
                6 => "certificateHold",
                8 => "removeFromCRL",
                9 => "privilegeWithdrawn",
                10 => "aACompromise",
                var code => code.ToString(CultureInfo.InvariantCulture),
            };
        }

        return null;
    }

    private static IReadOnlyList<string> Request(byte[] der, string format)
    {
        IReadOnlyList<DerNode> parts = Sequence(DerReader.ReadOne(der), "a certification request").Children();
        if (parts.Count != 3)
        {
            throw new FormatException("a certification request has three parts");
        }

        IReadOnlyList<DerNode> info = Sequence(parts[0], "the request information").Children();
        if (info.Count < 3)
        {
            throw new FormatException("the request information is too short");
        }

        DerReader.ReadLong(info[0]);
        string subject = DerReader.ReadName(info[1]);
        IReadOnlyList<DerNode> publicKey = Sequence(info[2], "the public key").Children();
        string keyAlgorithm = AlgorithmOf(publicKey[0]);
        string keyDescription = DerReader.AlgorithmName(keyAlgorithm);
        IReadOnlyList<DerNode> keyAlgorithmParts = publicKey[0].Children();
        if (keyAlgorithm == "1.2.840.113549.1.1.1")
        {
            int bits = RsaModulusBits(publicKey[1]);
            keyDescription += bits > 0 ? $", {bits} bits" : string.Empty;
        }
        else if (keyAlgorithmParts.Count > 1 && keyAlgorithmParts[1].Tag == DerReader.ObjectIdentifier)
        {
            keyDescription += ", " + DerReader.AlgorithmName(DerReader.ReadOid(keyAlgorithmParts[1]));
        }

        var names = new List<string>();
        int attributeCount = 0;
        if (info.Count > 3 && info[3].Tag == 0xA0)
        {
            foreach (DerNode attribute in info[3].Children())
            {
                attributeCount++;
                IReadOnlyList<DerNode> pair = attribute.Children();
                if (pair.Count == 2 && DerReader.ReadOid(pair[0]) == ExtensionRequestOid)
                {
                    names.AddRange(SubjectAlternativeNames(pair[1]));
                }
            }
        }

        var lines = new List<string>
        {
            "Format: PKCS #10 certification request (" + format + ")",
            "Subject: " + subject,
            "Public key: " + keyDescription,
            "Signature algorithm: " + DerReader.AlgorithmName(AlgorithmOf(parts[1])),
            "Subject alternative names: " + (names.Count == 0 ? "none" : string.Join(", ", names)),
            "Attributes: " + attributeCount,
        };
        return lines;
    }

    /// <summary>The names in the subject alternative name extension of a request's extension set.</summary>
    private static IReadOnlyList<string> SubjectAlternativeNames(DerNode extensionSet)
    {
        var names = new List<string>();
        foreach (DerNode extensions in extensionSet.Children())
        {
            foreach (DerNode extension in extensions.Children())
            {
                IReadOnlyList<DerNode> parts = extension.Children();
                if (parts.Count < 2 || DerReader.ReadOid(parts[0]) != SubjectAlternativeNameOid)
                {
                    continue;
                }

                foreach (DerNode name in DerReader.ReadOne(parts[^1].Content).Children())
                {
                    switch (name.Tag)
                    {
                        case 0x82:
                            names.Add("DNS:" + System.Text.Encoding.ASCII.GetString(name.Content.Span));
                            break;
                        case 0x81:
                            names.Add("email:" + System.Text.Encoding.ASCII.GetString(name.Content.Span));
                            break;
                        case 0x87 when name.Content.Length is 4 or 16:
                            names.Add("IP:" + new System.Net.IPAddress(name.Content.Span).ToString());
                            break;
                    }
                }
            }
        }

        return names;
    }

    /// <summary>The bit length of the RSA modulus in a subjectPublicKey bit string, or 0 when it cannot be read.</summary>
    private static int RsaModulusBits(DerNode bitString)
    {
        try
        {
            // The first content byte of a bit string counts the unused bits, which are zero here.
            DerNode key = DerReader.ReadOne(bitString.Content[1..]);
            ReadOnlySpan<byte> modulus = key.Children()[0].Content.Span;
            int skip = 0;
            while (skip < modulus.Length - 1 && modulus[skip] == 0)
            {
                skip++;
            }

            int first = modulus[skip];
            int bits = (modulus.Length - skip - 1) * 8;
            while (first != 0)
            {
                bits++;
                first >>= 1;
            }

            return bits;
        }
        catch (Exception exception) when (exception is FormatException or ArgumentOutOfRangeException or IndexOutOfRangeException)
        {
            return 0;
        }
    }

    private static IReadOnlyList<string> Pkcs7(byte[] der, string format)
    {
        IReadOnlyList<DerNode> info = Sequence(DerReader.ReadOne(der), "a PKCS #7 message").Children();
        if (info.Count is < 1 or > 2 || info[0].Tag != DerReader.ObjectIdentifier)
        {
            throw new FormatException("a PKCS #7 message starts with a content type");
        }

        string type = DerReader.ReadOid(info[0]);
        var lines = new List<string>
        {
            "Format: PKCS #7 / CMS message (" + format + ")",
            "Content type: " + ContentTypeName(type),
        };

        DerNode? body = info.Count == 2 ? DerReader.ReadOne(info[1].Content) : null;
        switch (type)
        {
            case ContentSignedDataOid when body is not null:
                SignedData(body.Value, lines);
                break;
            case ContentEnvelopedDataOid when body is not null:
                EnvelopedData(body.Value, lines);
                break;
            case ContentDataOid when body is not null:
                lines.Add("Content: " + body.Value.Content.Length + " bytes");
                break;
            case ContentEncryptedDataOid:
                lines.Add("Content: encrypted (the key is not asked for or tried)");
                break;
            case ContentDigestedDataOid:
                lines.Add("Content: digested data");
                break;
        }

        return lines;
    }

    private static void SignedData(DerNode signedData, List<string> lines)
    {
        IReadOnlyList<DerNode> parts = Sequence(signedData, "signed data").Children();
        if (parts.Count < 4)
        {
            throw new FormatException("the signed data is too short");
        }

        lines.Add("Version: " + DerReader.ReadLong(parts[0]));
        var digests = new List<string>();
        foreach (DerNode digest in parts[1].Children())
        {
            digests.Add(DerReader.AlgorithmName(AlgorithmOf(digest)));
        }

        lines.Add("Digest algorithms: " + (digests.Count == 0 ? "none" : string.Join(", ", digests)));

        IReadOnlyList<DerNode> encapsulated = parts[2].Children();
        string signedContent = "detached (the signed content is not in this file)";
        if (encapsulated.Count == 2)
        {
            DerNode wrapped = DerReader.ReadOne(encapsulated[1].Content);
            signedContent = "embedded (" + wrapped.Content.Length + " bytes)";
        }

        lines.Add("Signed content: " + signedContent);

        int index = 3;
        IReadOnlyList<DerNode> certificates = [];
        int crlCount = 0;
        if (index < parts.Count && parts[index].Tag == 0xA0)
        {
            certificates = parts[index++].Children();
        }

        if (index < parts.Count && parts[index].Tag == 0xA1)
        {
            crlCount = parts[index++].Children().Count;
        }

        lines.Add("Certificates: " + certificates.Count);
        foreach (DerNode certificate in certificates.Take(MaxListed))
        {
            lines.Add("  " + DescribeCertificate(certificate.Raw));
        }

        lines.Add("CRLs: " + crlCount);

        IReadOnlyList<DerNode> signers = index < parts.Count ? parts[index].Children() : [];
        lines.Add("Signers: " + signers.Count);
        foreach (DerNode signer in signers.Take(MaxListed))
        {
            IReadOnlyList<DerNode> info = signer.Children();
            if (info.Count < 2)
            {
                continue;
            }

            lines.Add("  " + DescribeSigner(info[1]));
        }
    }

    private static void EnvelopedData(DerNode envelopedData, List<string> lines)
    {
        IReadOnlyList<DerNode> parts = Sequence(envelopedData, "enveloped data").Children();
        int index = 1;
        if (index < parts.Count && parts[index].Tag == 0xA0)
        {
            index++;
        }

        int recipients = index < parts.Count && parts[index].Tag == DerReader.Set ? parts[index].Children().Count : 0;
        lines.Add($"Content: encrypted for {recipients} recipient(s); it needs a private key, which is not asked for");
    }

    private static string DescribeSigner(DerNode identifier)
    {
        if (identifier.Tag == 0x80)
        {
            return "signer by subject key identifier " + Convert.ToHexString(identifier.Content.Span);
        }

        IReadOnlyList<DerNode> parts = identifier.Children();
        return parts.Count == 2
            ? $"signer {DerReader.ReadName(parts[0])}, serial {DerReader.ReadHexInteger(parts[1])}"
            : "signer";
    }

    /// <summary>A certificate's subject, issuer and expiry, read with the framework's X.509 parser (the signature is not checked).</summary>
    private static string DescribeCertificate(ReadOnlyMemory<byte> der)
    {
        try
        {
            using var parsed = X509CertificateLoader.LoadCertificate(der.ToArray());
            return $"{parsed.Subject} (issued by {parsed.Issuer}, expires {Utc(parsed.NotAfter)})";
        }
        catch (Exception exception) when (exception is CryptographicException or ArgumentException)
        {
            return "certificate that could not be read";
        }
    }

    private static IReadOnlyList<string> Pkcs12(byte[] der, string format)
    {
        IReadOnlyList<DerNode> parts = Sequence(DerReader.ReadOne(der), "a PKCS #12 archive").Children();
        if (parts.Count < 2 || parts[0].Tag != DerReader.Integer)
        {
            throw new FormatException("a PKCS #12 archive starts with its version");
        }

        var lines = new List<string>
        {
            "Format: PKCS #12 archive (" + format + ")",
            "Version: " + DerReader.ReadLong(parts[0]),
        };

        int plain = 0;
        int encrypted = 0;
        var bags = new List<string>();
        var certificates = new List<string>();
        foreach (DerNode contentInfo in SafeContents(parts[1]))
        {
            IReadOnlyList<DerNode> info = contentInfo.Children();
            if (info.Count != 2 || info[0].Tag != DerReader.ObjectIdentifier)
            {
                continue;
            }

            if (DerReader.ReadOid(info[0]) == ContentEncryptedDataOid)
            {
                encrypted++;
                continue;
            }

            plain++;
            foreach (DerNode bag in SafeBags(info[1]))
            {
                IReadOnlyList<DerNode> bagParts = bag.Children();
                if (bagParts.Count < 2 || bagParts[0].Tag != DerReader.ObjectIdentifier)
                {
                    continue;
                }

                bags.Add(BagName(DerReader.ReadOid(bagParts[0])));
                if (DerReader.ReadOid(bagParts[0]) == "1.2.840.113549.1.12.10.1.3")
                {
                    certificates.Add(CertificateBag(bagParts[1]));
                }
            }
        }

        lines.Add($"Safe contents: {plain} plain, {encrypted} encrypted (their contents are not opened)");
        lines.Add("Bags in the plain contents: " + bags.Count + (bags.Count == 0 ? string.Empty : " (" + string.Join(", ", bags.Distinct()) + ")"));
        lines.Add("Certificates in plain contents: " + certificates.Count);
        foreach (string certificate in certificates.Take(MaxListed))
        {
            lines.Add("  " + certificate);
        }

        if (parts.Count > 2)
        {
            lines.Add("Integrity: " + MacDescription(parts[2]));
        }
        else
        {
            lines.Add("Integrity: none");
        }

        lines.Add("Password: not requested; the archive is not opened");
        return lines;
    }

    /// <summary>The ContentInfo elements of the authenticated safe, which are inside an OCTET STRING in the PFX.</summary>
    private static IReadOnlyList<DerNode> SafeContents(DerNode contentInfo)
    {
        IReadOnlyList<DerNode> info = contentInfo.Children();
        if (info.Count != 2 || info[1].Tag != 0xA0)
        {
            return [];
        }

        DerNode octets = info[1].Children()[0];
        ReadOnlyMemory<byte> bytes = octets.IsConstructed ? ConcatenatedContent(octets) : octets.Content;
        return DerReader.ReadAll(bytes);
    }

    private static IReadOnlyList<DerNode> SafeBags(DerNode content)
    {
        if (content.Tag != 0xA0)
        {
            return [];
        }

        DerNode octets = content.Children()[0];
        ReadOnlyMemory<byte> bytes = octets.IsConstructed ? ConcatenatedContent(octets) : octets.Content;
        return DerReader.ReadAll(DerReader.ReadOne(bytes).Content);
    }

    private static ReadOnlyMemory<byte> ConcatenatedContent(DerNode constructed)
    {
        var buffer = new List<byte>();
        foreach (DerNode part in constructed.Children())
        {
            buffer.AddRange(part.Content.ToArray());
        }

        return buffer.ToArray();
    }

    private static string CertificateBag(DerNode certificateBag)
    {
        IReadOnlyList<DerNode> parts = certificateBag.Children();
        if (parts.Count < 2)
        {
            return "certificate that could not be read";
        }

        // The certificate's DER bytes are the content of the OCTET STRING in the bag's [0] wrapper.
        return DescribeCertificate(parts[1].Children()[0].Content);
    }

    private static string MacDescription(DerNode macData)
    {
        IReadOnlyList<DerNode> parts = macData.Children();
        if (parts.Count < 2)
        {
            return "present, not readable";
        }

        string digest = DerReader.AlgorithmName(AlgorithmOf(parts[0].Children()[0]));
        string iterations = parts.Count > 2 && parts[2].Tag == DerReader.Integer
            ? ", " + DerReader.ReadLong(parts[2]).ToString(CultureInfo.InvariantCulture) + " iterations"
            : string.Empty;
        return $"MAC with {digest}{iterations}";
    }

    private static string BagName(string oid) => oid switch
    {
        "1.2.840.113549.1.12.10.1.1" => "key bag",
        "1.2.840.113549.1.12.10.1.2" => "shrouded key bag",
        "1.2.840.113549.1.12.10.1.3" => "certificate bag",
        "1.2.840.113549.1.12.10.1.4" => "CRL bag",
        "1.2.840.113549.1.12.10.1.5" => "secret bag",
        "1.2.840.113549.1.12.10.1.6" => "safe contents bag",
        _ => oid,
    };

    private static string ContentTypeName(string oid) => oid switch
    {
        ContentDataOid => "data",
        ContentSignedDataOid => "signedData (signed)",
        ContentEnvelopedDataOid => "envelopedData (encrypted)",
        ContentDigestedDataOid => "digestedData",
        ContentEncryptedDataOid => "encryptedData (password encrypted)",
        _ => oid,
    };

    /// <summary>The algorithm identifier's object identifier (its first element).</summary>
    private static string AlgorithmOf(DerNode algorithm)
    {
        IReadOnlyList<DerNode> parts = algorithm.Children();
        if (parts.Count == 0)
        {
            throw new FormatException("an algorithm identifier was expected");
        }

        return DerReader.ReadOid(parts[0]);
    }

    private static DerNode Sequence(DerNode node, string what)
    {
        if (node.Tag != DerReader.Sequence)
        {
            throw new FormatException($"{what} is not a sequence");
        }

        return node;
    }

    private static string Utc(DateTimeOffset value) => value.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture);
}
