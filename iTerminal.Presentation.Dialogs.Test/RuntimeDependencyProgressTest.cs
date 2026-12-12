using iTerminal.Presentation.Dialogs;

namespace iTerminal.Core.Test.Dialogs;

/// <summary>The runtime dependency dialog's bar, read from the install's output: download lines, Playwright and package managers.</summary>
[TestClass]
public class RuntimeDependencyProgressTest
{
    [TestMethod]
    public void Parse_ReadsAnEnglishDownload()
    {
        var progress = RuntimeDependencyProgress.Parse(["Downloading playwright.zip: 3.0 of 12.0 MB"]);

        Assert.AreEqual(0.25, progress!.Value.Fraction, 1e-9);
        Assert.AreEqual("3.0 / 12.0 MB", progress.Value.Label);
        Assert.AreEqual("Downloading playwright.zip", progress.Value.Stage);
    }

    [TestMethod]
    public void Parse_ReadsALocalizedDownloadByItsSizes()
    {
        // The Hungarian strings have no "Downloading" and no "of", and use a decimal comma.
        var progress = RuntimeDependencyProgress.Parse(["playwright.zip letöltése: 3,0 / 12,0 MB"]);

        Assert.AreEqual(0.25, progress!.Value.Fraction, 1e-9);
        Assert.AreEqual("playwright.zip letöltése", progress.Value.Stage);
    }

    [TestMethod]
    public void Parse_ReadsThePercentageOfAPlaywrightRedraw()
    {
        // Playwright's bar: the size, the bar in brackets, the percentage and the time left.
        var progress = RuntimeDependencyProgress.Parse(["150 MB [==========          ] 50% 12s"]);

        Assert.AreEqual(0.5, progress!.Value.Fraction, 1e-9);
        Assert.AreEqual("150 MB 12s", progress.Value.Label);
    }

    [TestMethod]
    public void Parse_ReadsAPackageManagerSizeLine()
    {
        var progress = RuntimeDependencyProgress.Parse(["  ━━━━━━━━  12.0 MB / 48.0 MB"]);

        Assert.AreEqual(0.25, progress!.Value.Fraction, 1e-9);
    }

    [TestMethod]
    public void Parse_NewestLineWins()
    {
        var progress = RuntimeDependencyProgress.Parse(["Downloading a.zip: 1.0 of 10.0 MB", "Downloading a.zip: 9.0 of 10.0 MB"]);

        Assert.AreEqual(0.9, progress!.Value.Fraction, 1e-9);
    }

    [TestMethod]
    public void Parse_IsCompleteOnceTheChecksumLineIsThere_InAnyLanguage()
    {
        var english = RuntimeDependencyProgress.Parse(["Downloaded ffmpeg.zip (10.0 MB, checksum verified)"]);
        var hungarian = RuntimeDependencyProgress.Parse(["ffmpeg.zip letöltve (10,0 MB, ellenőrzőösszeg rendben)"]);

        Assert.AreEqual(1.0, english!.Value.Fraction);
        Assert.AreEqual("Downloaded ffmpeg.zip", english.Value.Stage);
        Assert.AreEqual(1.0, hungarian!.Value.Fraction);
    }

    [TestMethod]
    public void Parse_HasNoBarForUnknownSizeOrNothingYet()
    {
        Assert.IsNull(RuntimeDependencyProgress.Parse([]));
        Assert.IsNull(RuntimeDependencyProgress.Parse(["Downloading a.zip: 3.0 MB"]));
        Assert.IsNull(RuntimeDependencyProgress.Parse(["Downloading a.zip: 3.0 of 0.0 MB"]));
        Assert.IsNull(RuntimeDependencyProgress.Parse(["Unpacking Ollama 0.5.1"]));
        Assert.IsNull(RuntimeDependencyProgress.Parse(["Get:1 http://deb.example.invalid stable/main amd64 git [1,234 kB]"]));
    }

    [TestMethod]
    public void Parse_IgnoresProgressOfAnEarlierDependency()
    {
        // The service opens each dependency with "<name>: installing <version>"; a bar from before it is stale.
        var progress = RuntimeDependencyProgress.Parse(["Downloading a.zip: 9.0 of 10.0 MB", "Ollama: installing 0.5.1", "Unpacking Ollama 0.5.1"]);

        Assert.IsNull(progress);
    }

    [TestMethod]
    public void Parse_HasNoBarAfterAFailure()
    {
        Assert.IsNull(RuntimeDependencyProgress.Parse(["Downloading a.zip: 3.0 of 10.0 MB", "Playwright could not be installed: no space"]));
    }
}
