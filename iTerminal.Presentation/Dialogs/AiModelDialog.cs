using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Controls.ScrollBar;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Model;
using iConsole.Prompts;
using iConsole.Services;
using iTerminal.Application.AI;
using iTerminal.Presentation.AI;
using iTerminal.Presentation.Controls;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace iTerminal.Presentation.Dialogs;

/// <summary>
/// The AI models: what the chat uses now, the model sources (the local Ollama server and each remote OpenAI-compatible
/// endpoint configured under <c>AI:Sources</c>), and the models the highlighted source holds.
/// <list type="bullet">
/// <item>Enter (or A) makes the highlighted model the chat's model; it is kept for the next start.</item>
/// <item>D downloads a model by name into the highlighted local source; Del deletes the highlighted model after a y/n
/// in the footer; L and U load and unload it. A remote source only lists its models and can be selected.</item>
/// <item>F5 reads the sources again, and they are read every few seconds while the dialog is open, because a server can
/// be started or stopped outside this program.</item>
/// </list>
/// <para>
/// Every request to a source or to the model server runs on a background task. A worker only stores its answer under a
/// lock; <see cref="OnIdle"/> applies it on the UI thread, and a listing that was overtaken by a newer one is dropped.
/// A listing gives up after <see cref="ListingTimeout"/>. The dialog has no text box for its keys, so letters are commands;
/// the download name is asked in a prompt.
/// </para>
/// </summary>
public class AiModelDialog : Dialog
{
    /// <summary>How often the sources are read again while the dialog is open.</summary>
    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

    /// <summary>How long one listing of a source may take before it is reported as failed.</summary>
    public static readonly TimeSpan ListingTimeout = TimeSpan.FromSeconds(10);

    private const int SourceRows = 3;
    private const int HeaderRows = 4;

    private readonly AiChatModel _chat;
    private readonly IAiModelSelection _selection;
    private readonly IReadOnlyList<IAiModelSource> _sources;
    private readonly IPromptService? _promptService;
    private readonly ConcurrentObservableCollection<SourceState> _sourceRows = [];
    private readonly ConcurrentObservableCollection<AiLocalModel> _modelRows = [];
    private readonly InfoLines _header;
    private readonly Label _sourcesLabel;
    private readonly Label _modelsLabel;
    private readonly ListBox<SourceState> _sourceList;
    private readonly ListBox<AiLocalModel> _modelList;
    private readonly ScrollBar _scrollBar;
    private readonly InfoLines _details;
    private readonly Button _activateButton;
    private readonly Button _downloadButton;
    private readonly Button _deleteButton;
    private readonly Button _loadButton;
    private readonly Button _unloadButton;
    private readonly CloseButton _closeButton;

    // Written by background tasks under _gate, read by OnIdle.
    private readonly object _gate = new();
    private long _latestRequest;
    private (long Request, IReadOnlyList<SourceState> Sources)? _listed;
    private (string Message, bool IsError)? _finished;
    private (IAiModelSource Source, string Model)? _requestedDownload;
    private (string Key, ModelDetails? Details)? _fetchedDetails;
    private string? _progress;
    private volatile bool _listingInFlight;
    private volatile bool _detailsInFlight;

    // Touched on the UI thread only.
    private bool _loaded;
    private string _status = string.Empty;
    private bool _statusIsError;
    private bool _isBusy;
    private (IAiModelSource Source, string Model)? _pendingDelete;
    private DateTime _nextPoll = DateTime.UtcNow;
    private string? _shownSource;
    private string _shownHeader = string.Empty;
    private string _shownDetails = string.Empty;
    private string? _detailsKey;
    private ModelDetails? _modelDetails;
    private bool _detailsKnown;

