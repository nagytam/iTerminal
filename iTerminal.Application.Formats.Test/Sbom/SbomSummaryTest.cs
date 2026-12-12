using iTerminal.Application.Formats.Sbom;

namespace iTerminal.Application.Formats.Test.Sbom;

/// <summary>The CycloneDX, SPDX JSON and SPDX tag-value summaries, checked on the examples in Test/FileTypes.</summary>
[TestClass]
public class SbomSummaryTest
{
    private static string Sample(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "FileTypes", name));

    [TestMethod]
    public void CycloneDxExample_ListsTheComponentsAndTheirLicences()
    {
        var lines = SbomSummary.Summarize(Sample("example.cdx.json"));

        CollectionAssert.Contains(lines.ToList(), "Format: CycloneDX 1.5");
        CollectionAssert.Contains(lines.ToList(), "Components: 4");
        Assert.IsTrue(lines.Any(line => line.Contains("left-pad 1.3.0 (library), licence MIT, pkg:npm/left-pad@1.3.0", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void SpdxJsonExample_CountsThePackagesAndKeepsNoAssertedLicence()
    {
        var lines = SbomSummary.Summarize(Sample("example.spdx.json"));

        CollectionAssert.Contains(lines.ToList(), "Format: SPDX SPDX-2.3");
        CollectionAssert.Contains(lines.ToList(), "Packages: 3");
        Assert.IsTrue(lines.Any(line => line.Contains("unknown-helper, licence NOASSERTION", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void SpdxTagValueExample_IsRecognized()
    {
        var lines = SbomSummary.Summarize(Sample("example.spdx"));

        CollectionAssert.Contains(lines.ToList(), "Format: SPDX SPDX-2.3 (tag-value)");
        CollectionAssert.Contains(lines.ToList(), "Packages: 2");
    }

    [TestMethod]
    public void PlainText_Throws()
    {
        Assert.ThrowsExactly<FormatException>(() => SbomSummary.Summarize("just some words"));
    }
}
