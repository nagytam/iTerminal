using System.Collections.Concurrent;
using iTerminal.Domain.Data;

using iTerminal.Application.Services.Labels;

namespace iTerminal.Application.Services.Labels;

public interface IFileLabelService
{
    /// <summary>
    /// The label of a file or folder, read from memory so it is safe on the render thread. Empty until the labels have
    /// been read from the database, which starts on the first call.
    /// </summary>
    FileLabel Get(string path);

    /// <summary>Waits until the labels are read, so <see cref="Get"/> answers for every label that is saved.</summary>
    Task WhenLoadedAsync();

    /// <summary>
    /// Changes the label of each path: <paramref name="change"/> gets what the path has now and returns what it should
    /// have. A label that comes back empty removes the path's row.
    /// </summary>
    Task UpdateAsync(IReadOnlyList<string> paths, Func<FileLabel, FileLabel> change);
}
