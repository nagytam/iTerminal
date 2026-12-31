using iConsole.Localization;
using iTerminal.Application.Services;
using iTerminal.Application.Services.FileAssociations;
using iTerminal.Presentation.Widgets.Services.Encyclopedia;
using iTerminal.Presentation.Widgets.Xaml.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Models;

/// <summary>A place to look a term up, by its name.</summary>
public sealed record SourceChoice(EncyclopediaSource Source)
{
    public override string ToString() => Source.Name;
}

/// <summary>An article the search found, by its title.</summary>
public sealed record ResultRow(EncyclopediaHit Hit)
{
    public override string ToString() => Hit.Title;
}

/// <summary>
/// The encyclopedia: a term, a source (Wikipedia in six languages, the Simple English Wikipedia, Wiktionary, Britannica as a link), the
/// articles found, and the one under the cursor. The cursor resting on a result reads its introduction; Enter or F3 reads the whole
/// article (F3 again the introduction); F2 opens it in the browser. Another source looks the same term up there. The term and the source
/// are remembered under their settings keys. Requests run through one <see cref="LatestRequest{TOutcome}"/>.
/// </summary>
public sealed class EncyclopediaModel : ObservableModel
{
    private sealed record Outcome(IReadOnlyList<EncyclopediaHit>? Hits = null, string? Term = null, EncyclopediaArticle? Article = null, string? SourceName = null, string? Text = null);

    private readonly IEncyclopediaService _service;
    private readonly ISettingsService _settings;
    private readonly IFileLauncher _launcher;
    private readonly LatestRequest<Outcome> _request = new();
    private readonly bool _initializing;

    private string _query;
    private SourceChoice? _source;
    private IReadOnlyList<ResultRow> _results = [];
    private ResultRow? _current;
    private string _status = string.Empty;
    private EncyclopediaSource? _searched;
    private EncyclopediaArticle? _article;
    private int _articleWidth = 60;
    private ResultRow? _requested;
    private ResultRow? _watched;
    private long _watchedSince;

    public EncyclopediaModel(IEncyclopediaService service, ISettingsService settings, IFileLauncher launcher)
    {
        _service = service;
        _settings = settings;
        _launcher = launcher;
        _initializing = true;
        Sources = [.. service.Sources.Select(source => new SourceChoice(source))];
        var id = settings.Get(EncyclopediaFormatting.SourceKey);
        _source = Sources.FirstOrDefault(choice => choice.Source.Id == id) ?? Sources.FirstOrDefault();
        _query = settings.Get(EncyclopediaFormatting.QueryKey) ?? string.Empty;
        _initializing = false;
    }

    /// <summary>How long the cursor rests on a result before its introduction is read: holding Down does not fetch every row.</summary>
    public static int CursorDelayMilliseconds { get; set; } = 250;

    public string Query
    {
        get => _query;
        set => Set(ref _query, value ?? string.Empty);
    }

    public IReadOnlyList<SourceChoice> Sources { get; }

    /// <summary>The chosen source. Another one looks the same term up there, so the answer never comes from a source not named above it.</summary>
    public SourceChoice? Source
    {
        get => _source;
        set
        {
            if (Set(ref _source, value) && !_initializing && !string.IsNullOrWhiteSpace(_query) && !ReferenceEquals(_searched, value?.Source))
            {
                StartSearch();
            }
        }
    }

    public IReadOnlyList<ResultRow> Results
    {
        get => _results;
        private set
        {
            if (Set(ref _results, value))
            {
                OnPropertyChanged(nameof(ResultsHeading));
            }
        }
    }

    public ResultRow? CurrentResult
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public string ResultsHeading => string.Format(UiText.Get("Encyclopedia.Results", "Results ({0})"), _results.Count);

    public static string ArticleHeading => UiText.Get("Encyclopedia.Article", "Article");

    /// <summary>The article: its title, a rule, and its text wrapped to the pane.</summary>
    public string Article
    {
        get
        {
            if (_article is null)
            {
                return string.Empty;
            }
            var lines = new List<string> { _article.Title, new('═', Math.Min(_articleWidth, _article.Title.Length)), string.Empty };
            lines.AddRange(TranslatorFormatting.Wrap(_article.Text.Length == 0 ? UiText.Get("Encyclopedia.NoText", "This article has no text of its own.") : _article.Text, _articleWidth));
            return string.Join('\n', lines);
        }
    }

