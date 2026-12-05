using iConsole.Localization;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using iConsole.Services;
using Serilog;
using iTerminal.Application.Services;

namespace iTerminal.Application.Services.Cloud;

public class S3Options
{
    /// <summary>The region requests are signed for until a bucket says otherwise. Default <c>us-east-1</c>.</summary>
    public string? Region { get; set; }

    /// <summary>An S3-compatible server, e.g. <c>https://minio.example.com:9000</c>. Empty means Amazon S3.</summary>
    public string? Endpoint { get; set; }
}
