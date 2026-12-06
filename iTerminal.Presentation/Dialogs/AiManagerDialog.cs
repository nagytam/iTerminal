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
using iConsole.Services;
using iTerminal.Application.AI;
using iTerminal.Presentation.Controls;

namespace iTerminal.Presentation.Dialogs;

/// <summary>
/// The local AI models: the model sources (each Ollama server configured in <c>AI</c>) above, and the models the
/// highlighted source holds below, with whether each is loaded into memory. L (or Enter, or the Load button) loads
/// the highlighted model and U (or the Unload button) unloads it at once; the models stay on disk either way.
/// F5 reads the sources again, and they are read every few seconds while the dialog is open, because a server can
/// be started or stopped outside this program.
/// <list type="bullet">
/// <item>Every request to a source runs on a background task. A worker only stores its answer under a lock;
/// <see cref="OnIdle"/> applies it on the UI thread, and a listing that was overtaken by a newer one is dropped.</item>
/// <item>A listing gives up after <see cref="ListingTimeout"/>, so a server that accepts a connection and never
/// answers cannot hold the list open for good.</item>
/// <item>The dialog has no text box, so the letter keys are commands, never typed text.</item>
/// </list>
/// </summary>
public class AiManagerDialog : Dialog
{
    /// <summary>How often the sources are read again while the dialog is open.</summary>
    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

    /// <summary>How long one listing of a source may take before it is reported as failed.</summary>
    public static readonly TimeSpan ListingTimeout = TimeSpan.FromSeconds(10);

    private const int SourceRows = 3;

    private readonly IReadOnlyList<IAiModelSource> _sources;
    private readonly ConcurrentObservableCollection<SourceState> _sourceRows = [];
    private readonly ConcurrentObservableCollection<AiLocalModel> _modelRows = [];
    private readonly Label _sourcesLabel;
    private readonly Label _modelsLabel;
    private readonly ListBox<SourceState> _sourceList;
    private readonly ListBox<AiLocalModel> _modelList;
    private readonly ScrollBar _scrollBar;
    private readonly InfoLines _details;
    private readonly Button _loadButton;
    private readonly Button _unloadButton;
    private readonly CloseButton _closeButton;

    // Written by background tasks under _gate, read by OnIdle.
    private readonly object _gate = new();
    private long _latestRequest;
    private (long Request, IReadOnlyList<SourceState> Sources)? _listed;
    private (string Message, bool IsError)? _finished;
    private volatile bool _listingInFlight;

    // Touched on the UI thread only.
    private bool _loaded;
    private string _status = string.Empty;
    private bool _statusIsError;
    private bool _isBusy;
    private DateTime _nextPoll = DateTime.UtcNow;
    private string? _shownSource;
    private string _shownDetails = string.Empty;

    public AiManagerDialog(IEnumerable<IAiModelSource> sources, IThemeService themeService)
        : base(nameof(AiManagerDialog), themeService)
    {
        _sources = sources.ToList();
        Title = UiText.Get("Dialog.AiManager", "AI manager");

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
        _loadButton = new Button(UiText.Get("AiManager.Load", "Load"), new ActionCommand(UiText.Get("AiManager.Load", "Load"), () => RequestModelAction(load: true)), themeService);
        _unloadButton = new Button(UiText.Get("AiManager.Unload", "Unload"), new ActionCommand(UiText.Get("AiManager.Unload", "Unload"), () => RequestModelAction(load: false)), themeService);
        _closeButton = new CloseButton(themeService);

        AddControl(_sourcesLabel);
        AddControl(_sourceList);
        AddControl(_modelsLabel);
        AddControl(_modelList);
        AddControl(_scrollBar);
        AddControl(_details);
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

    /// <summary>The line of text the dialog shows under the lists, for a test to read.</summary>
    public string DetailsText => _details.Text;

    /// <summary>The last status line.</summary>
    public string Status => _status;

    /// <summary>The load or unload started last; it exists so a test can wait for it.</summary>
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

        if (!_isBusy && !_listingInFlight && DateTime.UtcNow >= _nextPoll)
        {
            RequestListing();
        }

        if (SourceName() != _shownSource)
        {
            RebuildModels(null);
        }

        UpdateEmptyTexts();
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
        return new ListItem<SourceState>(state)
        {
            Value = $"{state.Source.Name,-10} {state.Source.Address,-28} {status}",
            IsEnabled = true,
        };
    }

    private ListItem<AiLocalModel> TransformModel(AiLocalModel model, CancellationToken cancellationToken)
    {
        string loaded = model.Loaded ? UiText.Get("AiManager.Loaded", "loaded") : string.Empty;
        return new ListItem<AiLocalModel>(model)
        {
            Value = $"{model.Name,-36} {FormatSize(model.SizeBytes),9}  {loaded}",
            IsEnabled = true,
        };
    }

