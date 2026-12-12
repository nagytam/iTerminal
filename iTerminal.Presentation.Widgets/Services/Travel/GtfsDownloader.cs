using System.Net;
using System.Text.RegularExpressions;
using iTerminal.Application.Services.Web;

namespace iTerminal.Presentation.Widgets.Services.Travel;

/// <summary>Puts a GTFS zip into a file. The Web Browser's fetcher is not used: a national timetable is far bigger than its limit.</summary>
public interface IGtfsDownloader
{
    /// <summary>
    /// Writes the zip of <paramref name="source"/> to <paramref name="destination"/>. The source is a local file (copied), a
    /// zip address, or a page whose GTFS zip link is followed. <paramref name="progress"/> gets the bytes written so far.
    /// </summary>
    Task DownloadAsync(string source, string destination, IProgress<GtfsImportProgress>? progress = null, CancellationToken cancellationToken = default);
}

public sealed class GtfsDownloader : IGtfsDownloader, IDisposable
{
    /// <summary>The first link on a page whose address names a zip and mentions GTFS.</summary>
    private static readonly Regex ZipLink = new("href\\s*=\\s*[\"']([^\"']+\\.zip[^\"']*)[\"']", RegexOptions.IgnoreCase | RegexOptions.Compiled, TimeSpan.FromSeconds(5));

    private readonly HttpClient _http;

    public GtfsDownloader()
        : this(new HttpClient { Timeout = TimeSpan.FromMinutes(30) })
    {
    }

    public GtfsDownloader(HttpClient http)
    {
        _http = http;
        _http.DefaultRequestHeaders.UserAgent.ParseAdd(WebFetcher.UserAgent);
    }

    public async Task DownloadAsync(string source, string destination, IProgress<GtfsImportProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        if (File.Exists(source))
        {
            File.Copy(source, destination, overwrite: true);
            return;
        }

        if (!Uri.TryCreate(source, UriKind.Absolute, out Uri? uri) || uri.Scheme is not ("http" or "https"))
        {
            throw new InvalidDataException($"The timetable source \"{source}\" is neither a file nor a web address.");
        }

        await GetToFileAsync(uri, destination, progress, cancellationToken);
        if (IsZip(destination))
        {
            return;
        }

        // Not a zip, so the address is a dataset page: its first GTFS zip link is the timetable.
        string page = await File.ReadAllTextAsync(destination, cancellationToken);
        Match? link = ZipLink.Matches(page).Cast<Match>().FirstOrDefault(match => match.Groups[1].Value.Contains("gtfs", StringComparison.OrdinalIgnoreCase));
        if (link is null)
        {
            throw new InvalidDataException($"The page {uri} links to no GTFS zip.");
        }

        await GetToFileAsync(new Uri(uri, WebUtility.HtmlDecode(link.Groups[1].Value)), destination, progress, cancellationToken);
        if (!IsZip(destination))
        {
            throw new InvalidDataException($"The link on {uri} is not a zip file.");
        }
    }

    public void Dispose() => _http.Dispose();

    private async Task GetToFileAsync(Uri uri, string destination, IProgress<GtfsImportProgress>? progress, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        long total = response.Content.Headers.ContentLength ?? 0;
        await using Stream content = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using FileStream file = File.Create(destination);
        byte[] buffer = new byte[81920];
        long done = 0;
        int read;
        while ((read = await content.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            done += read;
            progress?.Report(new GtfsImportProgress(TravelImportPhase.Downloading, string.Empty, done, total));
        }
    }

    /// <summary>A zip starts with the bytes <c>PK</c>.</summary>
    private static bool IsZip(string path)
    {
        using FileStream file = File.OpenRead(path);
        return file.ReadByte() == 'P' && file.ReadByte() == 'K';
    }
}
