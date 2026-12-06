using iTerminal.Presentation.Model;
using iTerminal.Application.Services;
using iTerminal.Core.Model;
using iTerminal.Core.Services;

namespace iTerminal.Core.Test.Model;

[TestClass]
public class TerminalCompletionTest
{
    private sealed class FakeLister(Dictionary<string, DirectoryChild[]> folders) : IDirectoryLister
    {
        public IReadOnlyList<DirectoryChild> List(string folder, int max) =>
            folders.TryGetValue(folder, out DirectoryChild[]? children) ? children : [];
    }

    private static readonly string Sep = Path.DirectorySeparatorChar.ToString();

    [TestMethod]
    public void CurrentWord_FirstWord_StartsAtZero()
    {
        var (start, isFirst) = TerminalCompletion.CurrentWord("git sta");

        Assert.AreEqual(4, start);
        Assert.IsFalse(isFirst);
        (start, isFirst) = TerminalCompletion.CurrentWord("gi");
        Assert.AreEqual(0, start);
        Assert.IsTrue(isFirst);
    }

    [TestMethod]
    public void CurrentWord_AfterBlank_IsAnEmptyWord()
    {
        var (start, isFirst) = TerminalCompletion.CurrentWord("cd ");

        Assert.AreEqual(3, start);
        Assert.IsFalse(isFirst);
    }

    [TestMethod]
    public void CurrentWord_BlankInsideQuotes_DoesNotEndTheWord()
    {
        var (start, isFirst) = TerminalCompletion.CurrentWord("cd \"my dir/fi");

        Assert.AreEqual(3, start);
        Assert.IsFalse(isFirst);
        Assert.AreEqual("my dir/fi", TerminalCompletion.Unquote("\"my dir/fi"));
    }

    [TestMethod]
    public void CurrentWord_EmptyLine_IsFirstWordAtZero()
    {
        var (start, isFirst) = TerminalCompletion.CurrentWord(string.Empty);

        Assert.AreEqual(0, start);
        Assert.IsTrue(isFirst);
    }

    [TestMethod]
    public void CommonPrefix_SharedStart_IsReturned()
    {
        Assert.AreEqual("sr", TerminalCompletion.CommonPrefix(["src/", "srv/", "sr.txt"]));
        Assert.AreEqual(string.Empty, TerminalCompletion.CommonPrefix(["a", "b"]));
        Assert.AreEqual(string.Empty, TerminalCompletion.CommonPrefix([]));
    }

    [TestMethod]
    public void PathMatches_RelativeWord_ListsChildrenRelativeToTheFolder()
    {
        var folder = Path.Combine(Sep, "work") ;
        var lister = new FakeLister(new Dictionary<string, DirectoryChild[]>
        {
            [folder + Sep] = [new DirectoryChild("src", true), new DirectoryChild("readme.md", false), new DirectoryChild("other", false)],
        });

        var matches = TerminalCompletion.PathMatches("re", folder, lister);

        CollectionAssert.AreEqual(new[] { "readme.md" }, matches);
    }

    [TestMethod]
    public void PathMatches_FolderMatch_EndsWithSeparator()
    {
        var folder = Path.Combine(Sep, "work");
        var lister = new FakeLister(new Dictionary<string, DirectoryChild[]>
        {
            [folder + Sep] = [new DirectoryChild("src", true)],
        });

        var matches = TerminalCompletion.PathMatches("s", folder, lister);

        CollectionAssert.AreEqual(new[] { "src" + Sep }, matches);
        Assert.IsTrue(TerminalCompletion.IsFolderMatch(matches[0]));
    }

    [TestMethod]
    public void CommandNames_BuiltinsAreOffered()
    {
        var names = TerminalCompletion.CommandNames("s", []);

        CollectionAssert.Contains(names, "shell");
        CollectionAssert.Contains(names, "sandbox");
        CollectionAssert.DoesNotContain(names, "cd");
    }

    [TestMethod]
    public void CommandNames_ProgramsOnAPathFolder_AreOffered()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Inconclusive("The execute bit this test sets only exists on Linux and macOS.");
            return;
        }

        var directory = Directory.CreateTempSubdirectory("terminal-completion").FullName;
        try
        {
            var program = Path.Combine(directory, "zz-tool");
            File.WriteAllText(program, "#!/bin/sh\n");
            File.SetUnixFileMode(program, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var plain = Path.Combine(directory, "zz-data");
            File.WriteAllText(plain, "not a program");

            var names = TerminalCompletion.CommandNames("zz", [directory, Path.Combine(directory, "missing")]);

            CollectionAssert.AreEqual(new[] { "zz-tool" }, names);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
