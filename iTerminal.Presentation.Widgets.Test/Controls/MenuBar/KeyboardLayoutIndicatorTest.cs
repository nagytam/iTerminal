using iConsole.Data;
using iTerminal.Application.Services;
using iTerminal.Presentation.Widgets.Controls.MenuBar;
using iTerminal.Presentation.Widgets.Services.KeyboardLayout;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Presentation.Widgets.Test.Controls.MenuBar;

[TestClass]
public class KeyboardLayoutIndicatorTest
{
    private static readonly KeyboardLayout English = new(0x04090409, "EN-US");
    private static readonly KeyboardLayout Hungarian = new(0x0000040E, "HU-HU");

    /// <summary>Stands in for user32: the layouts, the one the focused window types with, and the switches asked for.</summary>
    private sealed class FakeKeyboardLayouts(params KeyboardLayout[] installed) : IKeyboardLayoutService
    {
        public bool IsSupported { get; set; } = true;
        public KeyboardLayout? ActiveLayout { get; set; }
        public List<KeyboardLayout> Activated { get; } = [];

        public KeyboardLayout? Active() => ActiveLayout;

        public IReadOnlyList<KeyboardLayout> Installed() => installed;

        public bool Activate(KeyboardLayout layout)
        {
            Activated.Add(layout);
            return true;
        }
    }

    private static KeyboardLayoutIndicator Create(FakeKeyboardLayouts keyboardLayouts)
    {
        var indicator = new KeyboardLayoutIndicator(keyboardLayouts, TestTheme())
        {
            ViewSize = new Size(KeyboardLayoutIndicator.Width, 1),
        };
        return indicator;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ShowsTheLayoutTheFocusedWindowTypesWithInBrackets()
    {
        var indicator = Create(new FakeKeyboardLayouts(English, Hungarian) { ActiveLayout = English });

        var text = indicator.Describe(KeyboardLayoutIndicator.Width);

        Assert.AreEqual(KeyboardLayoutIndicator.Width, text.Length);
        StringAssert.StartsWith(text, "[EN-US]");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void WithoutAReadableLayoutItShowsAPlaceholder()
    {
        var indicator = Create(new FakeKeyboardLayouts(English));

        StringAssert.StartsWith(indicator.Describe(KeyboardLayoutIndicator.Width), "[----]");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ANarrowSlotKeepsTheWidthItIsGiven()
    {
        var indicator = Create(new FakeKeyboardLayouts(English) { ActiveLayout = English });

        Assert.AreEqual(4, indicator.Describe(4).Length);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheNextLayoutFollowsTheActiveOne()
    {
        var installed = new[] { English, Hungarian };

        Assert.AreEqual(1, KeyboardLayoutIndicator.NextIndex(installed, English));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheLastLayoutWrapsRoundToTheFirst()
    {
        var installed = new[] { English, Hungarian };

        Assert.AreEqual(0, KeyboardLayoutIndicator.NextIndex(installed, Hungarian));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void WithoutAnActiveLayoutTheFirstIsTaken()
    {
        var installed = new[] { English, Hungarian };

        Assert.AreEqual(0, KeyboardLayoutIndicator.NextIndex(installed, null));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ALeftClickSwitchesToTheNextLayout()
    {
        var keyboardLayouts = new FakeKeyboardLayouts(English, Hungarian) { ActiveLayout = English };
        var indicator = Create(keyboardLayouts);

        indicator.HandleMouseEventAsync(new MouseEvent { Position = new Position(2, 0), LeftClicked = true }).GetAwaiter().GetResult();

        CollectionAssert.AreEqual(new[] { Hungarian }, keyboardLayouts.Activated);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AClickOutsideTheLabelSwitchesNothing()
    {
        var keyboardLayouts = new FakeKeyboardLayouts(English, Hungarian) { ActiveLayout = English };
        var indicator = Create(keyboardLayouts);

        indicator.HandleMouseEventAsync(new MouseEvent { Position = new Position(40, 0), LeftClicked = true }).GetAwaiter().GetResult();

        Assert.AreEqual(0, keyboardLayouts.Activated.Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheLanguageOfALayoutHandleIsItsLowWord()
    {
        Assert.AreEqual("EN-US", KeyboardLayoutService.Describe(0x04090409).Name);
        Assert.AreEqual("HU-HU", KeyboardLayoutService.LanguageName(0x040E));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheIndicatorIsOnByDefaultWhereLayoutsCanBeRead()
    {
        var indicator = new KeyboardLayoutMenuBarIndicator(new FakeKeyboardLayouts(English), NullSettingsService.Instance, TestTheme());

        Assert.IsTrue(indicator.IsEnabled);
        Assert.AreEqual(KeyboardLayoutIndicator.Width, indicator.Parts.Single().Width);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheIndicatorIsOffWhereLayoutsCannotBeRead()
    {
        var indicator = new KeyboardLayoutMenuBarIndicator(new FakeKeyboardLayouts(English) { IsSupported = false }, NullSettingsService.Instance, TestTheme());

        Assert.IsFalse(indicator.IsEnabled);
    }
}
