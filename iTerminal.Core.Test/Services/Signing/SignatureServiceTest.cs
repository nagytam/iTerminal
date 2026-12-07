using iTerminal.Application.Services.Signing;
using iTerminal.Security.Signing;
using iTerminal.Core.Test.Helper;
using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Text;

namespace iTerminal.Core.Test.Services.Signing;

[TestClass]
public class SignatureServiceTest
{
    private string _root = null!;

    [TestInitialize]
    public void CreateSandbox() => _root = Directory.CreateTempSubdirectory("iTerminal.Signing.").FullName;

    [TestCleanup]
    public void DeleteSandbox()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private string Write(string name, string content)
    {
        var path = Path.Combine(_root, name);
        File.WriteAllText(path, content);
        return path;
    }

    /// <summary>A runner that says every file is unsigned to Authenticode, so only the detached signatures speak.</summary>
    private static FakeProcessRunner Runner() =>
        new FakeProcessRunner().Answer("pwsh", "NotSigned\n\nThe file is not signed.").Answer("powershell", "NotSigned\n\nThe file is not signed.");

    #region gpg status
    [TestMethod]
    [Timeout(15_000)]
    public void ParseGpgStatus_AGoodSignature_NamesTheSigner()
    {
        var verdict = SignatureParser.ParseGpgStatus("[GNUPG:] NEWSIG\n[GNUPG:] GOODSIG 1A2B3C4D5E6F7788 Ada Lovelace <ada@example.org>\n[GNUPG:] VALIDSIG ...", 0, "");

        Assert.AreEqual(SignatureStatus.Valid, verdict.Status);
        Assert.AreEqual("Ada Lovelace <ada@example.org> (1A2B3C4D5E6F7788)", verdict.Signer);
    }

    [TestMethod]
    [Timeout(15_000)]
    public void ParseGpgStatus_ABadSignature_IsInvalid()
    {
        var verdict = SignatureParser.ParseGpgStatus("[GNUPG:] BADSIG 1A2B3C4D5E6F7788 Ada", 1, "");

        Assert.AreEqual(SignatureStatus.Invalid, verdict.Status);
    }

    [TestMethod]
    [Timeout(15_000)]
    public void ParseGpgStatus_ARevokedKey_IsNotTrusted()
    {
        Assert.AreEqual(SignatureStatus.Invalid, SignatureParser.ParseGpgStatus("[GNUPG:] REVKEYSIG AAAA Ada", 1, "").Status);
    }

    [TestMethod]
    [Timeout(15_000)]
    public void ParseGpgStatus_AnExpiredKey_StillMatchesButSaysSo()
    {
        var verdict = SignatureParser.ParseGpgStatus("[GNUPG:] EXPKEYSIG AAAA Ada", 0, "");

        Assert.AreEqual(SignatureStatus.Valid, verdict.Status);
        StringAssert.Contains(verdict.Message, "expired");
    }

    [TestMethod]
    [Timeout(15_000)]
    public void ParseGpgStatus_AKeyNotInTheKeyring_IsAnUnknownSignerWithTheIdToFetch()
    {
        var verdict = SignatureParser.ParseGpgStatus("[GNUPG:] ERRSIG AAAA 1 8 00 1 9 01 AAAA\n[GNUPG:] NO_PUBKEY AAAA1111BBBB2222", 2, "");

        Assert.AreEqual(SignatureStatus.UnknownSigner, verdict.Status);
        StringAssert.Contains(verdict.Message, "AAAA1111BBBB2222");
    }

    [TestMethod]
    [Timeout(15_000)]
    public void ParseGpgStatus_NotASignatureAtAll_IsNotSigned()
    {
        Assert.AreEqual(SignatureStatus.NotSigned, SignatureParser.ParseGpgStatus("[GNUPG:] NODATA 3", 2, "").Status);
    }

    [TestMethod]
    [Timeout(15_000)]
    public void ParseGpgStatus_NoVerdict_FallsBackToTheTool()
    {
        var verdict = SignatureParser.ParseGpgStatus(string.Empty, 2, "gpg: something broke");

        Assert.AreEqual(SignatureStatus.Unavailable, verdict.Status);
        Assert.AreEqual("gpg: something broke", verdict.Message);
    }
    #endregion