    public AiModelDialog(AiChatModel chat, IAiModelSelection selection, IEnumerable<IAiModelSource> sources, IPromptService? promptService, IThemeService themeService)
        : base(nameof(AiModelDialog), themeService)
    {
        _chat = chat;
        _selection = selection;
        _sources = sources.ToList();
        _promptService = promptService;
        Title = UiText.Get("Dialog.AiManager", "AI manager");

        _header = new InfoLines(themeService);
        _sourcesLabel = new Label(UiText.Get("AiManager.Sources", "Model sources"), themeService);
        _modelsLabel = new Label(UiText.Get("AiManager.Models", "Local models"), themeService);

        _sourceList = new ListBox<SourceState>(new ListBoxModel<SourceState>(_sourceRows) { TransformItem = TransformSource }, themeService)
        {
            EmptyText = ReadingText,
        };
        _modelList = new ListBox<AiLocalModel>(new ListBoxModel<AiLocalModel>(_modelRows) { TransformItem = TransformModel }, themeService)
        {
            EmptyText = ReadingText,
        };
        _scrollBar = new ScrollBar(themeService)
        {
            ScrollableModel = _modelList.ScrollableModel,
        };
        _details = new InfoLines(themeService);
        _activateButton = Action(UiText.Get("AiManager.Activate", "Activate"), () => ActivateSelected(), themeService);
        _downloadButton = Action(UiText.Get("AiManager.Download", "Download"), RequestDownload, themeService);
        _deleteButton = Action(UiText.Get("AiManager.Delete", "Delete"), RequestDelete, themeService);
        _loadButton = Action(UiText.Get("AiManager.Load", "Load"), () => RequestModelAction(load: true), themeService);
        _unloadButton = Action(UiText.Get("AiManager.Unload", "Unload"), () => RequestModelAction(load: false), themeService);
        _closeButton = new CloseButton(themeService);

        AddControl(_header);
        AddControl(_sourcesLabel);
        AddControl(_sourceList);
        AddControl(_modelsLabel);
        AddControl(_modelList);
        AddControl(_scrollBar);
        AddControl(_details);
        AddControl(_activateButton);
        AddControl(_downloadButton);
        AddControl(_deleteButton);
        AddControl(_loadButton);
        AddControl(_unloadButton);
        AddControl(_closeButton);
    }

    /// <summary>One source as it was last read: its status, its models, or why it could not be read.</summary>
    public sealed record SourceState(IAiModelSource Source, AiModelSourceStatus? Status, IReadOnlyList<AiLocalModel> Models, string? Error);

    private static string ReadingText => UiText.Get("AiManager.Reading", " Reading the model sources…");

    /// <summary>The source under the cursor, or null when there is none.</summary>
    public SourceState? SelectedSource
    {
        get
        {
            var items = _sourceList.ListModel.ListItems;
            var index = (int)_sourceList.ScrollableModel.CursorPosition.Y;
            return index >= 0 && index < items.Count ? items[index].Item : null;
        }
    }

    /// <summary>The model under the cursor, or null when the list is empty.</summary>
    public AiLocalModel? SelectedModel
    {
        get
        {
            var items = _modelList.ListModel.ListItems;
            var index = (int)_modelList.ScrollableModel.CursorPosition.Y;
            return index >= 0 && index < items.Count ? items[index].Item : null;
        }
    }

    /// <summary>The header lines (the active model, the chat's status, the model's details, the session), for a test to read.</summary>
    internal string HeaderText => _header.Text;

    /// <summary>The line of text the dialog shows under the lists, for a test to read.</summary>
    public string DetailsText => _details.Text;

    /// <summary>The last status line.</summary>
    public string Status => _status;

    /// <summary>The load, unload, activation, download or delete started last; it exists so a test can wait for it.</summary>
    public Task PendingOperation { get; private set; } = Task.CompletedTask;

    public override async Task ShowAsync()
    {
        await base.ShowAsync();
        RequestListing();
    }

    public override void OnIdle()
    {
        ApplyFinishedAction();
        ApplyListing();
        ApplyRequestedDownload();
        ApplyDetails();

        if (!_isBusy && !_listingInFlight && DateTime.UtcNow >= _nextPoll)
        {
            RequestListing();
        }

        if (SourceName() != _shownSource)
        {
            RebuildModels(null);
        }

        UpdateEmptyTexts();
        UpdateHeader();
        UpdateDetails();
        base.OnIdle();
    }

    private string? SourceName() => SelectedSource?.Source.Name;

