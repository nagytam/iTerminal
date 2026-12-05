using iTerminal.Presentation.Dialogs;
using System.Text.RegularExpressions;
using iConsole.Localization;
using iTerminal.Core.Dialogs;

namespace iTerminal.Core.Test.Commands;

/// <summary>The git, stock, document, viewer, tag and workspace messages and titles follow the chosen language.</summary>
[TestClass]
public class DialogMessagesLanguageTest
{
    private static readonly string[] Keys = ["Msg.DeleteItems","Msg.CachedTextUnreadable","Msg.NotGitRepo","Msg.CommitCancelled","Msg.NothingToStash","Msg.NothingToAmend","Msg.UpdatingQuotes","Msg.AddingSymbol","Msg.AddedSymbol","Msg.CurrentTimeZone","Dialog.TagsTitle","Dialog.ImageTitle","Dialog.VideoTitle","Dialog.ImageTextTitle","Msg.WorkspaceName","Msg.WorkspaceBackExcept"];

    private IDisposable? _language;

    [TestCleanup]
    public void Reset() => _language?.Dispose();

    private Localizer Speak(string code)
    {
        Localizer localizer = new([new ResourceLocalizationSource(new System.Resources.ResourceManager("iTerminal.Application.Localization.Resources.AppStrings", typeof(iTerminal.Application.Hosting.ApplicationInfo).Assembly))]);
        Assert.IsTrue(localizer.SetLanguage(code));
        _language?.Dispose();
        _language = UiText.Scope(localizer);
        return localizer;
    }

    /// <summary>The words "Tags", "Image" and "Video" are spelled the same in some languages.</summary>
    private static bool SameWordInThatLanguage(string code, string key) =>
        (key == "Dialog.TagsTitle" && code is "de" or "fr") ||
        (key == "Dialog.ImageTitle" && code == "fr") ||
        (key == "Dialog.VideoTitle" && code is "de" or "it");

    private static string[] Placeholders(string text) =>
        [.. Regex.Matches(text, @"\{(\d+)\}").Select(m => m.Groups[1].Value).Distinct().Order()];

    [Timeout(60_000)]
    [TestMethod]
    public void EveryLanguage_TranslatesEveryMessage_AndKeepsItsPlaceholders()
    {
        Localizer english = Speak("en");
        foreach (LanguageInfo language in Localizer.SupportedLanguages.Where(l => l.Code != "en"))
        {
            Localizer localizer = Speak(language.Code);
            foreach (string key in Keys)
            {
                Assert.IsTrue(localizer.TryGet(key, out string text), language.Code + " " + key);
                Assert.IsTrue(english.TryGet(key, out string englishText), key);
                if (!SameWordInThatLanguage(language.Code, key))
                {
                    Assert.AreNotEqual(englishText, text, language.Code + " " + key);
                }

                CollectionAssert.AreEquivalent(Placeholders(englishText), Placeholders(text), language.Code + " " + key);
            }
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheFormattedMessages_FillTheirPlaceholders_InEveryLanguage()
    {
        _language?.Dispose();
        _language = UiText.Scope(null);
        Assert.AreEqual("Delete 3 items", string.Format(UiText.Get("Msg.DeleteItems", "Delete {0} items"), 3));

        Speak("de");
        Assert.AreEqual("3 Elemente löschen", string.Format(UiText.Get("Msg.DeleteItems", "Delete {0} items"), 3));
    }
}
