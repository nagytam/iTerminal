using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using iConsole.Data;
using iConsole.Interfaces;
using Serilog;
using iTerminal.Application.Services;

namespace iTerminal.Application.Services.Cloud;

/// <summary>The <c>dropbox://</c> drive's back-end.</summary>
public interface IDropboxFileSystemService : IEntryListingFileSystem, IDisposable;