    private ListItem<SourceState> TransformSource(SourceState state, CancellationToken cancellationToken)
    {
        string status = state.Error is not null
            ? state.Error
            : state.Status is { Reachable: true } reachable
                ? (string.IsNullOrEmpty(reachable.Version)
                    ? UiText.Get("AiManager.Running", "running")
                    : string.Format(UiText.Get("AiManager.RunningVersion", "running, version {0}"), reachable.Version))
                : UiText.Get("AiManager.NotRunning", "not running");
        string active = _selection.Active.SourceName == state.Source.Name ? " *" : string.Empty;
        return new ListItem<SourceState>(state)
        {
            Value = $"{state.Source.Name,-10} {state.Source.Address,-28} {status}{active}",
            IsEnabled = true,
        };
    }

    private ListItem<AiLocalModel> TransformModel(AiLocalModel model, CancellationToken cancellationToken)
    {
        AiModelChoice active = _selection.Active;
        string tags = string.Join(" ", new[]
        {
            IsActive(model) ? UiText.Get("AiManager.ActiveTag", "active") : string.Empty,
            model.Loaded ? UiText.Get("AiManager.Loaded", "loaded") : string.Empty,
        }.Where(tag => tag.Length > 0));
        string size = model.SizeBytes > 0 ? FormatSize(model.SizeBytes) : string.Empty;
        return new ListItem<AiLocalModel>(model)
        {
            Value = $"{model.Name,-36} {size,9}  {tags}",
            IsEnabled = true,
        };
    }

    /// <summary>Whether a model is the one the chat uses now: the active source's model with the same name.</summary>
    private bool IsActive(AiLocalModel model)
    {
        AiModelChoice active = _selection.Active;
        return SelectedSource is { } source && source.Source.Name == active.SourceName && model.Name == active.ModelId;
    }

    internal static string FormatSize(long bytes) =>
        bytes >= 1024L * 1024 * 1024
            ? $"{bytes / (1024.0 * 1024 * 1024):0.0} GB"
            : $"{bytes / (1024.0 * 1024):0} MB";

    // ---- header and details ---------------------------------------------------------------------

    /// <summary>A label column of fixed width, then the value.</summary>
    private static string Row(string key, string english, string value) => " " + UiText.Get(key, english).PadRight(12) + ": " + value;

    private void UpdateHeader()
    {
        AiModelChoice active = _selection.Active;
        string yes = UiText.Get("AiModel.Yes", "Yes");
        string no = UiText.Get("AiModel.No", "No");
        var sb = new StringBuilder();
        sb.AppendLine(Row("AiModel.Active", "Active", $"{active.ModelId}  ({active.SourceName}, {active.BaseUrl})"));
        sb.AppendLine(Row("AiModel.Available", "Available", (_chat.IsAvailable ? yes : no) + "  " + _chat.ModelInfo));
        sb.AppendLine(Row("AiModel.ModelDetails", "Details", DescribeDetails()));
        sb.AppendLine(Row("AiModel.Session", "Session", string.Format(UiText.Get("AiModel.MessagesValue", "{0} messages ({1} user, {2} assistant)"), _chat.History.Count, _chat.History.Count(m => m.Role == "user"), _chat.History.Count(m => m.Role == "assistant")) + "  " + UiText.Get("AiModel.Thinking", "Thinking") + ": " + (_chat.IsThinking ? yes : no)));

        string text = sb.ToString().TrimEnd();
        if (text != _shownHeader)
        {
            _shownHeader = text;
            _header.Lines = [.. text.Split(Environment.NewLine).Select(line => new InfoLines.Line(line))];
        }
    }

    private string DescribeDetails()
    {
        if (!_detailsKnown)
        {
            return UiText.Get("AiModel.Loading", "loading from the model server…");
        }

        if (_modelDetails is null)
        {
            return UiText.Get("AiModel.Unavailable", "not available — the server is unreachable or does not report them");
        }

        var parts = new List<string>();
        if (_modelDetails.ParameterSize is not null) parts.Add(_modelDetails.ParameterSize);
        if (_modelDetails.Family is not null) parts.Add(_modelDetails.Family);
        if (_modelDetails.Quantization is not null) parts.Add(_modelDetails.Quantization);
        if (_modelDetails.Format is not null) parts.Add(_modelDetails.Format);
        if (_modelDetails.SizeBytes is not null) parts.Add(FormatSize(_modelDetails.SizeBytes.Value));
        return parts.Count == 0 ? UiText.Get("AiModel.Unavailable", "not available — the server is unreachable or does not report them") : string.Join(", ", parts);
    }

