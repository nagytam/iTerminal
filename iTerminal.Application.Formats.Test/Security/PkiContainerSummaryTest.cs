using iTerminal.Application.Formats.Security;

namespace iTerminal.Application.Formats.Test.Security;

/// <summary>
/// The CRL, PKCS #10, PKCS #7 and PKCS #12 summaries, checked on the examples in Test/FileTypes. The PKCS #12 example
/// carries certificates only; the summary must not open it or ask for a password.
/// </summary>
[TestClass]
public class PkiContainerSummaryTest
{
    private static byte[] Sample(string name) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "FileTypes", name));

    [TestMethod]
    public void CrlExample_ListsTheRevokedSerialAndItsReason()
    {
        var lines = PkiContainerSummary.Summarize("example.crl", Sample("example.crl"));

        CollectionAssert.Contains(lines.ToList(), "Version: v2");
        CollectionAssert.Contains(lines.ToList(), "Revoked certificates: 1");
        Assert.IsTrue(lines.Any(line => line.StartsWith("  serial 1000, ", StringComparison.Ordinal) && line.EndsWith("reason keyCompromise", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void CsrExample_ReadsTheSubjectKeyAndAlternativeNames()
    {
        var lines = PkiContainerSummary.Summarize("example.csr", Sample("example.csr"));

        CollectionAssert.Contains(lines.ToList(), "Subject: C=HU, O=iTerminal, CN=example.test");
        CollectionAssert.Contains(lines.ToList(), "Public key: EC public key, P-256 (prime256v1)");
        CollectionAssert.Contains(lines.ToList(), "Subject alternative names: DNS:example.test, DNS:www.example.test, IP:192.0.2.10");
    }

    [TestMethod]
    public void Pkcs7SignedExample_CountsTheCertificatesAndTheSigner()
    {
        var lines = PkiContainerSummary.Summarize("example.p7s", Sample("example.p7s"));

        CollectionAssert.Contains(lines.ToList(), "Content type: signedData (signed)");
        CollectionAssert.Contains(lines.ToList(), "Certificates: 2");
        CollectionAssert.Contains(lines.ToList(), "Signers: 1");
    }

    [TestMethod]
    public void Pkcs12Example_OpensNothingAndHasNoPlainBags()
    {
        var lines = PkiContainerSummary.Summarize("example.p12", Sample("example.p12"));

        CollectionAssert.Contains(lines.ToList(), "Password: not requested; the archive is not opened");
        CollectionAssert.Contains(lines.ToList(), "Safe contents: 0 plain, 0 encrypted (their contents are not opened)");
    }

    [TestMethod]
    public void NonPkiBytes_Throw()
    {
        Assert.ThrowsExactly<FormatException>(() =>
            PkiContainerSummary.Summarize("example.crl", "not a revocation list"u8.ToArray()));
    }
}
