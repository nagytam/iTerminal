using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Test.Services;

[TestClass]
public class CargoManifestTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void ReadsThePackageNameTheBinaryTargetsAndTheLibrary()
    {
        CargoManifest manifest = CargoManifest.Parse("""
            [package]
            name = "my-app"   # the crate
            version = "0.1.0"

            [dependencies]
            serde = { version = "1", features = ["derive"] }

            [[bin]]
            name = "first"
            path = "src/a.rs"

            [[bin]]
            name = "second"

            [lib]
            name = "shared"
            """);

        Assert.AreEqual("my-app", manifest.PackageName);
        CollectionAssert.AreEqual(new[] { "first", "second" }, manifest.BinaryNames.ToArray());
        Assert.IsTrue(manifest.HasBinaryTarget);
        Assert.IsTrue(manifest.HasLibraryTarget);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ANameUnderAnotherTableIsNotThePackageName()
    {
        CargoManifest manifest = CargoManifest.Parse("[dependencies]\nname = \"not-it\"\n\n[package]\nname = 'real'\n");

        Assert.AreEqual("real", manifest.PackageName, "single quotes are read too");
        Assert.IsFalse(manifest.HasBinaryTarget);
        Assert.IsFalse(manifest.HasLibraryTarget);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AVirtualWorkspaceHasNoPackage()
    {
        CargoManifest manifest = CargoManifest.Parse("[workspace]\nmembers = [\"a\", \"b\"]\n");

        Assert.IsNull(manifest.PackageName);
    }
}
