using iTerminal.Application.AI;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A model of a source; <c>Source</c> is where it came from.</summary>
public sealed record AiModelRow(IAiModelSource Source, AiLocalModel Model, bool Active)
{
    public override string ToString() =>
        $"{(Active ? "●" : " ")} {Model.Name,-30} {Source.Name,-14} {(Model.SizeBytes > 0 ? $"{Model.SizeBytes / 1_000_000_000.0:0.0} GB" : string.Empty)}{(Model.Loaded ? "  loaded" : string.Empty)}";
}

/// <summary>
/// Ctrl+F2: the models of every source (the local Ollama server and the configured remote endpoints). Enter makes the highlighted one the
/// chat's model; D downloads the model named in the box, Del asks and deletes, L and U load and unload. Every request runs on its own
/// task and lands in <see cref="Tick"/>.
/// </summary>
public sealed class AiModelsModel : ObservableModel, IDisposable
{
    public const string Footer = "Enter use  D download  Del delete  L load  U unload  F5 reread";

    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ListingTimeout = TimeSpan.FromSeconds(10);

    private readonly IAiModelSelection _selection;
    private readonly AiChatModel _chat;
    private readonly IReadOnlyList<IAiModelSource> _sources;
    private readonly CancellationTokenSource _cancellation = new();
    private IReadOnlyList<AiModelRow> _rows = [];
    private AiModelRow? _current;
    private string _download = string.Empty;
    private string _status = string.Empty;
    private string _sourceLine = "Reading the sources…";
    private string _activeLine = string.Empty;
    private string _availableLine = string.Empty;
    private string _detailsLine = string.Empty;
    private string _sessionLine = string.Empty;
    private bool _loaded;
    private AiModelRow? _deleting;
    private Task<(IReadOnlyList<AiModelRow> Rows, string Sources)>? _listing;
    private Task<string>? _action;
    private long _lastRead;

    public AiModelsModel(IAiModelSelection selection, AiChatModel chat, IEnumerable<IAiModelSource> sources)
    {
        _selection = selection;
        _chat = chat;
        _sources = [.. sources];
        RefreshHeader();
        Read();
    }

    /// <summary>The chat's active model and the source it comes from, as the original's Active row shows them.</summary>
    public string ActiveLine { get => _activeLine; private set => Set(ref _activeLine, value); }

    /// <summary>Whether the chat's model answers, and the model's information the chat reports.</summary>
    public string AvailableLine { get => _availableLine; private set => Set(ref _availableLine, value); }

    /// <summary>The active model's parameter size, family, quantization, format and size, as its source reports them.</summary>
    public string DetailsLine { get => _detailsLine; private set => Set(ref _detailsLine, value); }

    /// <summary>The chat's message count and whether it is thinking.</summary>
    public string SessionLine { get => _sessionLine; private set => Set(ref _sessionLine, value); }

    public string SourceLine { get => _sourceLine; private set => Set(ref _sourceLine, value); }

    public IReadOnlyList<AiModelRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public AiModelRow? Current { get => _current; set => Set(ref _current, value); }

