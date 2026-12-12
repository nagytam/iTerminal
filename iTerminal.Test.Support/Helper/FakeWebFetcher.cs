using iTerminal.Presentation.Model.Web;
using iTerminal.Application.Services.Web;
using iTerminal.Application.Services;

namespace iTerminal.Core.Test.Model.Web;

internal sealed class FakeWebFetcher : IWebFetcher
{
    public Dictionary<string, Func<WebFetchRequest, WebFetchResponse>> Pages { get; } = new(StringComparer.Ordinal);
    public List<WebFetchRequest> Requests { get; } = [];
    public TaskCompletionSource? Gate { get; set; }

    public void Html(string url, string html, int status = 200) =>
        Pages[url] = _ => new WebFetchResponse(url, status, status == 200 ? "OK" : "Not Found", "text/html; charset=utf-8", System.Text.Encoding.UTF8.GetBytes(html));

    public async Task<WebFetchResponse> FetchAsync(WebFetchRequest request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        if (Gate is { } gate)
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        if (request.Url.StartsWith("about:", StringComparison.Ordinal))
        {
            return new WebFetchResponse(request.Url, 200, "OK", "text/html", System.Text.Encoding.UTF8.GetBytes(request.Url == "about:blank" ? string.Empty : WebHomePage.Html));
        }

        var key = WebAddress.WithoutFragment(request.Url);
        var query = key.IndexOf('?');
        key = query < 0 ? key : key[..query];
        if (Uri.TryCreate(key, UriKind.Absolute, out var parsed))
        {
            key = parsed.AbsoluteUri;
        }

        if (!Pages.TryGetValue(key, out var page))
        {
            throw new WebFetchException("No such host: " + request.Url);
        }

        return page(request);
    }
}