    #region Verify
    [TestMethod]
    [Timeout(15_000)]
    public async Task VerifyAsync_ASignatureBesideTheFile_IsCheckedWithGpgAndNothingIsSplicedIntoTheCommand()
    {
        var file = Write("release.zip", "x");
        Write("release.zip.asc", "-----BEGIN PGP SIGNATURE-----\n");
        var runner = Runner().Answer("gpg", "[GNUPG:] GOODSIG AAAA Ada");

        var verdicts = await new SignatureService(runner).VerifyAsync(file);

        var gpg = verdicts.Single(v => v.Method == SignatureMethod.Gpg);
        Assert.AreEqual(SignatureStatus.Valid, gpg.Status);
        var call = runner.Calls.Single(c => c.FileName == "gpg");
        CollectionAssert.AreEqual(new[] { "--status-fd", "1", "--batch", "--no-tty", "--verify", file + ".asc", file }, call.Arguments.ToArray());
    }

    /// <summary>A detached signature made by gpg 2.4.9 with a throwaway key (version 4). Only the signature is kept.</summary>
    private const string GpgV4Armor = """
        -----BEGIN PGP SIGNATURE-----

        iHUEABYIAB0WIQSkLvOeh1cxCf0X2vsv5fIZAYukGwUCawBxbAAKCRAv5fIZAYuk
        G+SIAP0ROqWOB7vZ5t3s1oavKQSkjsTlBsXinF14cHTa/py35AEAliGAkgJja6dW
        6oPG/7gD9TrYio3BMRHfA/dh6QZTNQs=
        =VDEd
        -----END PGP SIGNATURE-----
        """;

