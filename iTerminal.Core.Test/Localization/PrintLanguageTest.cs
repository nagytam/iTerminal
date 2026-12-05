using iTerminal.Presentation.Dialogs;
using iTerminal.Application.Services.Printing;
using System.Resources;
using iConsole.Localization;
using iTerminal.Core.Dialogs;

namespace iTerminal.Core.Test.Localization;

/// <summary>
/// The print dialog follows the chosen language, and its columns are fixed-width, so every translation of a column
/// header or a job state has to fit.
/// </summary>
[TestClass]
public class PrintLanguageTest
{
    private static readonly string[] Languages = ["en", "de", "fr", "es", "it", "hu"];

    /// <summary>The widest each column's text may be, as the queue list lays out its columns.</summary>
    private static readonly (string Key, int Width)[] ColumnWidths =
    [
        ("Print.Col.Id", 5), ("Print.Col.Owner", 10), ("Print.Col.State", 8),
        ("Print.State.Printing", 8), ("Print.State.Held", 8), ("Print.State.Error", 8), ("Print.State.Queued", 8),
        ("Print.File", 11), ("Print.Printer", 11), ("Print.Copies", 11),
    ];

    private static readonly string[] AllKeys =
    [
        "Menu.Print", "Menu.PrintItem", "DialogHint.PrintFile", "DialogHint.ChoosePrinter", "DialogHint.Copies", "DialogHint.ChooseJob",
        "DialogHint.HoldOrResumeJob", "DialogHint.CancelJobAsks", "DialogHint.RefreshQueue", "DialogHint.CancelJobYes", "DialogHint.KeepJob",
        "Print.Status.AskCancel", "Print.Status.NoFile", "Print.Status.NoPrinter", "Print.Status.Sending", "Print.NoFile", "Print.Col.Document",
        "Print.QueueEmpty", "Print.Reading", "Print.NoPrinters", "Print.Default", "Print.Hint.Confirm", "Print.Hint.List",
        .. ColumnWidths.Select(c => c.Key),
    ];

    private IDisposable? _language;

    [TestCleanup]
    public void Reset() => _language?.Dispose();

    private static Localizer LocalizerFor(string code)
    {
        Localizer localizer = new(
        [
            new ResourceLocalizationSource(new ResourceManager("iConsole.Localization.Resources.Strings", typeof(Localizer).Assembly)),
            new ResourceLocalizationSource(new ResourceManager("iTerminal.Application.Localization.Resources.AppStrings", typeof(iTerminal.Application.Hosting.ApplicationInfo).Assembly)),
        ]);
        Assert.IsTrue(localizer.SetLanguage(code), code);
        return localizer;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void EveryKey_IsTranslatedInEveryLanguage()
    {
        foreach (var code in Languages)
        {
            var localizer = LocalizerFor(code);
            foreach (var key in AllKeys.Distinct())
            {
                Assert.IsTrue(localizer.TryGet(key, out _), $"{key} is missing in {code}");
            }
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheColumnsAndLabels_FitTheirWidth_InEveryLanguage()
    {
        foreach (var code in Languages)
        {
            var localizer = LocalizerFor(code);
            foreach (var (key, width) in ColumnWidths)
            {
                var text = localizer.Get(key)!;
                Assert.IsTrue(text.Length <= width, $"{key} in {code} is '{text}' ({text.Length} > {width})");
            }
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheDialogSpeaksTheChosenLanguage()
    {
        _language?.Dispose();
        _language = UiText.Scope(LocalizerFor("de"));

        Assert.AreEqual("Pausiert", PrintDialog.StateLabel(PrintJobState.Held));
        Assert.AreEqual("Wartend", PrintDialog.StateLabel(PrintJobState.Queued));

        _language?.Dispose();
        _language = UiText.Scope(LocalizerFor("en"));

        Assert.AreEqual("Held", PrintDialog.StateLabel(PrintJobState.Held));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheMessagesWithPlaceholders_KeepThem_InEveryLanguage()
    {
        foreach (var code in Languages)
        {
            var localizer = LocalizerFor(code);
            StringAssert.Contains(localizer.Get("Print.Status.AskCancel")!, "{0}", code);
            StringAssert.Contains(localizer.Get("Print.Status.AskCancel")!, "{1}", code);
            StringAssert.Contains(localizer.Get("Print.Status.Sending")!, "{0}", code);
            StringAssert.Contains(localizer.Get("Print.Status.Sending")!, "{1}", code);
        }
    }
}