    /// <summary>Asks the model server for the details of the active model when the active model changes.</summary>
    private void RequestDetails(AiModelChoice choice)
    {
        string key = choice.BaseUrl + "|" + choice.ModelId;
        if (key == _detailsKey || _detailsInFlight)
        {
            return;
        }

        _detailsKey = key;
        _detailsInFlight = true;
        _ = Task.Run(async () =>
        {
            try
            {
                ModelDetails? details = await FetchModelDetailsAsync(choice);
                lock (_gate)
                {
                    _fetchedDetails = (key, details);
                }
            }
            finally
            {
                _detailsInFlight = false;
            }
        });
    }

    private void ApplyDetails()
    {
        RequestDetails(_selection.Active);

        (string Key, ModelDetails? Details)? fetched;
        lock (_gate)
        {
            fetched = _fetchedDetails;
            _fetchedDetails = null;
        }

        if (fetched is { } answer && answer.Key == _detailsKey)
        {
            _modelDetails = answer.Details;
            _detailsKnown = true;
        }
    }

    // ---- listing --------------------------------------------------------------------------------

    /// <summary>Starts a background read of every source. A read already in flight is left to finish.</summary>
    private void RequestListing()
    {
        _nextPoll = DateTime.UtcNow + PollInterval;
        if (_listingInFlight)
        {
            return;
        }

        long request;
        lock (_gate)
        {
            request = ++_latestRequest;
        }

        _listingInFlight = true;
        _ = Task.Run(async () =>
        {
            try
            {
                List<SourceState> states = [];
                foreach (IAiModelSource source in _sources)
                {
                    states.Add(await ReadSourceAsync(source));
                }

                lock (_gate)
                {
                    _listed = (request, states);
                }
            }
            finally
            {
                _listingInFlight = false;
            }
        });
    }

    private static async Task<SourceState> ReadSourceAsync(IAiModelSource source)
    {
        using var timeout = new CancellationTokenSource(ListingTimeout);
        try
        {
            AiModelSourceStatus status = await source.GetStatusAsync(timeout.Token);
            IReadOnlyList<AiLocalModel> models = status.Reachable
                ? await source.ListModelsAsync(timeout.Token)
                : [];
            return new SourceState(source, status, models, null);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || timeout.IsCancellationRequested)
        {
            return new SourceState(source, null, [], exception is OperationCanceledException ? UiText.Get("AiManager.TimedOut", "no answer in time") : exception.Message);
        }
    }

    private void ApplyListing()
    {
        (long Request, IReadOnlyList<SourceState> Sources)? listed;
        lock (_gate)
        {
            listed = _listed;
            _listed = null;
        }

        if (listed is not { } answer || answer.Request != _latestRequest)
        {
            return;
        }

        _loaded = true;
        var selectedSource = SourceName();
        var selectedModel = SelectedModel?.Name;
        _sourceRows.ReplaceAll(answer.Sources.ToList());
        _sourceList.UpdateModel();
        RestoreSourceCursor(selectedSource);
        RebuildModels(selectedModel);
    }

    private void RestoreSourceCursor(string? name)
    {
        if (name is null)
        {
            return;
        }

        var index = _sourceList.ListModel.ListItems.ToList().FindIndex(item => item.Item.Source.Name == name);
        if (index >= 0)
        {
            _sourceList.ScrollableModel.CursorPosition = new Position(0, index);
        }
    }

    /// <summary>Shows the models of the highlighted source, keeping the cursor on <paramref name="keepModel"/> when it is still there.</summary>
    private void RebuildModels(string? keepModel)
    {
        SourceState? source = SelectedSource;
        _shownSource = source?.Source.Name;
        _modelRows.ReplaceAll(source?.Models.ToList() ?? []);
        _modelList.UpdateModel();

        if (keepModel is null)
        {
            _modelList.ScrollableModel.CursorPosition = new Position(0, 0);
            return;
        }

        var index = _modelList.ListModel.ListItems.ToList().FindIndex(item => item.Item.Name == keepModel);
        _modelList.ScrollableModel.CursorPosition = new Position(0, Math.Max(0, index));
    }

