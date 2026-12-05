using iConsole.Data;
using iConsole.Interfaces;
using System.Diagnostics;
using iTerminal.Domain.Model.ContentModels;

namespace iTerminal.Domain.Model.ContentModels;

[DebuggerDisplay("{FullName}")]
public record FileSystemEntry : EntryBase
{
    public FileSystemEntry(string url)
    {
        Url = new Url(url);
        fileSize = Url.FileSize;
        Date = Url.Date;
        Time = Url.Time;
    }

    public FileSystemEntry(string name, string url)
    {
        Url = new Url(url, name);
        fileSize = Url.FileSize;
        Date = Url.Date;
        Time = Url.Time;
    }

    public FileSystemEntry(Url url)
    {
        Url = url;
        fileSize = Url.FileSize;
        Date = Url.Date;
        Time = Url.Time;
    }

    /// <summary>
    /// Fast constructor that creates a <see cref="FileSystemEntry"/> from a
    /// <see cref="FileSystemInfo"/> returned by directory enumeration.
    /// Avoids the extra <c>FileInfo</c> allocation and <c>Directory.Exists</c>
    /// syscall that the string-path constructor would trigger.
    /// </summary>
    public FileSystemEntry(FileSystemInfo info)
    {
        Url = new Url(info);
        fileSize = Url.FileSize;
        Date = Url.Date;
        Time = Url.Time;
    }
}