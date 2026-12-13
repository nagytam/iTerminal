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
    private readonly IReadOnlyList<IAiModelSource> _sources;
    private readonly CancellationTokenSource _cancellation = new();
    private IReadOnlyList<AiModelRow> _rows = [];
    private AiModelRow? _current;
    private string _download = string.Empty;
    private string _status = string.Empty;
    private string _sourceLine = "Reading the sources…";
    private AiModelRow? _deleting;
    private Task<(IReadOnlyList<AiModelRow> Rows, string Sources)>? _listing;
    private Task<string>? _action;
    private long _lastRead;

    public AiModelsModel(IAiModelSelection selection, IEnumerable<IAiModelSource> sources)
    {
        _selection = selection;
        _sources = [.. sources];
        Read();
    }

    public string ActiveLine => $"Chat uses: {_selection.Active.ModelId} ({_selection.Active.SourceName})";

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
        OnPropertyChanged(nameof(ActiveLine));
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
    }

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