    private void UpdateEmptyTexts()
    {
        if (_sources.Count == 0)
        {
            _sourceList.EmptyText = UiText.Get("AiManager.NoSources", " No model source is set up. Ollama is always listed; remote endpoints come from AI:Sources.");
        }
        else
        {
            _sourceList.EmptyText = _loaded ? string.Empty : ReadingText;
        }

        _modelList.EmptyText = EmptyModelText();
    }

    private string EmptyModelText()
    {
        if (_sources.Count == 0)
        {
            return string.Empty;
        }

        if (!_loaded)
        {
            return ReadingText;
        }

        SourceState? source = SelectedSource;
        if (source is null)
        {
            return string.Empty;
        }

        if (source.Error is not null)
        {
            return " " + source.Error;
        }

        if (source.Status is not { Reachable: true })
        {
            return string.Format(UiText.Get("AiManager.NotRunningAt", " {0} does not answer at {1}. Start it, then press F5."), source.Source.Name, source.Source.Address);
        }

        return source.Source.CanManageModels
            ? UiText.Get("AiManager.NoModels", " The server holds no models. Download one with D.")
            : UiText.Get("AiManager.NoRemoteModels", " The endpoint lists no models.");
    }

    // ---- actions --------------------------------------------------------------------------------

    /// <summary>Makes the highlighted model the chat's model. The client is rebuilt and the choice is kept for the next start.</summary>
    private void ActivateSelected()
    {
        if (SelectedSource is not { } state || SelectedModel is not { } model)
        {
            SetStatus(UiText.Get("AiManager.NoneSelected", "No model is selected."), isError: true);
            return;
        }

        if (_isBusy)
        {
            SetStatus(UiText.Get("AiManager.Busy", "Still working on the last request."), isError: true);
            return;
        }

        IAiModelSource source = state.Source;
        var choice = new AiModelChoice(
            source.Name,
            source.CanManageModels ? AiProvider.Ollama : AiProvider.OpenAI,
            source.BaseUrl,
            model.Name,
            source.ApiKeyEnvVar);
        StartOperation(
            string.Format(UiText.Get("AiManager.Activating", "Activating {0}…"), model.Name),
            () =>
            {
                _selection.Activate(choice);
                return Task.CompletedTask;
            },
            string.Format(UiText.Get("AiManager.Activated", "{0} is the model the chat uses now."), model.Name),
            UiText.Get("AiManager.ActivateFailed", "Could not activate {0}: {1}"),
            model.Name);
    }

    /// <summary>Asks for the name of a model to download, then downloads it when the prompt is answered.</summary>
    private void RequestDownload()
    {
        if (SelectedSource is not { } state)
        {
            SetStatus(UiText.Get("AiManager.NoneSelected", "No model is selected."), isError: true);
            return;
        }

        if (!state.Source.CanManageModels)
        {
            SetStatus(string.Format(UiText.Get("AiManager.RemoteOnly", "{0} is a remote source: its models are only listed and selected here."), state.Source.Name), isError: true);
            return;
        }

        if (_isBusy)
        {
            SetStatus(UiText.Get("AiManager.Busy", "Still working on the last request."), isError: true);
            return;
        }

        if (_promptService is null)
        {
            SetStatus(UiText.Get("AiManager.NoPrompt", "A name cannot be asked for here."), isError: true);
            return;
        }

        IAiModelSource target = state.Source;
        _ = AskForDownloadAsync(target);
    }

    private async Task AskForDownloadAsync(IAiModelSource target)
    {
        string? name = await _promptService!.AskAsync(new TextPrompt<string>(UiText.Get("AiManager.DownloadQuestion", "Model to download, e.g. llama3.2")));
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        lock (_gate)
        {
            _requestedDownload = (target, name.Trim());
        }
    }

