using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Xml.Linq;
using iConsole.Data;
using iConsole.Interfaces;
using Serilog;
using iTerminal.Application.Services;

namespace iTerminal.Application.Services.Cloud;

/// <summary>The <c>s3://</c> drive's back-end.</summary>
public interface IS3FileSystemService : IEntryListingFileSystem, IDisposable
{
    /// <summary>
    /// Points the service at an account. Null keys make anonymous (unsigned) requests, which is how a
    /// public bucket is read. <paramref name="endpoint"/> is an S3-compatible server (MinIO, Ceph,
    /// Cloudflare R2, Backblaze B2…); null means Amazon S3. Nothing is sent: the first request is the first conversation.
    /// </summary>
    void Connect(string? accessKeyId, string? secretAccessKey, string? sessionToken, string? region, string? endpoint);

    bool IsConnected { get; }

    void Disconnect();
}
