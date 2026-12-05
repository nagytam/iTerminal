using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using iConsole.Data;
using iConsole.Interfaces;
using Serilog;
using iTerminal.Application.Services;

namespace iTerminal.Application.Services.Cloud;

/// <summary>The <c>gdrive://</c> drive's back-end.</summary>
public interface IGoogleDriveFileSystemService : IEntryListingFileSystem, IDisposable
{
    /// <summary>Selects the account (the URL's host; empty is the default one) whose token is used from now on.</summary>
    void Connect(string account);
}