    private void ApplyRequestedDownload()
    {
        (IAiModelSource Source, string Model)? request;
        lock (_gate)
        {
            request = _requestedDownload;
            if (request is null || _isBusy)
            {
                return;
            }

            _requestedDownload = null;
        }

        IAiModelSource target = request.Value.Source;
        string model = request.Value.Model;
        StartOperation(
            string.Format(UiText.Get("AiManager.Downloading", "Downloading {0}…"), model),
            progress => target.PullModelAsync(model, progress, CancellationToken.None),
            string.Format(UiText.Get("AiManager.Downloaded", "{0} is downloaded."), model),
            UiText.Get("AiManager.DownloadFailed", "{0} failed: {1}"),
            model);
    }

    /// <summary>Asks for a y/n in the footer before the highlighted model is deleted from disk.</summary>
    private void RequestDelete()
    {
        if (SelectedSource is not { } state || SelectedModel is not { } model)
        {
            SetStatus(UiText.Get("AiManager.NoneSelected", "No model is selected."), isError: true);
            return;
        }

        if (!state.Source.CanManageModels)
        {
            SetStatus(string.Format(UiText.Get("AiManager.RemoteOnly", "{0} is a remote source: its models are only listed and selected here."), state.Source.Name), isError: true);
            return;
        }

        if (_isBusy)
        {
            SetStatus(UiText.Get("AiManager.Busy", "Still working on the last request."), isError: true);
            return;
        }

        _pendingDelete = (state.Source, model.Name);
        SetStatus(string.Format(UiText.Get("AiManager.ConfirmDelete", "Delete {0} from disk? y/n"), model.Name), isError: false);
    }

    private void ConfirmDelete((IAiModelSource Source, string Model) pending)
    {
        IAiModelSource target = pending.Source;
        string model = pending.Model;
        StartOperation(
            string.Format(UiText.Get("AiManager.Deleting", "Deleting {0}…"), model),
            () => target.DeleteModelAsync(model, CancellationToken.None),
            string.Format(UiText.Get("AiManager.Deleted", "{0} is deleted."), model),
            UiText.Get("AiManager.DeleteFailed", "Could not delete {0}: {1}"),
            model);
    }

    /// <summary>Loads or unloads the highlighted model on the highlighted source, one request at a time.</summary>
    private void RequestModelAction(bool load)
    {
        if (SelectedSource is not { } state || SelectedModel is not { } model)
        {
            SetStatus(UiText.Get("AiManager.NoneSelected", "No model is selected."), isError: true);
            return;
        }

        if (!state.Source.CanManageModels)
        {
            SetStatus(string.Format(UiText.Get("AiManager.RemoteOnly", "{0} is a remote source: its models are only listed and selected here."), state.Source.Name), isError: true);
            return;
        }

        if (_isBusy)
        {
            SetStatus(UiText.Get("AiManager.Busy", "Still working on the last request."), isError: true);
            return;
        }

        IAiModelSource target = state.Source;
        if (load)
        {
            StartOperation(
                string.Format(UiText.Get("AiManager.Loading", "Loading {0}…"), model.Name),
                () => target.LoadModelAsync(model.Name, CancellationToken.None),
                string.Format(UiText.Get("AiManager.LoadDone", "{0} is loaded."), model.Name),
                UiText.Get("AiManager.Failed", "{0} failed: {1}"),
                model.Name);
        }
        else
        {
            StartOperation(
                string.Format(UiText.Get("AiManager.Unloading", "Unloading {0}…"), model.Name),
                () => target.UnloadModelAsync(model.Name, CancellationToken.None),
                string.Format(UiText.Get("AiManager.UnloadDone", "{0} is unloaded."), model.Name),
                UiText.Get("AiManager.Failed", "{0} failed: {1}"),
                model.Name);
        }
    }

    /// <summary>Runs one action in the background. Its outcome is applied in <see cref="OnIdle"/>, which then reads the sources again.</summary>
    private void StartOperation(string startText, Func<Task> operation, string doneText, string failureFormat, string model) =>
        StartOperation(startText, _ => operation(), doneText, failureFormat, model);

    private void StartOperation(string startText, Func<IProgress<string>, Task> operation, string doneText, string failureFormat, string model)
    {
        _isBusy = true;
        SetStatus(startText, isError: false);
        PendingOperation = Task.Run(async () =>
        {
            try
            {
                await operation(new DelegateProgress(text =>
                {
                    lock (_gate)
                    {
                        _progress = text;
                    }
                }));
                lock (_gate)
                {
                    _finished = (doneText, false);
                }
            }
            catch (Exception exception)
            {
                lock (_gate)
                {
                    _finished = (string.Format(failureFormat, model, exception.Message), true);
                }
            }
        });
    }

