using System.Text;
using iConsole.Localization;
using iTerminal.Application.AI;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// A source as it was last read: whether it answers, the models it holds, or why it could not be read. <see cref="Installable"/>
/// says I installs and starts it here (a local provider); <see cref="Installed"/> says its program is already there.
/// </summary>
public sealed record AiSourceState(IAiModelSource Source, AiModelSourceStatus? Status, IReadOnlyList<AiLocalModel> Models, string? Error, bool Installable = false, bool Installed = false);

/// <summary>A row of the source list: the source's name, address and state, and a mark when the chat uses it.</summary>
public sealed record AiSourceRow(AiSourceState State, bool Active)
{
    public override string ToString()
    {
        string status = State.Error ?? (State.Status is { Reachable: true } reachable
            ? (string.IsNullOrEmpty(reachable.Version) ? "running" : $"running, version {reachable.Version}")
            : "not running");
        string open = AiEndpoint.IsUnencryptedRemote(State.Source.BaseUrl) ? " (http!)" : string.Empty;
        return $"{State.Source.Name,-10} {State.Source.Address,-28} {status}{open}{(Active ? " *" : string.Empty)}";
    }
}

/// <summary>
/// A model row of the highlighted source: a model it holds (<see cref="Local"/> set) or one it offers to download
/// (<see cref="Local"/> null), with the chat's model marked.
/// </summary>
public sealed record AiModelRow(IAiModelSource Source, string Name, AiLocalModel? Local, bool Active)
{
    public override string ToString()
    {
        List<string> tags = [];
        if (Active)
        {
            tags.Add("active");
        }

        if (Local?.Loaded == true)
        {
            tags.Add("loaded");
        }

        if (Local is null)
        {
            tags.Add("not downloaded");
        }

        string size = Local is { SizeBytes: > 0 } held ? FormatSize(held.SizeBytes) : string.Empty;
        return $"{Name,-36} {size,9}  {string.Join(" ", tags)}";
    }

    public static string FormatSize(long bytes) =>
        bytes >= 1024L * 1024 * 1024
            ? $"{bytes / (1024.0 * 1024 * 1024):0.0} GB"
            : $"{bytes / (1024.0 * 1024):0} MB";
}

