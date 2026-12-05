using System.Collections.Specialized;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using iConsole.Data;
using iConsole.Interfaces;
using Serilog;
using iTerminal.Application.Services;

namespace iTerminal.Application.Services.Cloud;

/// <summary>The <c>azblob://</c> drive's back-end.</summary>
public interface IAzureBlobFileSystemService : IEntryListingFileSystem, IDisposable;