    private void ApplyFinishedAction()
    {
        (string Message, bool IsError)? finished;
        string? progress;
        lock (_gate)
        {
            finished = _finished;
            _finished = null;
            progress = _progress;
        }

        if (_isBusy && progress is not null)
        {
            SetStatus(progress, isError: false);
        }

        if (finished is not { } outcome)
        {
            return;
        }

        _isBusy = false;
        lock (_gate)
        {
            _progress = null;
        }

        SetStatus(outcome.Message, outcome.IsError);
        RequestListing();
    }

    private void SetStatus(string text, bool isError)
    {
        _status = text;
        _statusIsError = isError;
    }

    private void UpdateDetails()
    {
        var lines = new List<InfoLines.Line>
        {
            new(SelectedModel is { } model ? $" {model.Name}: {(model.Loaded ? UiText.Get("AiManager.Loaded", "loaded") : UiText.Get("AiManager.NotLoaded", "not loaded"))}" : string.Empty),
            new(_status.Length > 0 ? " " + _status : string.Empty, _status.Length > 0 && _statusIsError ? Color.Red : Color.Green),
            new(_isBusy ? " " + UiText.Get("AiManager.Working", "Working...") : string.Empty),
        };

        var text = string.Join('\n', lines.Select(line => line.Text));
        if (text != _shownDetails)
        {
            _shownDetails = text;
            _details.Lines = lines;
        }
    }

    // ---- layout and keys ------------------------------------------------------------------------

