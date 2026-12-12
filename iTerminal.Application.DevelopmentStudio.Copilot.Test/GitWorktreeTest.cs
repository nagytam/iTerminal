using iTerminal.Application.DevelopmentStudio.Copilot.Worktrees;

namespace iTerminal.Application.DevelopmentStudio.Copilot.Test;

[TestClass]
public class GitWorktreeTest
{
    [TestMethod]
    public void ThePorcelainListIsReadBlockByBlock()
    {
        string[] lines =
        [
            "worktree C:/src/Repo",
            "HEAD 1111111111111111111111111111111111111111",
            "branch refs/heads/main",
            "",
            "worktree C:/src/Repo.worktrees/chat-1",
            "HEAD 2222222222222222222222222222222222222222",
            "branch refs/heads/copilot/chat-1",
            "locked",
            "",
            "worktree C:/src/Repo.worktrees/detached",
            "HEAD 3333333333333333333333333333333333333333",
            "detached",
            "prunable gitdir file points to non-existent location",
        ];

        var worktrees = GitWorktreeParser.Parse(lines);

        Assert.AreEqual(3, worktrees.Count);
        Assert.AreEqual("main", worktrees[0].Branch);
        Assert.AreEqual("copilot/chat-1", worktrees[1].Branch);
        Assert.IsTrue(worktrees[1].IsLocked);
        Assert.IsTrue(worktrees[2].IsDetached);
        Assert.IsNull(worktrees[2].Branch);
        Assert.IsTrue(worktrees[2].IsPrunable);
    }

    [TestMethod]
    public void AWorktreeFolderIsASiblingOfTheRepositoryWithWorktreesAdded()
    {
        string root = Path.Combine(Path.GetTempPath(), "Repo");

        string folder = GitWorktreeService.WorktreeFolderFor(root + Path.DirectorySeparatorChar, "chat-x");

        Assert.AreEqual(Path.Combine(Path.GetTempPath(), "Repo.worktrees", "chat-x"), folder);
    }
}
