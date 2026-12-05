

using iConsole.Data;
using iConsole.Helper;
using iConsole.Interfaces;
using iTerminal.Application.Helper;
using iTerminal.Application.Services.Processes;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text;

using iTerminal.Application.Services;
using iTerminal.Application.Services.Archives;

namespace iTerminal.Application.Services.Archives;

/// <summary>See <see cref="ArchiveDriveService"/>.</summary>
public interface IArchiveDriveService : IEntryListingFileSystem
{
    /// <summary>Whether a file of this name can be opened as an <c>archive://</c> drive here.</summary>
    bool CanBrowse(string fileName);

    /// <summary>The rows of a folder inside an archive: folders first, then files, each by name.</summary>
    new Task<IReadOnlyList<IEntry>> ListAsync(Url url, CancellationToken cancellationToken);
}
