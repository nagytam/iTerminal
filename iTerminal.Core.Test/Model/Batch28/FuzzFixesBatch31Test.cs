using iTerminal.Presentation.Controls.Terminals;
using iTerminal.Infrastructure.Services.Remote;
using iTerminal.Infrastructure.Services.Documents;
using iTerminal.Application.Services.UserMenu;
using iTerminal.Core.Controls.Terminals;

namespace iTerminal.Core.Test.Model.Batch28;

/// <summary>Services that threw for an empty reply, a null text or an absurd width (found by fuzzing).</summary>
[TestClass]
public class FuzzFixesBatch31Test
{
    [Timeout(60_000)]
    [TestMethod]
    public void DocumentSearchIndex_BuildSnippet_WithNullsOrANegativeRadius_DoesNotThrow()
    {
        Assert.AreEqual(string.Empty, DocumentSearchIndex.BuildSnippet(null, "x"));
        Assert.AreEqual("hello", DocumentSearchIndex.BuildSnippet("hello", null));
        Assert.IsTrue(DocumentSearchIndex.BuildSnippet("some text here", "text", -5).Contains("text"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void PromptLine_Format_ToAnAbsurdWidth_IsCapped()
    {
        Assert.IsTrue(PromptLine.Format("$ ", "ls", int.MaxValue).Length <= 100_000);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void UserMenuMacros_Quote_OfNull_IsAnEmptyWord()
    {
        Assert.IsTrue(UserMenuMacros.Quote(null).Length == 2);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void RemoteShellLaunch_QuotePowerShell_OfNull_IsAnEmptyWord()
    {
        Assert.AreEqual("''", RemoteShellLaunch.QuotePowerShell(null));
    }
}
