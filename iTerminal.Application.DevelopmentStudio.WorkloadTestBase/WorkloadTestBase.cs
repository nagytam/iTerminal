namespace iTerminal.Application.DevelopmentStudio.Workloads.Testing;

/// <summary>
/// The base of the workload test classes. <see cref="CreateFolder"/> makes a unique folder in the temporary folder, and the
/// folders are deleted when the test ends: MSTest makes one instance of a test class per test and disposes it afterwards.
/// </summary>
public abstract class WorkloadTestBase : IDisposable
{
    private readonly List<string> _folders = [];

    /// <summary>A new, empty folder in the temporary folder, named after <paramref name="name"/> and a unique suffix.</summary>
    protected string CreateFolder(string name)
    {
        string folder = Path.Combine(Path.GetTempPath(), $"{name}_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        _folders.Add(folder);
        return folder;
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Deletes the folders this test created.</summary>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing) return;
        foreach (string folder in _folders.Where(Directory.Exists))
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