/// <summary>
/// Ctrl+F2: the model sources (the local Ollama server and llama.cpp, and the configured remote endpoints), the models of the
/// highlighted source and the models it offers to download. Enter makes the highlighted model the chat's model; I installs and
/// starts a local provider that is not running; D downloads the model named in the box, Del asks and deletes, L and U load and
/// unload. Every request runs on its own task and lands in <see cref="Tick"/>.
/// </summary>
public sealed class AiModelsModel : ObservableModel, IDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ListingTimeout = TimeSpan.FromSeconds(10);

    private readonly IAiModelSelection _selection;
    private readonly AiChatModel _chat;
    private readonly IReadOnlyList<IAiModelSource> _sources;
    private readonly IAiProviderInstaller _installer;
    private readonly CancellationTokenSource _cancellation = new();
    private IReadOnlyList<AiSourceState> _states = [];
    private IReadOnlyList<AiSourceRow> _sourceRows = [];
    private AiSourceRow? _currentSource;
    private IReadOnlyList<AiModelRow> _rows = [];
    private AiModelRow? _current;
    private string _status = string.Empty;
    private string _modelEmptyText = string.Empty;
    private string _sourceEmptyText = string.Empty;
    private string _modelDetail = string.Empty;
    private string _activeLine = string.Empty;
    private string _availableLine = string.Empty;
    private string _detailsLine = string.Empty;
    private string _sessionLine = string.Empty;
    private string? _shown;
    private bool _loaded;
    private AiModelRow? _deleting;
    private Task<IReadOnlyList<AiSourceState>>? _listing;
    private Task<string>? _action;
    private volatile string _progressLine = string.Empty;
    private long _lastRead;

    public AiModelsModel(IAiModelSelection selection, AiChatModel chat, IEnumerable<IAiModelSource> sources, IAiProviderInstaller installer)
    {
        _selection = selection;
        _chat = chat;
        _sources = [.. sources];
        _installer = installer;
        RefreshHeader();
        Read();
    }

    /// <summary>The chat's active model and the source it comes from.</summary>
    public string ActiveLine { get => _activeLine; private set => Set(ref _activeLine, value); }

    /// <summary>Whether the chat's model answers, and the model's information the chat reports.</summary>
    public string AvailableLine { get => _availableLine; private set => Set(ref _availableLine, value); }

    /// <summary>The active model's parameter size, family, quantization, format and size, as its source reports them.</summary>
    public string DetailsLine { get => _detailsLine; private set => Set(ref _detailsLine, value); }

    /// <summary>The chat's message count and whether it is thinking.</summary>
    public string SessionLine { get => _sessionLine; private set => Set(ref _sessionLine, value); }

    /// <summary>The sources, one row each.</summary>
    public IReadOnlyList<AiSourceRow> Sources
    {
        get => _sourceRows;
        private set
        {
            _sourceRows = value;
            OnPropertyChanged(nameof(Sources));
        }
    }

    /// <summary>The source the model list shows.</summary>
    public AiSourceRow? CurrentSource
    {
        get => _currentSource;
        set
        {
            if (value?.State.Source.Name == _currentSource?.State.Source.Name)
            {
                return;
            }

            _currentSource = value;
            OnPropertyChanged(nameof(CurrentSource));
            RebuildRows(null);
        }
    }

    /// <summary>The models of the highlighted source: the ones it holds, then the ones it offers to download.</summary>
    public IReadOnlyList<AiModelRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public AiModelRow? Current
    {
        get => _current;
        set
        {
            _current = value;
            OnPropertyChanged(nameof(Current));
            RefreshNotes();
        }
    }

    /// <summary>The text the model list shows when it has no rows: why it is empty or unusable.</summary>
    public string ModelEmptyText { get => _modelEmptyText; private set => Set(ref _modelEmptyText, value); }

    /// <summary>The text the source list shows when it has no rows.</summary>
    public string SourceEmptyText { get => _sourceEmptyText; private set => Set(ref _sourceEmptyText, value); }

    /// <summary>The highlighted model's name and whether it is downloaded and loaded.</summary>
    public string ModelDetail { get => _modelDetail; private set => Set(ref _modelDetail, value); }

    /// <summary>Says a line in the status line, as an action's refusal does.</summary>
    public void Say(string text) => Status = text;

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
        if (row.Local is null)
        {
            Status = $"Download {row.Name} first.";
            return;
        }
        var source = row.Source;
        _selection.Activate(new AiModelChoice(source.Name, source.Provider, source.BaseUrl, row.Name, source.ApiKeyEnvVar));
        // What was known was about the old model: the prompt bar asks again.
        _chat.IsAvailable = false;
        _chat.ModelInfo = AiChatModel.CheckingModelInfo;
        RefreshHeader();
        Status = $"The chat now uses {row.Name}.";
        Read();
    }

    /// <summary>
    /// I: installs the highlighted local provider when its program is missing, and starts its server. The models it holds are
    /// listed once it answers, and Enter then selects one. A remote source, or a provider that cannot run here, is refused.
    /// </summary>
    public void Install()
    {
        if (_currentSource?.State is not { } state)
        {
            Status = UiText.Get("AiManager.NoneSelected", "No model is selected.");
            return;
        }

        string name = state.Source.Name;
        if (!state.Installable)
        {
            Status = $"{name} is not a local provider that can be installed here.";
            return;
        }

        Run($"Installing {name}…", $"{name} is installed and running.",
            token => _installer.InstallAsync(name, new Progress<string>(line => _progressLine = line), token));
    }

    /// <summary>D: the highlighted model when its source offers it and it is not held; null when a name must be asked for.</summary>
    public string? HighlightedDownload() => _current is { Local: null, Source.CanManageModels: true } row ? row.Name : null;

    /// <summary>Downloads the named model from the highlighted source, or the first that manages models.</summary>
    public void StartDownload(string name)
    {
        name = name.Trim();
        if (name.Length == 0)
        {
            return;
        }
        var source = _currentSource?.State.Source is { CanManageModels: true } chosen ? chosen : _sources.FirstOrDefault(each => each.CanManageModels);
        if (source is null)
        {
            Status = UiText.Get("AiManager.NoDownloadSource", "No source can download models.");
            return;
        }
        Run(string.Format(UiText.Get("AiManager.Downloading", "Downloading {0}…"), name),
            string.Format(UiText.Get("AiManager.Downloaded", "{0} is downloaded."), name),
            token => source.PullModelAsync(name, null, token));
    }

    public void SetLoaded(bool loaded)
    {
        if (Manageable() is not { } row)
        {
            return;
        }
        var name = row.Name;
        Run(loaded ? $"Loading {name}…" : $"Unloading {name}…", loaded ? $"Loaded {name}." : $"Unloaded {name}.",
            token => loaded ? row.Source.LoadModelAsync(name, token) : row.Source.UnloadModelAsync(name, token));
    }

    public void AskDelete()
    {
        if (Manageable() is { } row)
        {
            _deleting = row;
            Status = $"Delete {row.Name} from {row.Source.Name}? (y/n)";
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
            Run($"Deleting {row.Name}…", $"Deleted {row.Name}.", token => row.Source.DeleteModelAsync(row.Name, token));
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
        else if (_action is not null && _progressLine is { Length: > 0 } progress)
        {
            // An install reports each step here; the worker only writes the field, the model is read on the idle tick.
            Status = progress;
        }
        if (_listing is { IsCompleted: true } listed)
        {
            _listing = null;
            if (listed.IsCompletedSuccessfully)
            {
                _loaded = true;
                _states = listed.Result;
            }
        }
        else if (_listing is null && Environment.TickCount64 - _lastRead >= PollInterval.TotalMilliseconds)
        {
            Read();
        }

        string signature = Signature();
        if (signature != _shown)
        {
            _shown = signature;
            Rebuild();
        }
        RefreshHeader();
        RefreshNotes();
    }

    /// <summary>What the lists show: every source's state and models, and the chat's model. A change rebuilds the lists.</summary>
    private string Signature()
    {
        var active = _selection.Active;
        var sb = new StringBuilder(_loaded ? "loaded" : "reading");
        foreach (var state in _states)
        {
            sb.Append('\n').Append(state.Source.Name).Append('|').Append(state.Source.Address).Append('|')
                .Append(state.Status?.Reachable).Append('|').Append(state.Status?.Version).Append('|').Append(state.Error)
                .Append('|').Append(state.Installable).Append('|').Append(state.Installed);
            foreach (var model in state.Models)
            {
                sb.Append("\n  ").Append(model.Name).Append('|').Append(model.SizeBytes).Append('|').Append(model.Loaded).Append('|').Append(model.Details);
            }
        }
        return sb.Append("\nactive|").Append(active.SourceName).Append('|').Append(active.ModelId).ToString();
    }

    /// <summary>Rebuilds the source list and the model list, keeping the highlighted source and model when they are still there.</summary>
    private void Rebuild()
    {
        var active = _selection.Active;
        var keepSource = _currentSource?.State.Source.Name;
        var keepModel = _current?.Name;
        var rows = _states.Select(state => new AiSourceRow(state, state.Source.Name == active.SourceName)).ToList();
        Sources = rows;
        _currentSource = rows.FirstOrDefault(row => row.State.Source.Name == keepSource) ?? rows.FirstOrDefault();
        OnPropertyChanged(nameof(CurrentSource));
        RebuildRows(keepModel);
    }

    private void RebuildRows(string? keepModel)
    {
        var active = _selection.Active;
        if (_currentSource is { } source)
        {
            Rows = RowsFor(source.State, active);
        }
        else
        {
            Rows = [];
        }
        Current = Rows.FirstOrDefault(row => row.Name == keepModel) ?? Rows.FirstOrDefault();
    }

    /// <summary>The models the source holds, then the models it offers that it does not hold yet.</summary>
    private static List<AiModelRow> RowsFor(AiSourceState state, AiModelChoice active)
    {
        bool isActiveSource = state.Source.Name == active.SourceName;
        List<AiModelRow> rows = [];
        foreach (var local in state.Models)
        {
            rows.Add(new AiModelRow(state.Source, local.Name, local, isActiveSource && local.Name == active.ModelId));
        }

        foreach (var name in state.Source.SuggestedModels)
        {
            if (!state.Models.Any(local => SameModel(local.Name, name)))
            {
                rows.Add(new AiModelRow(state.Source, name, null, isActiveSource && SameModel(name, active.ModelId)));
            }
        }

        return rows;
    }

    /// <summary>Whether two names are the same model, by Ollama's naming: a name without a tag means <c>:latest</c>.</summary>
    private static bool SameModel(string a, string b) => string.Equals(WithTag(a), WithTag(b), StringComparison.Ordinal);

    private static string WithTag(string name) => name.Contains(':') ? name : name + ":latest";

    /// <summary>Writes the header rows: the active model, whether the chat is available, the model's details and the chat's session.</summary>
    private void RefreshHeader()
    {
        AiModelChoice active = _selection.Active;
        ActiveLine = Row("Active", $"{active.ModelId}  ({active.SourceName}, {active.BaseUrl})");
        string warning = AiEndpoint.IsUnencryptedRemote(active.BaseUrl)
            ? "  " + UiText.Get("AiManager.PlainHttp", "Warning: plain http, so a key can be read on the way.")
            : string.Empty;
        AvailableLine = Row("Available", (_chat.IsAvailable ? "Yes" : "No") + "  " + _chat.ModelInfo + warning);
        DetailsLine = Row("Model Details", DescribeDetails());
        int messages = _chat.History.Count;
        int user = _chat.History.Count(message => message.Role == "user");
        int assistant = _chat.History.Count(message => message.Role == "assistant");
        SessionLine = Row("Session", $"{messages} ({user} user, {assistant} assistant)  Thinking: {(_chat.IsThinking ? "Yes" : "No")}");
    }

    /// <summary>A label column of fixed width, then the value.</summary>
    private static string Row(string label, string value) => " " + label.PadRight(12) + ": " + value;

    /// <summary>The details of the active model as its source reports them, or why there are none.</summary>
    private string DescribeDetails()
    {
        const string unavailable = "  Not available — the server is unreachable or does not report them.";
        if (!_loaded)
        {
            return "  Loading from the model server…";
        }

        var active = _selection.Active;
        var local = _states.FirstOrDefault(state => state.Source.Name == active.SourceName)?.Models.FirstOrDefault(model => model.Name == active.ModelId);
        if (local is null)
        {
            return unavailable;
        }

        List<string> parts = [];
        if (!string.IsNullOrEmpty(local.Details))
        {
            parts.Add(local.Details);
        }

        if (local.SizeBytes > 0)
        {
            parts.Add(AiModelRow.FormatSize(local.SizeBytes));
        }

        return parts.Count == 0 ? unavailable : string.Join(", ", parts);
    }

    /// <summary>The empty texts of the two lists and the detail line of the highlighted model.</summary>
    private void RefreshNotes()
    {
        SourceEmptyText = _sources.Count == 0
            ? " No model source is set up. Ollama is always listed; remote endpoints come from AI:Sources."
            : _loaded ? string.Empty : " Reading the model sources…";
        ModelEmptyText = ModelEmptyTextFor(_currentSource);
        ModelDetail = _current is { } row
            ? $" {row.Name}: {(row.Local is null ? "not downloaded" : row.Local.Loaded ? "loaded" : "not loaded")}"
            : string.Empty;
    }

    private string ModelEmptyTextFor(AiSourceRow? row)
    {
        if (_sources.Count == 0)
        {
            return string.Empty;
        }

        if (!_loaded)
        {
            return " Reading the model sources…";
        }

        if (row is null)
        {
            return string.Empty;
        }

        var state = row.State;
        if (state.Error is not null)
        {
            return " " + state.Error;
        }

        if (state.Status is not { Reachable: true })
        {
            if (state.Installable && !state.Installed)
            {
                return $" {state.Source.Name} is not installed. Press I to install and start it.";
            }

            if (state.Installable)
            {
                return $" {state.Source.Name} is installed but does not answer at {state.Source.Address}. Press I to start it.";
            }

            return $" {state.Source.Name} does not answer at {state.Source.Address}. Start it, then press F5.";
        }

        return state.Source.CanManageModels
            ? " The server holds no models. Download one with D."
            : " The endpoint lists no models.";
    }

    public void Dispose()
    {
        _cancellation.Cancel();
        _cancellation.Dispose();
    }

    private AiModelRow? Manageable()
    {
        if (_current is not { } row)
        {
            return null;
        }
        if (!row.Source.CanManageModels)
        {
            Status = $"{row.Source.Name} only lists its models.";
            return null;
        }
        if (row.Local is null)
        {
            Status = $"{row.Name} is not downloaded.";
            return null;
        }
        return row;
    }

    private void Run(string running, string finished, Func<CancellationToken, Task> action)
    {
        if (_action is not null)
        {
            return;
        }
        Status = running;
        _progressLine = string.Empty;
        var token = _cancellation.Token;
        _action = Task.Run(async () =>
        {
            await action(token);
            return finished;
        }, token);
    }

    private async Task<IReadOnlyList<AiSourceState>> ListAsync(CancellationToken token)
    {
        List<AiSourceState> states = [];
        foreach (var source in _sources)
        {
            AiSourceState state = await ReadSourceAsync(source, token);
            // Read here, on the listing task: the installer looks at the disk, which the idle tick must not do.
            bool installable = _installer.CanInstall(source.Name);
            states.Add(state with { Installable = installable, Installed = installable && await _installer.IsInstalledAsync(source.Name, token) });
        }
        return states;
    }

    private static async Task<AiSourceState> ReadSourceAsync(IAiModelSource source, CancellationToken token)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(ListingTimeout);
        try
        {
            var status = await source.GetStatusAsync(limit.Token);
            IReadOnlyList<AiLocalModel> models = status.Reachable ? await source.ListModelsAsync(limit.Token) : [];
            return new AiSourceState(source, status, models, null);
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            return new AiSourceState(source, null, [], limit.IsCancellationRequested ? "no answer in time" : exception.Message);
        }
    }
}
