using iTerminal.Presentation.Dialogs;
using System.Text.RegularExpressions;
using iConsole.Localization;
using iTerminal.Core.Dialogs;

namespace iTerminal.Core.Test.Commands;

/// <summary>The validation and info messages of the rename, delete, mark, link, file association, labels, format, properties and metadata dialogs follow the chosen language.</summary>
[TestClass]
public class ValidationMessagesLanguageTest
{
    private static readonly string[] Keys = ["Msg.NoPanelDelete","Msg.TypeNewName","Msg.ReadingLink","Msg.SymlinkFolder","Msg.SymlinkFile","Msg.HardLinkNames","Msg.TypeCommand","Msg.SayWhichFiles","Msg.BlankTagsRemove","Msg.Saving","Msg.Drive","Msg.DriveErased","Msg.Formatting","Msg.OneTagAtATime","Msg.TypePattern","Msg.NoPanelMark","Msg.ErrorPrefix","Msg.ErrorDate","Msg.ErrorMode","Msg.TextOnlyJpegPng"];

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
                if (!(language.Code == "es" && key == "Msg.ErrorPrefix"))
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
        Assert.AreEqual("Drive C:", string.Format(UiText.Get("Msg.Drive", "Drive {0}"), "C:"));

        Speak("de");
        Assert.AreEqual("Laufwerk C:", string.Format(UiText.Get("Msg.Drive", "Drive {0}"), "C:"));
    }
}