    public override void OnInitializeLayout()
    {
        if (Parent != null)
        {
            CenterInParent(Parent.ViewSize * 0.8);
        }

        var width = Math.Max(1, ViewSize.Width - 2);
        var height = ViewSize.Height;

        _header.Position = new Position(1, 1);
        _header.ViewSize = new Size(width, HeaderRows);

        _sourcesLabel.Position = new Position(1, HeaderRows + 2);
        _sourcesLabel.ViewSize = new Size(width, 1);

        var sourcesTop = HeaderRows + 3;
        _sourceList.Position = new Position(1, sourcesTop);
        _sourceList.ViewSize = new Size(width, SourceRows);
        _sourceList.ScrollableModel.ViewSize = _sourceList.ViewSize;

        var modelsLabelTop = sourcesTop + SourceRows + 1;
        _modelsLabel.Position = new Position(1, modelsLabelTop);
        _modelsLabel.ViewSize = new Size(width, 1);

        var modelsTop = modelsLabelTop + 1;
        var modelsHeight = Math.Max(1, height - modelsTop - 9);
        _modelList.Position = new Position(1, modelsTop);
        _modelList.ViewSize = new Size(Math.Max(1, width - 1), modelsHeight);
        _modelList.ScrollableModel.ViewSize = _modelList.ViewSize;

        _scrollBar.Position = new Position(ViewSize.Width - 1, modelsTop);
        _scrollBar.ViewSize = new Size(1, modelsHeight);

        _details.Position = new Position(2, height - 7);
        _details.ViewSize = new Size(Math.Max(1, ViewSize.Width - 4), 2);

        var buttons = new[] { _activateButton, _downloadButton, _deleteButton, _loadButton, _unloadButton };
        var gap = 1;
        var buttonWidth = Math.Max(1, (width - gap * (buttons.Length - 1)) / buttons.Length);
        for (var index = 0; index < buttons.Length; index++)
        {
            buttons[index].Position = new Position(1 + index * (buttonWidth + gap), height - 4);
            buttons[index].ViewSize = new Size(buttonWidth, 1);
        }

        _closeButton.Position = new Position(1, height - 2);
        _closeButton.ViewSize = new Size(width, 1);
        base.OnInitializeLayout();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter / A", UiText.Get("DialogHint.ActivateModel", "Use this model"));
        yield return ("D", UiText.Get("DialogHint.DownloadModel", "Download"));
        yield return ("Del", UiText.Get("DialogHint.DeleteModel", "Delete"));
        yield return ("L", UiText.Get("DialogHint.LoadModel", "Load"));
        yield return ("U", UiText.Get("DialogHint.UnloadModel", "Unload"));
        yield return ("F5", UiText.Get("DialogHint.RefreshModels", "Refresh"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        // Esc is claimed by the Dialog before any of this runs, so it still closes the dialog.
        if (_pendingDelete is { } pending)
        {
            _pendingDelete = null;
            if (!keyEvent.Alt && !keyEvent.Control && char.ToUpperInvariant(keyEvent.KeyChar) == 'Y' && keyEvent.KeyPressType == KeyPressType.Down)
            {
                ConfirmDelete(pending);
            }
            else
            {
                SetStatus(UiText.Get("AiManager.DeleteCancelled", "Delete cancelled."), isError: false);
            }

            return true;
        }

        if (keyEvent.ConsoleKey == ConsoleKey.F5 && !keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift)
        {
            SetStatus(UiText.Get("AiManager.Refreshing", "Refreshing…"), isError: false);
            RequestListing();
            return true;
        }

        if (keyEvent.ConsoleKey == ConsoleKey.Enter && !keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift)
        {
            ActivateSelected();
            return true;
        }

        if (keyEvent.ConsoleKey == ConsoleKey.Delete && !keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift)
        {
            RequestDelete();
            return true;
        }

        if (!keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift && keyEvent.KeyPressType == KeyPressType.Down)
        {
            switch (char.ToUpperInvariant(keyEvent.KeyChar))
            {
                case 'A':
                    ActivateSelected();
                    return true;
                case 'D':
                    RequestDownload();
                    return true;
                case 'L':
                    RequestModelAction(load: true);
                    return true;
                case 'U':
                    RequestModelAction(load: false);
                    return true;
            }
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    private static Button Action(string title, Action action, IThemeService themeService) =>
        new(title, new ActionCommand(title, action), themeService);

    private static async Task<ModelDetails?> FetchModelDetailsAsync(AiModelChoice choice)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            var apiKey = string.IsNullOrEmpty(choice.ApiKeyEnvVar) ? null : Environment.GetEnvironmentVariable(choice.ApiKeyEnvVar);
            if (!string.IsNullOrEmpty(apiKey))
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            var response = await http.GetAsync(choice.BaseUrl.TrimEnd('/') + "/models");
            if (!response.IsSuccessStatusCode) return null;

            var body = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("data", out var data)) return null;

            foreach (var m in data.EnumerateArray())
            {
                var id = m.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
                if (!string.Equals(id, choice.ModelId, StringComparison.OrdinalIgnoreCase))
                    continue;

                var details = new ModelDetails();

                // Ollama enriches /v1/models entries with a nested "details" object
                if (m.TryGetProperty("details", out var det))
                {
                    details.Family = det.TryGetProperty("family", out var f) ? f.GetString() : null;
                    details.Quantization = det.TryGetProperty("quantization_level", out var q) ? q.GetString() : null;
                    details.Format = det.TryGetProperty("format", out var fmt) ? fmt.GetString() : null;
                    details.ParameterSize = det.TryGetProperty("parameter_size", out var ps) ? ps.GetString() : null;
                }

                if (m.TryGetProperty("size", out var sz) && sz.TryGetInt64(out var bytes))
                    details.SizeBytes = bytes;

                return details;
            }
        }
        catch { /* server unreachable or a provider that reports no details */ }

        return null;
    }

    /// <summary>A button's command: runs the action on the UI thread, as the dialog's own keys do.</summary>
    private sealed class ActionCommand(string title, Action action) : Command
    {
        public override string Title => title;

        public override string Description => title;

        public override Task ExecuteAsync(object? args)
        {
            action();
            return Task.CompletedTask;
        }
    }

    /// <summary>Reports progress text from a background task; the dialog applies it on the UI thread.</summary>
    private sealed class DelegateProgress(Action<string> report) : IProgress<string>
    {
        public void Report(string value) => report(value);
    }

    private sealed class ModelDetails
    {
        public string? Family { get; set; }
        public string? ParameterSize { get; set; }
        public string? Quantization { get; set; }
        public string? Format { get; set; }
        public long? SizeBytes { get; set; }
    }
}