    [TestMethod]
    [Timeout(15_000)]
    public async Task VerifyAsync_GpgSignature_AttachesTheFirstPacketReadFromTheFile()
    {
        var file = Write("release.zip", "x");
        Write("release.zip.asc", GpgV4Armor);
        var runner = Runner().Answer("gpg", "[GNUPG:] GOODSIG 2FE5F219018BA41B Throwaway Test");

        var verdicts = await new SignatureService(runner).VerifyAsync(file);

        var gpg = verdicts.Single(v => v.Method == SignatureMethod.Gpg);
        Assert.AreEqual(SignatureStatus.Valid, gpg.Status);
        Assert.AreEqual(4, gpg.Packet?.Version);
        Assert.AreEqual("A42EF39E87573109FD17DAFB2FE5F219018BA41B", gpg.Packet?.Fingerprint);
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task VerifyAsync_GpgSignatureThatIsNotOpenPgp_KeepsTheVerdictWithNoPacket()
    {
        var file = Write("release.zip", "x");
        Write("release.zip.asc", "-----BEGIN PGP SIGNATURE-----\n\nnot base64 !!\n-----END PGP SIGNATURE-----\n");
        var runner = Runner().Answer("gpg", "[GNUPG:] NODATA 1", exitCode: 2);

        var verdicts = await new SignatureService(runner).VerifyAsync(file);

        var gpg = verdicts.Single(v => v.Method == SignatureMethod.Gpg);
        Assert.AreEqual(SignatureStatus.NotSigned, gpg.Status);
        Assert.IsNull(gpg.Packet);
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task VerifyAsync_GpgMissing_KeepsThePacketBesideTheUnavailableVerdict()
    {
        var file = Write("release.zip", "x");
        Write("release.zip.asc", GpgV4Armor);
        var runner = Runner().Answer("gpg", string.Empty, exitCode: -1);

        var verdicts = await new SignatureService(runner).VerifyAsync(file);

        var gpg = verdicts.Single(v => v.Method == SignatureMethod.Gpg);
        Assert.AreEqual(SignatureStatus.Unavailable, gpg.Status);
        Assert.AreEqual("A42EF39E87573109FD17DAFB2FE5F219018BA41B", gpg.Packet?.Fingerprint);
    }

    [TestMethod]
    [Timeout(15_000)]
    [DoNotParallelize]
    public async Task VerifyAsync_SpeaksTheChosenLanguage()
    {
        iConsole.Localization.Localizer localizer = new([new iConsole.Localization.ResourceLocalizationSource(
            new System.Resources.ResourceManager("iTerminal.Application.Localization.Resources.AppStrings", typeof(iTerminal.Application.Hosting.ApplicationInfo).Assembly))]);
        Assert.IsTrue(localizer.SetLanguage("de"));
        using IDisposable language = iConsole.Localization.UiText.Scope(localizer);
        var file = Write("plain-de.txt", "x");

        var signed = await new SignatureService(Runner()).VerifyAsync(file);
        var missing = await new SignatureService(Runner()).VerifyAsync(file + ".gone");

        StringAssert.StartsWith(signed[0].Message, "Keine Signatur gefunden");
        Assert.AreEqual("Die Datei ist nicht vorhanden.", missing[0].Message);
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task VerifyAsync_NoSignatureAnywhere_SaysSoOnce()
    {
        var file = Write("plain.txt", "x");

        var verdicts = await new SignatureService(Runner()).VerifyAsync(file);

        Assert.AreEqual(1, verdicts.Count);
        Assert.AreEqual(SignatureStatus.NotSigned, verdicts[0].Status);
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task VerifyAsync_GpgNotInstalled_SaysThatInsteadOfBadSignature()
    {
        var file = Write("a.bin", "x");
        Write("a.bin.asc", "-----BEGIN PGP SIGNATURE-----\n");
        var runner = Runner().Answer("gpg", string.Empty, exitCode: -1, stderr: "not found");

        var verdicts = await new SignatureService(runner).VerifyAsync(file);

        var gpg = verdicts.Single(v => v.Method == SignatureMethod.Gpg);
        Assert.AreEqual(SignatureStatus.Unavailable, gpg.Status);
        StringAssert.Contains(gpg.Message, "not installed");
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task VerifyAsync_AMissingFile_IsUnavailable()
    {
        var verdicts = await new SignatureService(Runner()).VerifyAsync(Path.Combine(_root, "nope"));

        Assert.AreEqual(SignatureStatus.Unavailable, verdicts.Single().Status);
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task VerifyAsync_AnExplicitSignatureFile_IsUsedInsteadOfTheOnesBeside()
    {
        var file = Write("a.bin", "x");
        var elsewhere = Write("detached-somewhere", "-----BEGIN PGP SIGNATURE-----\n");
        var runner = Runner().Answer("gpg", "[GNUPG:] BADSIG AAAA Ada", exitCode: 1);

        var verdicts = await new SignatureService(runner).VerifyAsync(file, elsewhere);

        Assert.AreEqual(SignatureStatus.Invalid, verdicts.Single().Status);
        Assert.AreEqual(elsewhere, runner.Calls.Single(c => c.FileName == "gpg").Arguments[^2]);
    }
    #endregion

    #region gpg signing
    [TestMethod]
    [Timeout(15_000)]
    public async Task SignAsync_Gpg_WritesADetachedArmouredSignatureWithTheChosenKey()
    {
        var file = Write("a.bin", "x");
        var runner = new FakeProcessRunner().AnswerWith("gpg", () =>
        {
            File.WriteAllText(file + ".asc", "sig");
            return string.Empty;
        });

        var result = await new SignatureService(runner).SignAsync(file, SignatureMethod.Gpg, "ada@example.org");

        Assert.IsTrue(result.Success, result.Message);
        Assert.AreEqual(file + ".asc", result.SignaturePath);
        CollectionAssert.AreEqual(
            new[] { "--batch", "--yes", "--armor", "--detach-sign", "--local-user", "ada@example.org", "--output", file + ".asc", file },
            runner.Calls.Single().Arguments.ToArray());
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task SignAsync_Gpg_NeverOverwritesASignatureFile()
    {
        var file = Write("a.bin", "x");
        Write("a.bin.asc", "the publisher's");
        var runner = new FakeProcessRunner();

        var result = await new SignatureService(runner).SignAsync(file, SignatureMethod.Gpg);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(0, runner.Calls.Count);
        Assert.AreEqual("the publisher's", File.ReadAllText(file + ".asc"));
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task SignAsync_Gpg_AKeyIdThatLooksLikeAnOption_IsRefused()
    {
        var file = Write("a.bin", "x");
        var runner = new FakeProcessRunner();

        var result = await new SignatureService(runner).SignAsync(file, SignatureMethod.Gpg, "--homedir /tmp/evil");

        Assert.IsFalse(result.Success);
        Assert.AreEqual(0, runner.Calls.Count);
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task SignAsync_Gpg_AFailure_ReportsGpgsFirstLine()
    {
        var file = Write("a.bin", "x");
        var runner = new FakeProcessRunner().Answer("gpg", string.Empty, exitCode: 2, stderr: "gpg: no default secret key");

        var result = await new SignatureService(runner).SignAsync(file, SignatureMethod.Gpg);

        Assert.IsFalse(result.Success);
        Assert.AreEqual("gpg: no default secret key", result.Message);
    }
    #endregion

    #region Authenticode
    [TestMethod]
    [Timeout(15_000)]
    public void ParseAuthenticode_MapsPowerShellsStatuses()
    {
        Assert.AreEqual(SignatureStatus.Valid, SignatureParser.ParseAuthenticode("Valid\nCN=Acme\nSignature verified.").Status);
        Assert.AreEqual(SignatureStatus.NotSigned, SignatureParser.ParseAuthenticode("NotSigned\n\nnot signed").Status);
        Assert.AreEqual(SignatureStatus.Invalid, SignatureParser.ParseAuthenticode("HashMismatch\nCN=Acme\nchanged").Status);
        Assert.AreEqual(SignatureStatus.UnknownSigner, SignatureParser.ParseAuthenticode("NotTrusted\nCN=Acme\nroot not trusted").Status);
        Assert.AreEqual(SignatureStatus.Unavailable, SignatureParser.ParseAuthenticode("Surprise\n\n").Status);
        // A file type that cannot carry a signature at all (a .txt) comes back as an error with no signer.
        Assert.AreEqual(SignatureStatus.NotSigned, SignatureParser.ParseAuthenticode("UnknownError\n\nThe form specified for the subject is not one supported.").Status);
        Assert.AreEqual("CN=Acme", SignatureParser.ParseAuthenticode("Valid\nCN=Acme\nok").Signer);
    }

    [TestMethod]
    [Timeout(15_000)]
    public void ParseAuthenticode_AFailedScript_IsUnavailable()
    {
        Assert.AreEqual(SignatureStatus.Unavailable, SignatureParser.ParseAuthenticode(string.Empty, "boom").Status);
    }

    [TestMethod]
    [Timeout(15_000)]
    public void Literal_DoublesTheQuoteSoNothingInAFileNameCanEndIt()
    {
        Assert.AreEqual("'it''s''; Remove-Item *'", SignatureService.Literal("it's'; Remove-Item *"));
        Assert.AreEqual("'plain'", SignatureService.Literal("plain"));
    }

    [TestMethod]
    [Timeout(15_000)]
    public void ParseCertificates_ReadsThumbprintExpiryAndSubject_AndSkipsNoise()
    {
        var text = "0123456789ABCDEF0123456789ABCDEF01234567|2030-01-02T03:04:05.0000000Z|CN=Acme, O=Acme\nWARNING: something\nnot-a-thumbprint|2030-01-02T03:04:05Z|CN=X";

        var certificates = SignatureParser.ParseCertificates(text);

        Assert.AreEqual(1, certificates.Count);
        Assert.AreEqual("0123456789ABCDEF0123456789ABCDEF01234567", certificates[0].Thumbprint);
        Assert.AreEqual("CN=Acme, O=Acme", certificates[0].Subject);
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task SignAsync_Authenticode_RefusesAThumbprintThatIsNotHex()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Inconclusive("Authenticode signing is Windows-only");
        }

        var file = Write("a.exe", "x");
        var runner = new FakeProcessRunner();

        var result = await new SignatureService(runner).SignAsync(file, SignatureMethod.Authenticode, "'; calc; '");

        Assert.IsFalse(result.Success);
        Assert.AreEqual(0, runner.Calls.Count, "nothing typed reaches PowerShell unless it is a thumbprint");
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task SignAsync_Authenticode_PutsTheThumbprintAndThePathInAsLiterals()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Inconclusive("Authenticode signing is Windows-only");
        }

        var file = Write("it's.exe", "x");
        var runner = new FakeProcessRunner().Answer("pwsh", "Signature verified.");

        var result = await new SignatureService(runner).SignAsync(file, SignatureMethod.Authenticode, "0123456789abcdef0123456789abcdef01234567");

        Assert.IsTrue(result.Success, result.Message);
        var script = runner.Calls.Single().Arguments[^1];
        StringAssert.Contains(script, "'0123456789ABCDEF0123456789ABCDEF01234567'");
        StringAssert.Contains(script, "'" + file.Replace("'", "''") + "'");
    }
    #endregion

    #region Key file signatures
    private static (string Private, string Public) NewRsa()
    {
        using var rsa = RSA.Create(2048);
        return (rsa.ExportPkcs8PrivateKeyPem(), rsa.ExportSubjectPublicKeyInfoPem());
    }

    private static (string Private, string Public) NewEcdsa()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return (ecdsa.ExportPkcs8PrivateKeyPem(), ecdsa.ExportSubjectPublicKeyInfoPem());
    }

    private static (string Private, string Public) NewMlDsa()
    {
        using MLDsa key = MLDsa.GenerateKey(MLDsaAlgorithm.MLDsa65);
        return (key.ExportPkcs8PrivateKeyPem(), key.ExportSubjectPublicKeyInfoPem());
    }

    private const string MlDsa65Oid = "2.16.840.1.101.3.4.3.18";

    /// <summary>A PKCS#8 private key PEM with the given algorithm OID and a dummy key body: enough for the header and OID reading, and it is never imported.</summary>
    private static string Pkcs8Fixture(string algorithmOid)
    {
        AsnWriter writer = new(AsnEncodingRules.DER);
        using (writer.PushSequence())
        {
            writer.WriteInteger(0);
            using (writer.PushSequence())
            {
                writer.WriteObjectIdentifier(algorithmOid);
            }

            writer.WriteOctetString(new byte[] { 0, 0 });
        }

        return "-----BEGIN PRIVATE KEY-----\n" + Convert.ToBase64String(writer.Encode()) + "\n-----END PRIVATE KEY-----\n";
    }

    /// <summary>ML-DSA needs platform support. Where it is missing the test reports Inconclusive, so the run shows it and CI stays green.</summary>
    private static void RequireMlDsa()
    {
        if (!MLDsa.IsSupported)
        {
            Assert.Inconclusive("ML-DSA is not supported on this machine, so this test did not run.");
        }
    }

    [TestMethod]
    [Timeout(15_000)]
    [DataRow("rsa")]
    [DataRow("ecdsa")]
    [DataRow("mldsa")]
    public async Task SignAsync_Pem_ThenVerifyAsync_RoundTrips(string algorithm)
    {
        if (algorithm == "mldsa")
        {
            RequireMlDsa();
        }

        var (privateKey, publicKey) = algorithm switch
        {
            "rsa" => NewRsa(),
            "mldsa" => NewMlDsa(),
            _ => NewEcdsa(),
        };
        var file = Write("doc.txt", "hello");
        var privatePath = Write("private.pem", privateKey);
        var publicPath = Write("public.pem", publicKey);
        var service = new SignatureService(Runner());

        var signed = await service.SignAsync(file, SignatureMethod.Pem, keyPath: privatePath);
        var verdicts = await service.VerifyAsync(file, publicKeyPath: publicPath);

        Assert.IsTrue(signed.Success, signed.Message);
        Assert.AreEqual(file + ".sig", signed.SignaturePath);
        var verdict = verdicts.Single(v => v.Method == SignatureMethod.Pem);
        Assert.AreEqual(SignatureStatus.Valid, verdict.Status, verdict.Message);
        StringAssert.StartsWith(verdict.Signer, "SHA256:");
        StringAssert.Contains(verdict.Message, algorithm.ToUpperInvariant());
    }

    [TestMethod]
    [Timeout(15_000)]
    [DataRow("ecdsa")]
    [DataRow("mldsa")]
    public async Task VerifyAsync_Pem_AChangedFile_IsInvalid(string algorithm)
    {
        if (algorithm == "mldsa")
        {
            RequireMlDsa();
        }

        var (privateKey, publicKey) = algorithm == "mldsa" ? NewMlDsa() : NewEcdsa();
        var file = Write("doc.txt", "hello");
        var service = new SignatureService(Runner());
        await service.SignAsync(file, SignatureMethod.Pem, keyPath: Write("private.pem", privateKey));
        File.WriteAllText(file, "hello, tampered");

        var verdicts = await service.VerifyAsync(file, publicKeyPath: Write("public.pem", publicKey));

        Assert.AreEqual(SignatureStatus.Invalid, verdicts.Single(v => v.Method == SignatureMethod.Pem).Status);
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task VerifyAsync_Pem_AnotherKey_IsInvalid()
    {
        var (privateKey, _) = NewRsa();
        var (_, strangerPublic) = NewRsa();
        var file = Write("doc.txt", "hello");
        var service = new SignatureService(Runner());
        await service.SignAsync(file, SignatureMethod.Pem, keyPath: Write("private.pem", privateKey));

        var verdicts = await service.VerifyAsync(file, publicKeyPath: Write("stranger.pem", strangerPublic));

        Assert.AreEqual(SignatureStatus.Invalid, verdicts.Single(v => v.Method == SignatureMethod.Pem).Status);
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task VerifyAsync_Pem_WithoutAPublicKey_AsksForOne()
    {
        var (privateKey, _) = NewRsa();
        var file = Write("doc.txt", "hello");
        var service = new SignatureService(Runner());
        await service.SignAsync(file, SignatureMethod.Pem, keyPath: Write("private.pem", privateKey));

        var verdicts = await service.VerifyAsync(file);

        var verdict = verdicts.Single(v => v.Method == SignatureMethod.Pem);
        Assert.AreEqual(SignatureStatus.UnknownSigner, verdict.Status);
        StringAssert.Contains(verdict.Message, "public key");
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task SignAsync_Pem_NeverOverwritesASignature()
    {
        var (privateKey, _) = NewRsa();
        var file = Write("doc.txt", "hello");
        Write("doc.txt.sig", "keep me");

        var result = await new SignatureService(Runner()).SignAsync(file, SignatureMethod.Pem, keyPath: Write("private.pem", privateKey));

        Assert.IsFalse(result.Success);
        Assert.AreEqual("keep me", File.ReadAllText(file + ".sig"));
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task SignAsync_Pem_AnEncryptedKey_IsPointedAtGpg()
    {
        using var rsa = RSA.Create(2048);
        var encrypted = rsa.ExportEncryptedPkcs8PrivateKeyPem("pw", new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 1000));
        var file = Write("doc.txt", "hello");

        var result = await new SignatureService(Runner()).SignAsync(file, SignatureMethod.Pem, keyPath: Write("enc.pem", encrypted));

        Assert.IsFalse(result.Success);
        StringAssert.Contains(result.Message, "gpg");
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task SignAsync_Pem_NotAKey_FailsInWords()
    {
        var file = Write("doc.txt", "hello");

        var result = await new SignatureService(Runner()).SignAsync(file, SignatureMethod.Pem, keyPath: Write("junk.pem", "not a key"));

        Assert.IsFalse(result.Success);
        Assert.IsFalse(File.Exists(file + ".sig"));
    }
    #endregion
    #region ML-DSA
    [TestMethod]
    [Timeout(15_000)]
    [DataRow("2.16.840.1.101.3.4.3.17", "MlDsa")]
    [DataRow("2.16.840.1.101.3.4.3.18", "MlDsa")]
    [DataRow("2.16.840.1.101.3.4.3.19", "MlDsa")]
    [DataRow("1.2.840.10045.2.1", "Ec")]
    [DataRow("1.2.840.113549.1.1.1", "Rsa")]
    [DataRow("1.3.101.112", "Rsa")]
    public void DetectKeyKind_ReadsThePkcs8Algorithm(string oid, string expected) =>
        Assert.AreEqual(expected, SignatureService.DetectKeyKind(Pkcs8Fixture(oid)).ToString());

    [TestMethod]
    [Timeout(15_000)]
    public void DetectKeyKind_OtherHeadersAndDamagedBodies_AreRsa()
    {
        Assert.AreEqual(SignatureService.KeyKind.Ec, SignatureService.DetectKeyKind("-----BEGIN EC PRIVATE KEY-----\nAAAA\n-----END EC PRIVATE KEY-----\n"));
        Assert.AreEqual(SignatureService.KeyKind.Rsa, SignatureService.DetectKeyKind("-----BEGIN RSA PRIVATE KEY-----\nAAAA\n-----END RSA PRIVATE KEY-----\n"));
        Assert.AreEqual(SignatureService.KeyKind.Rsa, SignatureService.DetectKeyKind("-----BEGIN PRIVATE KEY-----\nAAAA\n-----END PRIVATE KEY-----\n"));
        Assert.AreEqual(SignatureService.KeyKind.Rsa, SignatureService.DetectKeyKind("-----BEGIN PRIVATE KEY-----\n!!!\n-----END PRIVATE KEY-----\n"));
    }

    [TestMethod]
    [Timeout(15_000)]
    public void SignMlDsa_WithoutSupport_ThrowsPlatformNotSupported() =>
        Assert.ThrowsExactly<PlatformNotSupportedException>(() =>
            SignatureService.SignMlDsa(Pkcs8Fixture(MlDsa65Oid), new byte[32], mlDsaSupported: false));

    [TestMethod]
    [Timeout(15_000)]
    public void VerifyMlDsa_WithoutSupport_ThrowsPlatformNotSupported() =>
        Assert.ThrowsExactly<PlatformNotSupportedException>(() =>
            SignatureService.VerifyMlDsa("-----BEGIN PUBLIC KEY-----\nAAAA\n-----END PUBLIC KEY-----\n", new byte[32], new byte[1], mlDsaSupported: false));

    [TestMethod]
    [Timeout(15_000)]
    public async Task VerifyCoreAsync_MlDsaWithoutSupport_IsUnavailable()
    {
        var file = Write("doc.txt", "hello");
        Write("doc.txt.sig", "iTerminal-signature-v1 mldsa " + Convert.ToBase64String(new byte[] { 1 }) + "\n");
        var publicPath = Write("public.pem", "-----BEGIN PUBLIC KEY-----\nAAAA\n-----END PUBLIC KEY-----\n");

        var verdicts = await new SignatureService(Runner()).VerifyCoreAsync(file, null, publicPath, mlDsaSupported: false, CancellationToken.None);

        var verdict = verdicts.Single(v => v.Method == SignatureMethod.Pem);
        Assert.AreEqual(SignatureStatus.Unavailable, verdict.Status, verdict.Message);
        StringAssert.Contains(verdict.Message, "not supported");
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task SignCoreAsync_MlDsaWithoutSupport_FailsAndWritesNothing()
    {
        var file = Write("doc.txt", "hello");
        var keyPath = Write("private.pem", Pkcs8Fixture(MlDsa65Oid));

        var result = await new SignatureService(Runner()).SignCoreAsync(file, SignatureMethod.Pem, null, keyPath, mlDsaSupported: false, CancellationToken.None);

        Assert.IsFalse(result.Success);
        StringAssert.Contains(result.Message, "not supported");
        Assert.IsFalse(File.Exists(file + ".sig"));
    }

    [TestMethod]
    [Timeout(15_000)]
    public async Task SignCoreAsync_RsaKeyWithoutMlDsaSupport_StillSigns()
    {
        var (privateKey, publicKey) = NewRsa();
        var file = Write("doc.txt", "hello");
        var service = new SignatureService(Runner());

        var signed = await service.SignCoreAsync(file, SignatureMethod.Pem, null, Write("private.pem", privateKey), mlDsaSupported: false, CancellationToken.None);
        var verdicts = await service.VerifyCoreAsync(file, null, Write("public.pem", publicKey), mlDsaSupported: false, CancellationToken.None);

        Assert.IsTrue(signed.Success, signed.Message);
        Assert.AreEqual(SignatureStatus.Valid, verdicts.Single(v => v.Method == SignatureMethod.Pem).Status);
    }

    [TestMethod]
    [Timeout(15_000)]
    public void SignAndVerifyMlDsa_WithSupport_RoundTrip()
    {
        RequireMlDsa();
        var (privateKey, publicKey) = NewMlDsa();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("hello"));

        byte[] signature = SignatureService.SignMlDsa(privateKey, hash, mlDsaSupported: true);
        var (valid, fingerprint) = SignatureService.VerifyMlDsa(publicKey, hash, signature, mlDsaSupported: true);

        Assert.IsTrue(valid);
        StringAssert.StartsWith(fingerprint, "SHA256:");
    }
    #endregion
}