    /// <summary>The name of the model to download.</summary>
    public string Download { get => _download; set => Set(ref _download, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsAsking => _deleting is not null;

    public void Read()
    {
        if (_listing is not null)
        {
            return;
        }
        _lastRead = Environment.TickCount64;
        var token = _cancellation.Token;
        _listing = Task.Run(() => ListAsync(token), token);
    }

    public void Activate()
    {
        if (_current is not { } row)
        {
            return;
        }
        var source = row.Source;
        _selection.Activate(new AiModelChoice(source.Name, source.Provider, source.BaseUrl, row.Model.Name, source.ApiKeyEnvVar));
        RefreshHeader();
        Status = $"The chat now uses {row.Model.Name}.";
        Read();
    }

    public void StartDownload()
    {
        var name = _download.Trim();
        var source = _current?.Source is { CanManageModels: true } chosen ? chosen : _sources.FirstOrDefault(each => each.CanManageModels);
        if (name.Length == 0 || source is null)
        {
            Status = name.Length == 0 ? "Type the model's name in the box first." : "No source can download models.";
            return;
        }
        Run($"Downloading {name}…", $"Downloaded {name}.", token => source.PullModelAsync(name, null, token));
    }

    public void SetLoaded(bool loaded)
    {
        if (Manageable() is not { } row)
        {
            return;
        }
        var name = row.Model.Name;
        Run(loaded ? $"Loading {name}…" : $"Unloading {name}…", loaded ? $"Loaded {name}." : $"Unloaded {name}.",
            token => loaded ? row.Source.LoadModelAsync(name, token) : row.Source.UnloadModelAsync(name, token));
    }

    public void AskDelete()
    {
        if (Manageable() is { } row)
        {
            _deleting = row;
            Status = $"Delete {row.Model.Name} from {row.Source.Name}? (y/n)";
        }
    }

    public void Answer(bool yes)
    {
        if (_deleting is not { } row)
        {
            return;
        }
        _deleting = null;
        Status = string.Empty;
        if (yes)
        {
            Run($"Deleting {row.Model.Name}…", $"Deleted {row.Model.Name}.", token => row.Source.DeleteModelAsync(row.Model.Name, token));
        }
    }

    public void Tick()
    {
        if (_action is { IsCompleted: true } done)
        {
            _action = null;
            Status = done.IsCompletedSuccessfully ? done.Result : done.Exception?.GetBaseException().Message ?? "Stopped.";
            _listing = null;
            Read();
        }
        if (_listing is { IsCompleted: true } listed)
        {
            _listing = null;
            if (listed.IsCompletedSuccessfully)
            {
                _loaded = true;
                SourceLine = listed.Result.Sources;
                if (!listed.Result.Rows.SequenceEqual(_rows))
                {
                    var keep = (_current?.Source, _current?.Model.Name);
                    Rows = listed.Result.Rows;
                    _current = Rows.FirstOrDefault(row => (row.Source, row.Model.Name) == keep) ?? Rows.FirstOrDefault();
                    OnPropertyChanged(nameof(Current));
                }
            }
        }
        else if (_listing is null && Environment.TickCount64 - _lastRead >= PollInterval.TotalMilliseconds)
        {
            Read();
        }

        RefreshHeader();
    }

    /// <summary>
    /// Writes the header rows the original shows: the active model, whether the chat is available, the model's details and
    /// the chat's session. The chat is written from background tasks, so this runs on the idle passes; a row only changes
    /// when its text does.
    /// </summary>
    private void RefreshHeader()
    {
        AiModelChoice active = _selection.Active;
        ActiveLine = Row("Active", $"{active.ModelId}  ({active.SourceName}, {active.BaseUrl})");
        AvailableLine = Row("Available", (_chat.IsAvailable ? "Yes" : "No") + "  " + _chat.ModelInfo);
        DetailsLine = Row("Details", DescribeDetails());
        int messages = _chat.History.Count;
        int user = _chat.History.Count(message => message.Role == "user");
        int assistant = _chat.History.Count(message => message.Role == "assistant");
        SessionLine = Row("Session", $"{messages} messages ({user} user, {assistant} assistant)  Thinking: {(_chat.IsThinking ? "Yes" : "No")}");
    }

    /// <summary>A label column of fixed width, then the value.</summary>
    private static string Row(string label, string value) => " " + label.PadRight(12) + ": " + value;

    /// <summary>The details of the active model as its source reports them, or why there are none.</summary>
    private string DescribeDetails()
    {
        const string unavailable = "not available — the server is unreachable or does not report them";
        if (!_loaded)
        {
            return "loading from the model server…";
        }

        if (Rows.FirstOrDefault(row => row.Active) is not { } row)
        {
            return unavailable;
        }

        List<string> parts = [];
        if (!string.IsNullOrEmpty(row.Model.Details))
        {
            parts.Add(row.Model.Details);
        }

        if (row.Model.SizeBytes > 0)
        {
            parts.Add(FormatSize(row.Model.SizeBytes));
        }

        return parts.Count == 0 ? unavailable : string.Join(", ", parts);
    }

    private static string FormatSize(long bytes) =>
        bytes >= 1024L * 1024 * 1024
            ? $"{bytes / (1024.0 * 1024 * 1024):0.0} GB"
            : $"{bytes / (1024.0 * 1024):0} MB";

    public void Dispose()
    {
        _cancellation.Cancel();
        _cancellation.Dispose();
    }

    private AiModelRow? Manageable()
    {
        if (_current is { Source.CanManageModels: true } row)
        {
            return row;
        }
        if (_current is not null)
        {
            Status = $"{_current.Source.Name} only lists its models.";
        }
        return null;
    }

    private void Run(string running, string finished, Func<CancellationToken, Task> action)
    {
        if (_action is not null)
        {
            return;
        }
        Status = running;
        var token = _cancellation.Token;
        _action = Task.Run(async () =>
        {
            await action(token);
            return finished;
        }, token);
    }

    private async Task<(IReadOnlyList<AiModelRow>, string)> ListAsync(CancellationToken token)
    {
        var rows = new List<AiModelRow>();
        var states = new List<string>();
        var active = _selection.Active;
        foreach (var source in _sources)
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(ListingTimeout);
            try
            {
                if (!(await source.GetStatusAsync(limit.Token)).Reachable)
                {
                    states.Add($"{source.Name}: not running");
                    continue;
                }
                var models = await source.ListModelsAsync(limit.Token);
                rows.AddRange(models.Select(model => new AiModelRow(source, model, source.Name == active.SourceName && model.Name == active.ModelId)));
                states.Add($"{source.Name}: {models.Count}");
            }
            catch (Exception) when (!token.IsCancellationRequested)
            {
                states.Add($"{source.Name}: failed");
            }
        }
        return (rows, $"Sources  {string.Join("   ", states)}");
    }
}
