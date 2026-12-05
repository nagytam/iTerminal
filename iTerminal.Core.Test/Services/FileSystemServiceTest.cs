using iTerminal.Infrastructure.Services;
using iConsole.Data;
using iTerminal.Core.Services;

namespace iTerminal.Core.Test.Services;

[TestClass]
public class FileSystemServiceTest
{
    private string CreateTempFile(string content = "hello")
    {
        var f = Path.GetTempFileName();
        File.WriteAllText(f, content);
        return f;
    }

    private string CreateTempFolder()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void IsReadOnly_ReturnsFalse()
    {
        var svc = new FileSystemService();
        Assert.IsFalse(svc.IsReadOnly);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ReadFileAsync_ReturnsContent()
    {
        var svc = new FileSystemService();
        var f = CreateTempFile("test data");
        try
        {
            var result = await svc.ReadFileAsync(new Url(f));
            Assert.IsNotNull(result);
            Assert.IsNotNull(result.Content);
            Assert.IsTrue(result.Content.Length > 0);
        }
        finally { File.Delete(f); }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task WriteFileAsync_WritesContent()
    {
        var svc = new FileSystemService();
        var f = Path.GetTempFileName();
        try
        {
            var data = new byte[] { 1, 2, 3 };
            await svc.WriteFileAsync(new Url(f), new MemoryStream(data));
            var written = File.ReadAllBytes(f);
            CollectionAssert.AreEqual(data, written);
        }
        finally { File.Delete(f); }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DeleteFile_ReturnsTrueWhenExists()
    {
        var svc = new FileSystemService();
        var f = CreateTempFile();
        var result = svc.DeleteFile(new Url(f), false);
        Assert.IsTrue(result);
        Assert.IsFalse(File.Exists(f));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DeleteFile_ReturnsFalseWhenNotExists()
    {
        var svc = new FileSystemService();
        var result = svc.DeleteFile(new Url(@"c:\nonexistent_xyz123.txt"), false);
        Assert.IsFalse(result);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DeleteFolder_ReturnsTrueWhenExists()
    {
        var svc = new FileSystemService();
        var dir = CreateTempFolder();
        var result = svc.DeleteFolder(new Url(dir), true, false);
        Assert.IsTrue(result);
        Assert.IsFalse(Directory.Exists(dir));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DeleteFolder_ReturnsFalseWhenNotExists()
    {
        var svc = new FileSystemService();
        var result = svc.DeleteFolder(new Url(@"c:\nonexistent_folder_xyz123"), true, false);
        Assert.IsFalse(result);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DeleteFolder_NonEmptyWithoutRecursive_ThrowsInsteadOfSwallowing()
    {
        var svc = new FileSystemService();
        var dir = CreateTempFolder();
        File.WriteAllText(Path.Combine(dir, "child.txt"), "x");
        try
        {
            try
            {
                svc.DeleteFolder(new Url(dir), false, false);
                Assert.Fail("Expected IOException");
            }
            catch (IOException)
            {
                // Expected: a real error must propagate, not be swallowed into 'false'.
            }
            Assert.IsTrue(Directory.Exists(dir));
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DeleteFile_MoveToRecycleBin_RemovesFromOriginalLocation()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Inconclusive("Recycle bin behavior is Windows-specific.");
            return;
        }

        var svc = new FileSystemService();
        var f = CreateTempFile();
        var result = svc.DeleteFile(new Url(f), true);
        Assert.IsTrue(result);
        Assert.IsFalse(File.Exists(f));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ExistsFile_ReturnsTrueWhenExists()
    {
        var svc = new FileSystemService();
        var f = CreateTempFile();
        try
        {
            Assert.IsTrue(svc.ExistsFile(new Url(f)));
        }
        finally { File.Delete(f); }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ExistsFile_ReturnsFalseWhenNotExists()
    {
        var svc = new FileSystemService();
        Assert.IsFalse(svc.ExistsFile(new Url(@"c:\definitely_not_there_xyz.txt")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ExistsFolder_ReturnsTrueWhenExists()
    {
        var svc = new FileSystemService();
        Assert.IsTrue(svc.ExistsFolder(new Url(Path.GetTempPath())));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ExistsFolder_ReturnsFalseWhenNotExists()
    {
        var svc = new FileSystemService();
        Assert.IsFalse(svc.ExistsFolder(new Url(@"c:\nonexistent_folder_xyz123")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CreateFolderAsync_CreatesDirectory()
    {
        var svc = new FileSystemService();
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            await svc.CreateFolderAsync(new Url(dir));
            Assert.IsTrue(Directory.Exists(dir));
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task MoveAsync_File_MovesFile()
    {
        var svc = new FileSystemService();
        var src = CreateTempFile("move me");
        var dst = Path.GetTempFileName();
        File.Delete(dst);
        try
        {
            await svc.MoveAsync(new Url(src), new Url(dst), true);
            Assert.IsFalse(File.Exists(src));
            Assert.IsTrue(File.Exists(dst));
        }
        finally
        {
            if (File.Exists(src)) File.Delete(src);
            if (File.Exists(dst)) File.Delete(dst);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CopyAsync_File_CopiesFile()
    {
        var svc = new FileSystemService();
        var src = CreateTempFile("copy me");
        var dst = Path.GetTempFileName();
        File.Delete(dst);
        try
        {
            await svc.CopyAsync(new Url(src), new Url(dst), true);
            Assert.IsTrue(File.Exists(src));
            Assert.IsTrue(File.Exists(dst));
            Assert.AreEqual(File.ReadAllText(src), File.ReadAllText(dst));
        }
        finally
        {
            if (File.Exists(src)) File.Delete(src);
            if (File.Exists(dst)) File.Delete(dst);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task MoveAsync_Folder_MovesFolderAndContents()
    {
        var svc = new FileSystemService();
        var src = CreateTempFolder();
        File.WriteAllText(Path.Combine(src, "a.txt"), "a");
        var dst = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            await svc.MoveAsync(new Url(src), new Url(dst), false);
            Assert.IsFalse(Directory.Exists(src));
            Assert.IsTrue(Directory.Exists(dst));
            Assert.AreEqual("a", File.ReadAllText(Path.Combine(dst, "a.txt")));
        }
        finally
        {
            if (Directory.Exists(src)) Directory.Delete(src, true);
            if (Directory.Exists(dst)) Directory.Delete(dst, true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task MoveAsync_Folder_TargetExistsWithoutOverwrite_Throws()
    {
        var svc = new FileSystemService();
        var src = CreateTempFolder();
        var dst = CreateTempFolder();
        try
        {
            await Assert.ThrowsExactlyAsync<IOException>(() => svc.MoveAsync(new Url(src), new Url(dst), false));
            Assert.IsTrue(Directory.Exists(src));
        }
        finally
        {
            if (Directory.Exists(src)) Directory.Delete(src, true);
            if (Directory.Exists(dst)) Directory.Delete(dst, true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CopyAsync_Folder_CopiesNestedContents()
    {
        var svc = new FileSystemService();
        var src = CreateTempFolder();
        var subDir = Path.Combine(src, "sub");
        Directory.CreateDirectory(subDir);
        File.WriteAllText(Path.Combine(src, "a.txt"), "a");
        File.WriteAllText(Path.Combine(subDir, "b.txt"), "b");
        var dst = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            await svc.CopyAsync(new Url(src), new Url(dst), false);
            Assert.IsTrue(Directory.Exists(src));
            Assert.AreEqual("a", File.ReadAllText(Path.Combine(dst, "a.txt")));
            Assert.AreEqual("b", File.ReadAllText(Path.Combine(dst, "sub", "b.txt")));
        }
        finally
        {
            if (Directory.Exists(src)) Directory.Delete(src, true);
            if (Directory.Exists(dst)) Directory.Delete(dst, true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void GetAvailableDiskSpace_Throws()
    {
        var svc = new FileSystemService();
        try
        {
            svc.GetAvailableDiskSpace();
            Assert.Fail("Expected NotImplementedException");
        }
        catch (NotImplementedException) { }
    }

    private string CreateTree(out string a)
    {
        var root = CreateTempFolder();
        a = Path.Combine(root, "a");
        Directory.CreateDirectory(Path.Combine(a, "b"));
        Directory.CreateDirectory(Path.Combine(a, "c"));
        File.WriteAllText(Path.Combine(a, "b", "keep.txt"), "kept");
        File.WriteAllText(Path.Combine(a, "c", "other.txt"), "other");
        return root;
    }

    private static Url FolderUrl(string path) => new(path + Path.DirectorySeparatorChar);

    [Timeout(60_000)]
    [TestMethod]
    public async Task MoveAsync_OfAFolderOntoItsParentWithOverwrite_IsRefusedAndDeletesNothing()
    {
        // Overwrite deletes the target first; the target was the parent, so everything in it went, the source and its siblings too.
        var root = CreateTree(out var a);
        try
        {
            await Assert.ThrowsExactlyAsync<IOException>(() => new FileSystemService().MoveAsync(FolderUrl(Path.Combine(a, "b")), FolderUrl(a), overwrite: true));

            Assert.AreEqual("kept", File.ReadAllText(Path.Combine(a, "b", "keep.txt")));
            Assert.AreEqual("other", File.ReadAllText(Path.Combine(a, "c", "other.txt")));
        }
        finally { Directory.Delete(root, true); }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task MoveAsync_OfAFolderOntoItselfWithOverwrite_IsRefusedAndDeletesNothing()
    {
        var root = CreateTree(out var a);
        try
        {
            await Assert.ThrowsExactlyAsync<IOException>(() => new FileSystemService().MoveAsync(FolderUrl(a), FolderUrl(a), overwrite: true));

            Assert.AreEqual("kept", File.ReadAllText(Path.Combine(a, "b", "keep.txt")));
        }
        finally { Directory.Delete(root, true); }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task MoveAsync_OfAFolderOntoASiblingWithTheSamePrefix_StillReplacesIt()
    {
        var root = CreateTree(out var a);
        var sibling = a + "2";
        Directory.CreateDirectory(sibling);
        File.WriteAllText(Path.Combine(sibling, "old.txt"), "old");
        try
        {
            await new FileSystemService().MoveAsync(FolderUrl(a), FolderUrl(sibling), overwrite: true);

            Assert.IsFalse(Directory.Exists(a));
            Assert.AreEqual("kept", File.ReadAllText(Path.Combine(sibling, "b", "keep.txt")));
            Assert.IsFalse(File.Exists(Path.Combine(sibling, "old.txt")));
        }
        finally { Directory.Delete(root, true); }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void IsSameOrInside_ComparesWholePathSegments()
    {
        Assert.IsTrue(FileSystemService.IsSameOrInside(Path.Combine("x", "a"), Path.Combine("x", "a", "b")));
        Assert.IsTrue(FileSystemService.IsSameOrInside(Path.Combine("x", "a"), Path.Combine("x", "a") + Path.DirectorySeparatorChar));
        Assert.IsFalse(FileSystemService.IsSameOrInside(Path.Combine("x", "a"), Path.Combine("x", "a2")));
        Assert.IsFalse(FileSystemService.IsSameOrInside(Path.Combine("x", "a", "b"), Path.Combine("x", "a")));
    }
}