    /// <summary>The width the article is wrapped to; set by the dialog from the pane.</summary>
    public int ArticleWidth
    {
        get => _articleWidth;
        set
        {
            if (_articleWidth != value && value > 0)
            {
                _articleWidth = value;
                OnPropertyChanged(nameof(Article));
            }
        }
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public static string Hints => EncyclopediaFormatting.KeyHints;

    public Task RequestTask => _request.Task;

    private EncyclopediaSource SelectedSource => _source?.Source ?? EncyclopediaSources.All[0];

    /// <summary>Enter on the term: searches the chosen source.</summary>
    public void StartSearch()
    {
        var term = _query.Trim();
        if (term.Length == 0)
        {
            Status = UiText.Get("Encyclopedia.TypeTerm", "Type a term to look up.");
            return;
        }
        var source = SelectedSource;
        _searched = source;
        Status = string.Format(UiText.Get("Encyclopedia.Searching", "Searching {0}…"), source.Name);
        _request.Start(
            async token => new Outcome(Hits: await _service.SearchAsync(source, term, token), Term: term),
            exception => new Outcome(Text: exception is EncyclopediaException
                ? exception.Message
                : string.Format(UiText.Get("Encyclopedia.SearchFailed", "The search failed: {0}"), exception.Message)),
            () => new Outcome(Text: UiText.Get("Msg.Cancelled", "Cancelled.")));
    }

    /// <summary>Enter on a result, or F3: the whole article; F3 on a whole article goes back to its introduction.</summary>
    public void ReadWhole(bool toggle)
    {
        if (_current is null)
        {
            Status = UiText.Get("Encyclopedia.NoResultToRead", "There is no result to read yet. Search for a term first.");
            return;
        }
        var full = !toggle || _article is not { IsFull: true } || _article.Title != _current.Hit.Title;
        _requested = _current;
        StartArticle(_current.Hit, full);
    }

    /// <summary>F2: the article, or for a link-out source the search, in the system's browser.</summary>
    public void OpenInBrowser()
    {
        var url = _article?.Url ?? string.Empty;
        if (url.Length == 0)
        {
            if (_current is not null)
            {
                url = SelectedSource.PageUrl(_current.Hit.Title);
            }
            else if (!string.IsNullOrWhiteSpace(_query) && SelectedSource.Kind == EncyclopediaKind.LinkOut)
            {
                url = SelectedSource.PageUrl(_query.Trim());
            }
        }
        if (url.Length == 0)
        {
            Status = UiText.Get("Encyclopedia.NothingToOpen", "There is no article to open yet.");
            return;
        }
        _request.Start(
            async _ =>
            {
                var outcome = await _launcher.OpenUrlAsync(url, CancellationToken.None);
                return new Outcome(Text: outcome.Started
                    ? string.Format(UiText.Get("Encyclopedia.Opened", "Opened {0} in the browser."), url)
                    : outcome.Failure ?? UiText.Get("Encyclopedia.OpenFailed", "The browser could not be started."));
            },
            exception => new Outcome(Text: exception.Message),
            () => new Outcome(Text: UiText.Get("Msg.Cancelled", "Cancelled.")));
    }

    /// <summary>True while a request runs: the dialog's spinner turns.</summary>
    public bool IsBusy => _request.IsBusy;

    /// <summary>The dialog's idle pass: applies the newest outcome, and reads the introduction of a result the cursor has rested on.</summary>
    public void OnIdle()
    {
        if (_request.TryTake(out var outcome))
        {
            Apply(outcome);
        }
        FollowCursor();
    }

    /// <summary>On close: remembers the term and the source, and cancels the request running.</summary>
    public void Close()
    {
        _settings.Set(EncyclopediaFormatting.SourceKey, SelectedSource.Id);
        _settings.Set(EncyclopediaFormatting.QueryKey, _query);
        _request.Cancel();
    }

    private void StartArticle(EncyclopediaHit hit, bool full)
    {
        var source = _searched ?? SelectedSource;
        Status = string.Format(UiText.Get("Encyclopedia.Reading", "Reading {0}…"), hit.Title);
        _request.Start(
            async token => new Outcome(Article: await _service.GetArticleAsync(source, hit.Title, full, token), SourceName: source.Name),
            exception => new Outcome(Text: exception is EncyclopediaException
                ? exception.Message
                : string.Format(UiText.Get("Encyclopedia.ReadFailed", "The article could not be read: {0}"), exception.Message)),
            () => new Outcome(Text: UiText.Get("Msg.Cancelled", "Cancelled.")));
    }

    private void Apply(Outcome outcome)
    {
        if (outcome.Hits is { } hits)
        {
            Results = [.. hits.Select(hit => new ResultRow(hit))];
            CurrentResult = Results.FirstOrDefault();
            _article = null;
            OnPropertyChanged(nameof(Article));
            if (hits.Count == 0)
            {
                Status = string.Format(UiText.Get("Encyclopedia.NothingFound", "Nothing found for \"{0}\"."), outcome.Term);
                return;
            }
            Status = string.Format(UiText.Get("Encyclopedia.Found", "{0} found in {1}."), hits.Count, (_searched ?? SelectedSource).Name);
            // The first result's introduction comes at once, without waiting for the cursor to rest.
            _requested = CurrentResult;
            _watched = CurrentResult;
            StartArticle(hits[0], full: false);
        }
        else if (outcome.Article is { } article)
        {
            _article = article;
            OnPropertyChanged(nameof(Article));
            Status = string.Format(
                article.IsFull ? UiText.Get("Encyclopedia.WholeFrom", "{0} — the whole article") : UiText.Get("Encyclopedia.IntroFrom", "{0} — the introduction"),
                outcome.SourceName);
        }
        else
        {
            Status = outcome.Text ?? string.Empty;
        }
    }

    private void FollowCursor()
    {
        var now = Environment.TickCount64;
        if (!Equals(_current, _watched))
        {
            _watched = _current;
            _watchedSince = now;
            return;
        }
        if (_current is not null && !Equals(_current, _requested) && now - _watchedSince >= CursorDelayMilliseconds)
        {
            _requested = _current;
            StartArticle(_current.Hit, full: false);
        }
    }
}