    internal static string FormatSize(long bytes) =>
        bytes >= 1024L * 1024 * 1024
            ? $"{bytes / (1024.0 * 1024 * 1024):0.0} GB"
            : $"{bytes / (1024.0 * 1024):0} MB";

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
            _sourceList.EmptyText = UiText.Get("AiManager.NoSources", " No model source is set up. Ollama is the source when AI:Provider is Ollama.");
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

        return UiText.Get("AiManager.NoModels", " The server holds no models. Download one with: ollama pull <name>");
    }

    // ---- actions --------------------------------------------------------------------------------

    /// <summary>Loads or unloads the highlighted model on the highlighted source, one request at a time.</summary>
    private void RequestModelAction(bool load)
    {
        if (SelectedSource is not { } source || SelectedModel is not { } model)
        {
            SetStatus(UiText.Get("AiManager.NoneSelected", "No model is selected."), isError: true);
            return;
        }

        if (_isBusy)
        {
            SetStatus(UiText.Get("AiManager.Busy", "Still working on the last request."), isError: true);
            return;
        }

        _isBusy = true;
        SetStatus(string.Format(load
            ? UiText.Get("AiManager.Loading", "Loading {0}…")
            : UiText.Get("AiManager.Unloading", "Unloading {0}…"), model.Name), isError: false);

        IAiModelSource target = source.Source;
        PendingOperation = Task.Run(async () =>
        {
            try
            {
                if (load)
                {
                    await target.LoadModelAsync(model.Name, CancellationToken.None);
                }
                else
                {
                    await target.UnloadModelAsync(model.Name, CancellationToken.None);
                }

                lock (_gate)
                {
                    _finished = (string.Format(load
                        ? UiText.Get("AiManager.LoadDone", "{0} is loaded.")
                        : UiText.Get("AiManager.UnloadDone", "{0} is unloaded."), model.Name), false);
                }
            }
            catch (Exception exception)
            {
                lock (_gate)
                {
                    _finished = (string.Format(UiText.Get("AiManager.Failed", "{0} failed: {1}"), model.Name, exception.Message), true);
                }
            }
        });
    }

    private void ApplyFinishedAction()
    {
        (string Message, bool IsError)? finished;
        lock (_gate)
        {
            finished = _finished;
            _finished = null;
        }

        if (finished is not { } outcome)
        {
            return;
        }

        _isBusy = false;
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
            new(_isBusy ? " Working..." : string.Empty),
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
        _sourcesLabel.Position = new Position(1, 1);
        _sourcesLabel.ViewSize = new Size(width, 1);

        _sourceList.Position = new Position(1, 2);
        _sourceList.ViewSize = new Size(width, SourceRows);
        _sourceList.ScrollableModel.ViewSize = _sourceList.ViewSize;

        _modelsLabel.Position = new Position(1, 2 + SourceRows + 1);
        _modelsLabel.ViewSize = new Size(width, 1);

        var modelsTop = 2 + SourceRows + 2;
        var modelsHeight = Math.Max(1, ViewSize.Height - modelsTop - 8);
        _modelList.Position = new Position(1, modelsTop);
        _modelList.ViewSize = new Size(Math.Max(1, width - 1), modelsHeight);
        _modelList.ScrollableModel.ViewSize = _modelList.ViewSize;

        _scrollBar.Position = new Position(ViewSize.Width - 1, modelsTop);
        _scrollBar.ViewSize = new Size(1, modelsHeight);

        _details.Position = new Position(2, ViewSize.Height - 7);
        _details.ViewSize = new Size(Math.Max(1, ViewSize.Width - 4), 3);

        var half = Math.Max(1, width / 2);
        _loadButton.Position = new Position(1, ViewSize.Height - 4);
        _loadButton.ViewSize = new Size(half, 1);
        _unloadButton.Position = new Position(1 + half + 1, ViewSize.Height - 4);
        _unloadButton.ViewSize = new Size(Math.Max(1, width - half - 1), 1);

        _closeButton.Position = new Position(1, ViewSize.Height - 2);
        _closeButton.ViewSize = new Size(width, 1);
        base.OnInitializeLayout();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter / L", UiText.Get("DialogHint.LoadModel", "Load"));
        yield return ("U", UiText.Get("DialogHint.UnloadModel", "Unload"));
        yield return ("F5", UiText.Get("DialogHint.RefreshModels", "Refresh"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        // Esc is claimed by the Dialog before any of this runs, so it still closes the dialog.
        if (keyEvent.ConsoleKey == ConsoleKey.F5 && !keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift)
        {
            SetStatus(UiText.Get("AiManager.Refreshing", "Refreshing…"), isError: false);
            RequestListing();
            return true;
        }

        if (keyEvent.ConsoleKey == ConsoleKey.Enter && !keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift)
        {
            RequestModelAction(load: true);
            return true;
        }

        if (!keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift && keyEvent.KeyPressType == KeyPressType.Down)
        {
            switch (char.ToUpperInvariant(keyEvent.KeyChar))
            {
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
}
