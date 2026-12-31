using System.Globalization;
using iConsole.Localization;
using iTerminal.Application.Services.FileAssociations;
using iTerminal.Application.Services.Music;
using iTerminal.Domain.Data.Music;
using iTerminal.Presentation.Widgets.Services.YouTube;
using iTerminal.Presentation.Widgets.Xaml.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Models;

/// <summary>A video in the results: its title.</summary>
public sealed record VideoRow(YouTubeVideo Video)
{
    public override string ToString() => Video.Title;
}

/// <summary>
/// The YouTube client: a search, the videos it found, and the details of the one under the cursor. Playing asks for the video's audio
/// stream and plays it through the music player as the only track; F2 opens the video's page in the browser. Every
/// request runs in the background through one <see cref="LatestRequest{TOutcome}"/>; <see cref="OnIdle"/> applies its outcome.
/// </summary>
public sealed class YouTubeModel(IYouTubeService service, IFileLauncher launcher, IMusicPlayerService player) : ObservableModel
{
    public const int SearchCount = YouTubeFormatting.SearchCount;

    private sealed record Outcome(IReadOnlyList<YouTubeVideo>? Videos = null, string? Term = null, string? Url = null, YouTubeVideo? Video = null, string? Text = null);

    private readonly LatestRequest<Outcome> _request = new();
    private string _query = string.Empty;
    private IReadOnlyList<VideoRow> _videos = [];
    private VideoRow? _current;
    private string _status = string.Empty;

    public string Query
    {
        get => _query;
        set => Set(ref _query, value ?? string.Empty);
    }

    public IReadOnlyList<VideoRow> Videos
    {
        get => _videos;
        private set
        {
            if (Set(ref _videos, value))
            {
                OnPropertyChanged(nameof(VideosHeading));
            }
        }
    }

    public VideoRow? CurrentVideo
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                OnPropertyChanged(nameof(Details));
            }
        }
    }

    public string VideosHeading => string.Format(UiText.Get("YouTube.Videos", "Videos ({0})"), _videos.Count);

    public static string DetailsHeading => UiText.Get("YouTube.Details", "Details");

    /// <summary>The video under the cursor: title, channel, duration, views, date and link, one per line.</summary>
    public string Details
    {
        get
        {
            if (_current?.Video is not { } video)
            {
                return UiText.Get("YouTube.NoDetails", "Search and pick a video to see its details.");
            }
            return string.Join('\n',
                video.Title,
                new string('═', Math.Clamp(video.Title.Length, 8, 60)),
                string.Empty,
                string.Format(UiText.Get("YouTube.DetailChannel", "Channel: {0}"), video.Channel.Length == 0 ? "—" : video.Channel),
                string.Format(UiText.Get("YouTube.DetailDuration", "Duration: {0}"), video.Duration is { } duration ? YouTubeFormatting.FormatDuration(duration) : "—"),
                string.Format(UiText.Get("YouTube.DetailViews", "Views: {0}"), video.Views?.ToString("N0", CultureInfo.CurrentCulture) ?? "—"),
                string.Format(UiText.Get("YouTube.DetailPublished", "Published: {0}"), video.Published?.ToString("yyyy-MM-dd", CultureInfo.CurrentCulture) ?? "—"),
                string.Format(UiText.Get("YouTube.DetailLink", "Link: {0}"), video.PageUrl));
        }
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public static string Hints => UiText.Get("Hints.YouTubeXaml", "Enter:search/play  F3:play  F2:open page  Tab:next  Esc:close");

    public Task RequestTask => _request.Task;

    /// <summary>Enter in the search box: looks the words up.</summary>
    public void StartSearch()
    {
        var term = _query.Trim();
        if (term.Length == 0)
        {
            Status = UiText.Get("YouTube.TypeTerm", "Type something to search for.");
            return;
        }
        Status = UiText.Get("YouTube.Searching", "Searching YouTube…");
        _request.Start(
            async token => new Outcome(Videos: await service.SearchAsync(term, SearchCount, token), Term: term),
            exception => new Outcome(Text: exception.Message),
            () => new Outcome(Text: UiText.Get("Msg.Cancelled", "Cancelled.")));
    }

    /// <summary>Enter on a video, or F3: asks for its stream, then plays it.</summary>
    public void Play()
    {
        if (_current?.Video is not { } video)
        {
            Status = UiText.Get("YouTube.NothingToPlay", "There is no video to play yet. Search first.");
            return;
        }
        Status = string.Format(UiText.Get("YouTube.Resolving", "Getting the stream for {0}…"), video.Title);
        _request.Start(
            async token => new Outcome(Url: await service.ResolvePlaybackUrlAsync(video.Id, token), Video: video),
            exception => new Outcome(Text: exception.Message),
            () => new Outcome(Text: UiText.Get("Msg.Cancelled", "Cancelled.")));
    }

    /// <summary>F2: the video's page in the system's browser.</summary>
    public void OpenInBrowser()
    {
        if (_current?.Video is not { } video)
        {
            Status = UiText.Get("YouTube.NothingToPlay", "There is no video to play yet. Search first.");
            return;
        }
        var url = video.PageUrl;
        _request.Start(
            async token =>
            {
                var outcome = await launcher.OpenUrlAsync(url, CancellationToken.None);
                return new Outcome(Text: outcome.Started
                    ? string.Format(UiText.Get("YouTube.Opened", "Opened {0} in the browser."), url)
                    : outcome.Failure ?? UiText.Get("YouTube.OpenFailed", "The browser could not be started."));
            },
            exception => new Outcome(Text: exception.Message),
            () => new Outcome(Text: UiText.Get("Msg.Cancelled", "Cancelled.")));
    }

    /// <summary>True while a request runs: the dialog's spinner turns.</summary>
    public bool IsBusy => _request.IsBusy;

    /// <summary>The dialog's idle pass: applies the outcome of the newest request, on the UI thread.</summary>
    public void OnIdle()
    {
        if (!_request.TryTake(out var outcome))
        {
            return;
        }
        if (outcome.Videos is { } videos)
        {
            Videos = [.. videos.Select(video => new VideoRow(video))];
            CurrentVideo = Videos.FirstOrDefault();
            OnPropertyChanged(nameof(Details));
            Status = videos.Count == 0
                ? string.Format(UiText.Get("YouTube.NothingFound", "Nothing found for \"{0}\"."), outcome.Term)
                : string.Format(UiText.Get("YouTube.Found", "{0} videos found."), videos.Count);
        }
        else if (outcome.Url is { } url && outcome.Video is { } video)
        {
            Status = string.Format(UiText.Get("YouTube.Playing", "Playing {0}."), video.Title);
            try
            {
                // The stream is the only track: it replaces the queue, as a radio station does.
                player.ReplacePlaylist([new MusicTrack(url) { Title = video.Title }]);
                player.PlayIndex(0);
            }
            catch (Exception exception)
            {
                Status = exception.Message;
            }
        }
        else
        {
            Status = outcome.Text ?? string.Empty;
        }
    }

    /// <summary>On close: cancels the request running.</summary>
    public void Close() => _request.Cancel();
}
