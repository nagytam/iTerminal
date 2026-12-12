using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iTerminal.Application.Formats.Markdown;
using iConsole.Helper;
using iConsole.Services;
using iConsole.Test.Core;
using iTerminal.Presentation.Dialogs.Viewers;

namespace iTerminal.Presentation.Dialogs.Test.Viewers;

[TestClass]
public class MarkdownSyntaxHighlightingTest
{
    private readonly TestThemeService _theme = new();

    private MarkdownViewerControl Viewer(string markdown, ISyntaxHighlightingService? service = null)
    {
        var viewer = new MarkdownViewerControl(_theme) { Position = new Position(0, 0), ViewSize = new Size(30, 8) };
        if (service is not null)
        {
            viewer.Highlighting = service;
        }

        viewer.SetDocument(markdown, new MarkdownParser().Parse(markdown));
        return viewer;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MarkdownViewer_ColoursACodeFenceByItsLanguage()
    {
        MarkdownViewerControl viewer = Viewer("```csharp\nreturn \"s\" + 1;\n```");
        var screen = new ScreenBuffer(30, 8);

        viewer.Draw(screen);
        viewer.Draw(screen);

        Assert.AreEqual(Color.Cyan, screen.ForegroundAt(0, 0));
        Assert.AreEqual(Color.Green, screen.ForegroundAt(7, 0));
        Assert.AreEqual(Color.Magenta, screen.ForegroundAt(13, 0));
        Assert.AreEqual(' ', screen.CharAt(29, 0));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MarkdownViewer_LeavesAFenceWithoutALanguageInTheCodeColour()
    {
        var scheme = new ColorScheme();
        MarkdownViewerControl viewer = Viewer("```\nreturn 1\n```");
        var screen = new ScreenBuffer(30, 8);

        viewer.Draw(screen);

        Assert.AreEqual(_theme.CurrentColorScheme.DisabledSelectedForeground, screen.ForegroundAt(0, 0));
        Assert.IsNotNull(scheme);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MarkdownViewer_FollowsABlockCommentAcrossCodeLines()
    {
        MarkdownViewerControl viewer = Viewer("```c\n/* start\nreturn\nend */ return\n```");
        var screen = new ScreenBuffer(30, 8);

        viewer.Draw(screen);

        Assert.AreEqual(Color.Gray, screen.ForegroundAt(0, 1), "'return' inside the comment stays a comment");
        Assert.AreEqual(Color.Gray, screen.ForegroundAt(0, 2));
        Assert.AreEqual(Color.Cyan, screen.ForegroundAt(7, 2), "'return' after the comment ends is a keyword");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MarkdownViewer_UsesALanguageRegisteredWithTheService()
    {
        var service = new SyntaxHighlightingService();
        service.Register(new SyntaxLanguage("Zig", ["pub"], ["//"]), aliases: ["zig"]);
        MarkdownViewerControl viewer = Viewer("```zig\npub x\n```", service);
        var screen = new ScreenBuffer(30, 8);

        viewer.Draw(screen);

        Assert.AreEqual(Color.Cyan, screen.ForegroundAt(0, 0));
    }
}
