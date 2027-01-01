using System.Collections.Concurrent;
using System.Globalization;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;
using iTerminal.Application.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

/// <summary>The scripts the Object Explorer writes into a query window, as SSMS's "Script … as" menu does.</summary>
public enum SqlScriptKind
{
    Select,
    Create,
    Insert,
    Update,
    Delete,
    Drop,
    Execute,
}

/// <summary>One query window: its SQL, and what its last run produced (the results, the messages, or a plan).</summary>
public sealed class SqlQueryWindow(string title, string text = "")
{
    public string Title { get; set; } = title;

    public string Text { get; set; } = text;

    /// <summary>The file the window was opened from or saved to, or null for a new window.</summary>
    public string? Path { get; set; }

    public List<SqlBatchResult> Results { get; } = [];

    public List<string> Messages { get; } = [];

    /// <summary>The estimated plan of the last F6, shown instead of the results until the next run.</summary>
    public List<string> Plan { get; } = [];

    public bool ShowsPlan { get; set; }

    /// <summary>Whether a run of this window is going on.</summary>
    public bool IsRunning { get; set; }
}

/// <summary>
/// The SQL studio: the saved connections and the one open connection, the Object Explorer over it, and the query windows. Work on
/// the server runs on a background task, one call at a time on the connection; what it produces is posted back and applied by
/// <see cref="Tick"/> from the idle pass, so the dialog's controls are only touched from its own thread.
/// </summary>
public sealed class SqlStudioModel : ObservableModel, IDisposable
{
    public const string Keys = "F5 run  Shift+F5 cancel  F6 plan  F7 new window  F8 close  Ctrl+PgUp/PgDn switch  Ctrl+Space complete";

    public const string MoreKeys = "F9 connect  F10 disconnect  F11 export results  F12 history  Enter expand  s c i u d x e script  Esc close";

    /// <summary>The connections the explorer lists, saved in the settings table.</summary>
    private readonly ISettingsService _settings;
    private readonly SqlQueryHistory _history;
    private readonly Func<SqlConnectionProfile, string?, CancellationToken, Task<ISqlDatabase>> _open;
    private readonly ConcurrentQueue<Action> _posted = new();
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly List<SqlQueryWindow> _windows = [];
    private readonly List<SqlExplorerNode> _roots = [];
    private SqlSessionState? _session;
    private CancellationTokenSource? _run;
    private int _active;
    private bool _showHistory;
    private string _status = "F9 connects to SQL Server or SQLite.";
    private IReadOnlyList<SqlExplorerRow> _rows = [];
    private IReadOnlyList<string> _resultLines = [];
    private IReadOnlyList<string> _messageLines = [];
    private SqlExplorerRow? _row;
    private bool _disposed;

    /// <summary>The connection the explorer shows as open: its database, the engine, and the database the session is on.</summary>
    private sealed class SqlSessionState(SqlConnectionProfile profile, ISqlDatabase database, string currentDatabase)
    {
        public SqlConnectionProfile Profile { get; } = profile;

        public ISqlDatabase Database { get; } = database;

        public string CurrentDatabase { get; set; } = currentDatabase;
    }

    public SqlStudioModel(ISettingsService settings, SqlQueryHistory history, Func<SqlConnectionProfile, string?, CancellationToken, Task<ISqlDatabase>>? open = null)
    {
        _settings = settings;
        _history = history;
        _open = open ?? ((profile, password, token) => SqlDatabaseFactory.OpenAsync(profile, password, token));
        _windows.Add(new SqlQueryWindow("Query 1"));
        foreach (SqlConnectionProfile profile in SqlConnectionProfiles.Decode(settings.Get(SqlConnectionProfiles.SettingsKey)))
        {
            _roots.Add(NewConnectionNode(profile));
        }

        RebuildRows();
        RefreshLines();
    }

    public IReadOnlyList<SqlConnectionProfile> Profiles => _roots.Select(root => root.Profile!).ToList();

    public IReadOnlyList<SqlExplorerRow> Rows { get => _rows; private set => Set(ref _rows, value); }

    /// <summary>The explorer row the cursor is on (two-way with the list).</summary>
    public SqlExplorerRow? Row { get => _row; set => Set(ref _row, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public string ConnectionLabel => _session is null
        ? "Not connected"
        : $"{_session.Profile.Label}  {_session.CurrentDatabase}  {_session.Database.Provider}";

    /// <summary>The query windows as a tab line: the active one is marked, and a running one has a star.</summary>
    public string WindowTabs => string.Join("   ", _windows.Select((window, i) =>
        $"{(i == _active ? "[" : " ")}{window.Title}{(window.IsRunning ? " *" : string.Empty)}{(i == _active ? "]" : " ")}"));

    public SqlQueryWindow ActiveWindow => _windows[_active];

    public IReadOnlyList<string> ResultLines { get => _resultLines; private set => Set(ref _resultLines, value); }

    public IReadOnlyList<string> MessageLines { get => _messageLines; private set => Set(ref _messageLines, value); }

    /// <summary>Whether the lower pane shows the query history instead of the messages (F12).</summary>
    public bool ShowsHistory => _showHistory;

    /// <summary>Whether the open connection is still running a batch or a load.</summary>
    public bool IsBusy => _run is not null;

    /// <summary>The SQL of the active window, as the editor holds it.</summary>
    public string ActiveText => ActiveWindow.Text;

    private SqlCompletionSchema _completionSchema = SqlCompletionSchema.Empty;

    /// <summary>The tables, views and columns the query editor completes from. Empty until a database is listed; read on the dialog's thread.</summary>
    public SqlCompletionSchema CompletionSchema => _completionSchema;

    public void SetActiveText(string text) => ActiveWindow.Text = text;

    // ---------------------------------------------------------------- the connections

    private SqlExplorerNode NewConnectionNode(SqlConnectionProfile profile) =>
        new(SqlNodeKind.Connection, profile.Label, parent: null) { Profile = profile, Expandable = true };

    /// <summary>Saves a connection, replacing one of the same name; it is listed in the explorer until it is removed.</summary>
    public void SaveProfile(SqlConnectionProfile profile)
    {
        int at = _roots.FindIndex(root => root.Profile!.Label.Equals(profile.Label, StringComparison.OrdinalIgnoreCase));
        if (at >= 0) _roots[at] = NewConnectionNode(profile);
        else _roots.Add(NewConnectionNode(profile));
        _settings.Set(SqlConnectionProfiles.SettingsKey, SqlConnectionProfiles.Encode(Profiles));
        RebuildRows();
    }

    /// <summary>Connects with a profile and a password (the password is kept only for this session). The explorer lists the databases.</summary>
    public void Connect(SqlConnectionProfile profile, string? password)
    {
        Status = $"Connecting to {profile.Label}…";
        Start(async token =>
        {
            ISqlDatabase database = await _open(profile, password, token);
            try
            {
                IReadOnlyList<string> databases = await OnGateAsync(database, token, db => db.ListDatabasesAsync(token));
                string current = databases.FirstOrDefault(name => name.Equals(profile.Database, StringComparison.OrdinalIgnoreCase))
                    ?? databases.FirstOrDefault() ?? profile.Database;
                Post(() =>
                {
                    DisconnectNow();
                    _session = new SqlSessionState(profile, database, current);
                    SaveProfile(profile);
                    var root = _roots.First(node => node.Profile!.Label.Equals(profile.Label, StringComparison.OrdinalIgnoreCase));
                    root.Expanded = true;
                    root.Loaded = true;
                    root.Children.Clear();
                    foreach (string name in databases)
                    {
                        root.Children.Add(new SqlExplorerNode(SqlNodeKind.Database, name, root) { Expandable = true, Database = name });
                    }

                    Status = $"Connected to {profile.Label}.";
                    RebuildRows();
                });
            }
            catch
            {
                await database.DisposeAsync();
                throw;
            }
        }, $"Could not connect to {profile.Label}");
    }

    /// <summary>Closes the open connection. Its query windows stay, and a run that is going on is cancelled.</summary>
    public void Disconnect()
    {
        CancelRun();
        DisconnectNow();
        foreach (SqlExplorerNode root in _roots)
        {
            root.Children.Clear();
            root.Expanded = false;
            root.Loaded = false;
        }

        Status = "Disconnected.";
        RebuildRows();
    }

    private void DisconnectNow()
    {
        if (_session is null) return;
        var old = _session;
        _session = null;
        _completionSchema = SqlCompletionSchema.Empty;
        _ = old.Database.DisposeAsync().AsTask();
    }

    // ---------------------------------------------------------------- the explorer

    /// <summary>Expands or collapses a row. The first expand of a row loads its children from the server.</summary>
    public void Toggle(SqlExplorerRow? row)
    {
        if (row is null || !row.Node.Expandable) return;
        SqlExplorerNode node = row.Node;
        if (node.Expanded)
        {
            node.Expanded = false;
            RebuildRows();
            return;
        }

        node.Expanded = true;
        if (!node.Loaded)
        {
            node.Loaded = true;
            Load(node);
        }

        RebuildRows();
    }

    /// <summary>Reloads a row's children (F5 on the explorer, and after a change the user made elsewhere).</summary>
    public void Refresh(SqlExplorerRow? row)
    {
        if (row is null || !row.Node.Expandable) return;
        row.Node.Children.Clear();
        row.Node.Loaded = true;
        row.Node.Expanded = true;
        Load(row.Node);
        RebuildRows();
    }

    private void Load(SqlExplorerNode node)
    {
        switch (node.Kind)
        {
            case SqlNodeKind.Database:
                LoadDatabase(node);
                break;
            case SqlNodeKind.Object:
                LoadObjectDetails(node);
                break;
        }
    }

    private void LoadDatabase(SqlExplorerNode database)
    {
        if (_session is null) return;
        SqlSessionState session = _session;
        Start(async token =>
        {
            IReadOnlyList<SqlObject> items = await OnGateAsync(session.Database, token, async db =>
            {
                if (!session.CurrentDatabase.Equals(database.Text, StringComparison.OrdinalIgnoreCase))
                {
                    await db.ChangeDatabaseAsync(database.Text, token);
                    session.CurrentDatabase = database.Text;
                }

                return await db.ListObjectsAsync(token);
            });
            var groups = new List<SqlExplorerNode>();
            foreach ((SqlObjectKind kind, string title) in new[] { (SqlObjectKind.Table, "Tables"), (SqlObjectKind.View, "Views"), (SqlObjectKind.Procedure, "Stored Procedures"), (SqlObjectKind.Function, "Functions") })
            {
                var members = items.Where(item => item.Kind == kind).ToList();
                if (members.Count == 0) continue;
                var group = new SqlExplorerNode(SqlNodeKind.Group, $"{title} ({members.Count})", database) { Expandable = true, Expanded = false, Database = database.Text };
                foreach (SqlObject item in members)
                {
                    group.Children.Add(new SqlExplorerNode(SqlNodeKind.Object, item.Name, group)
                    {
                        Item = item,
                        Database = database.Text,
                        Expandable = kind is SqlObjectKind.Table or SqlObjectKind.View,
                    });
                }

                groups.Add(group);
            }

            Post(() =>
            {
                database.Children.Clear();
                database.Children.AddRange(groups.Count == 0 ? [new SqlExplorerNode(SqlNodeKind.Note, "(no objects)", database)] : groups);
                database.Loaded = true;
                RebuildRows();
            });
            await LoadCompletionSchemaAsync(session, items, token);
        }, $"Could not list the objects of {database.Text}");
    }

    /// <summary>
    /// Reads the columns of the tables and views the query editor completes from. It runs after the explorer has its list, one
    /// table at a time, so the server is never held for long. A table that cannot be read is left out; the rest still complete.
    /// </summary>
    private async Task LoadCompletionSchemaAsync(SqlSessionState session, IReadOnlyList<SqlObject> items, CancellationToken token)
    {
        IReadOnlyList<SqlObject> objects = items.Where(item => item.Kind is SqlObjectKind.Table or SqlObjectKind.View).ToList();
        var columns = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (SqlObject item in objects.Take(SqlCompletionSchema.MaxObjects))
        {
            token.ThrowIfCancellationRequested();
            try
            {
                IReadOnlyList<SqlColumn> found = await OnGateAsync(session.Database, token, db => db.ListColumnsAsync(item, token));
                IReadOnlyList<string> names = found.Select(column => column.Name).ToList();
                columns[item.Name] = names;
                columns[item.FullName] = names;
            }
            catch (Exception exception) when (exception is not OperationCanceledException and not OutOfMemoryException)
            {
                // Left out of completion; the other tables still complete.
            }
        }

        var schema = new SqlCompletionSchema(objects.Select(item => item.Name).ToList(), columns);
        Post(() =>
        {
            // A schema read for a connection that has since gone is not kept.
            if (ReferenceEquals(_session, session))
            {
                _completionSchema = schema;
            }
        });
    }

    private void LoadObjectDetails(SqlExplorerNode table)
    {
        if (_session is null || table.Item is null) return;
        SqlSessionState session = _session;
        SqlObject item = table.Item;
        Start(async token =>
        {
            var details = await OnGateAsync(session.Database, token, async db =>
            {
                var columns = await db.ListColumnsAsync(item, token);
                var indexes = item.Kind == SqlObjectKind.Table ? await db.ListIndexesAsync(item, token) : [];
                var keys = item.Kind == SqlObjectKind.Table ? await db.ListForeignKeysAsync(item, token) : [];
                return (columns, indexes, keys);
            });
            var children = new List<SqlExplorerNode>();
            children.Add(Group(table, $"Columns ({details.columns.Count})", details.columns.Select(column => (SqlNodeKind.Column,
                $"{column.Name}  {column.DataType}{(column.IsNullable ? " NULL" : " NOT NULL")}{(column.IsPrimaryKey ? "  PK" : string.Empty)}"))));
            if (details.indexes.Count > 0)
            {
                children.Add(Group(table, $"Indexes ({details.indexes.Count})", details.indexes.Select(index => (SqlNodeKind.Index,
                    $"{index.Name}  ({string.Join(", ", index.Columns)}){(index.IsPrimaryKey ? "  PRIMARY KEY" : index.IsUnique ? "  UNIQUE" : string.Empty)}"))));
            }

            if (details.keys.Count > 0)
            {
                children.Add(Group(table, $"Foreign keys ({details.keys.Count})", details.keys.Select(key => (SqlNodeKind.ForeignKey,
                    $"{key.Name}  ({string.Join(", ", key.Columns)}) -> {key.ReferencedTable} ({string.Join(", ", key.ReferencedColumns)})"))));
            }

            Post(() =>
            {
                table.Children.Clear();
                table.Children.AddRange(children);
                table.Loaded = true;
                RebuildRows();
            });
        }, $"Could not read {item.FullName}");
    }

    private static SqlExplorerNode Group(SqlExplorerNode parent, string title, IEnumerable<(SqlNodeKind Kind, string Text)> members)
    {
        var group = new SqlExplorerNode(SqlNodeKind.Group, title, parent) { Expandable = true, Expanded = true, Loaded = true, Database = parent.Database };
        foreach ((SqlNodeKind kind, string text) in members)
        {
            group.Children.Add(new SqlExplorerNode(kind, text, group) { Database = parent.Database });
        }

        return group;
    }

    /// <summary>
    /// The script an explorer row writes into a new query window: a SELECT, the CREATE of a table, or the templates and the DROP.
    /// A procedure or function is executed, and a table or a view is selected.
    /// </summary>
    public void Script(SqlExplorerRow? row, SqlScriptKind kind)
    {
        SqlExplorerNode? node = row?.Node;
        if (_session is null || node is null || node.Item is null) return;
        SqlSessionState session = _session;
        SqlObject item = node.Item;
        string database = node.Database;
        Start(async token =>
        {
            var (columns, indexes, keys, definition) = await OnGateAsync(session.Database, token, async db =>
            {
                if (!session.CurrentDatabase.Equals(database, StringComparison.OrdinalIgnoreCase))
                {
                    await db.ChangeDatabaseAsync(database, token);
                    session.CurrentDatabase = database;
                }

                var cols = item.Kind is SqlObjectKind.Table or SqlObjectKind.View ? await db.ListColumnsAsync(item, token) : [];
                var idx = kind == SqlScriptKind.Create && item.Kind == SqlObjectKind.Table ? await db.ListIndexesAsync(item, token) : [];
                var fks = kind == SqlScriptKind.Create && item.Kind == SqlObjectKind.Table ? await db.ListForeignKeysAsync(item, token) : [];
                var text = kind == SqlScriptKind.Create && item.Kind != SqlObjectKind.Table ? await db.GetDefinitionAsync(item, token) : string.Empty;
                return (cols, idx, fks, text);
            });
            var builder = new SqlScriptBuilder(session.Database.Provider);
            string text = kind switch
            {
                SqlScriptKind.Select => builder.SelectTop(item),
                SqlScriptKind.Create => item.Kind == SqlObjectKind.Table
                    ? builder.CreateTable(item, columns, indexes, keys)
                    : definition,
                SqlScriptKind.Insert => builder.Insert(item, columns),
                SqlScriptKind.Update => builder.Update(item, columns),
                SqlScriptKind.Delete => builder.Delete(item, columns),
                SqlScriptKind.Drop => builder.Drop(item),
                _ => builder.Execute(item),
            };
            Post(() => OpenWindow(item.FullName, text));
        }, $"Could not script {item.FullName}");
    }

    private void OpenWindow(string title, string text)
    {
        var window = new SqlQueryWindow(title, text);
        _windows.Add(window);
        _active = _windows.Count - 1;
        RebuildRows();
        RefreshLines();
        Status = $"Opened {title}.";
    }

    // ---------------------------------------------------------------- the query windows

    public void NewWindow()
    {
        _windows.Add(new SqlQueryWindow($"Query {_windows.Count + 1}"));
        _active = _windows.Count - 1;
        RefreshLines();
    }

    /// <summary>Closes the active window, keeping at least one. A run in that window is cancelled.</summary>
    public void CloseActiveWindow()
    {
        if (ActiveWindow.IsRunning) CancelRun();
        if (_windows.Count == 1)
        {
            ActiveWindow.Text = string.Empty;
            ActiveWindow.Results.Clear();
            ActiveWindow.Messages.Clear();
            RefreshLines();
            return;
        }

        _windows.RemoveAt(_active);
        _active = Math.Min(_active, _windows.Count - 1);
        RefreshLines();
    }

    public void SwitchWindow(int step)
    {
        _active = (_active + step + _windows.Count) % _windows.Count;
        RefreshLines();
    }

    public void ToggleHistory()
    {
        _showHistory = !_showHistory;
        RefreshLines();
    }

    // ---------------------------------------------------------------- running SQL

    /// <summary>
    /// Runs the batches of <paramref name="text"/> in order, as SSMS does: a batch with an error is reported and the next one runs.
    /// <paramref name="firstLine"/> is the script line the text starts on, so an error names the line of the whole script.
    /// </summary>
    public void Execute(string text, int firstLine = 1)
    {
        if (_session is null)
        {
            Status = "Connect first (F9).";
            return;
        }

        if (_run is not null)
        {
            Status = "A batch is already running. Shift+F5 cancels it.";
            return;
        }

        IReadOnlyList<SqlBatch> batches = SqlBatchSplitter.Split(text)
            .Select(batch => batch with { StartLine = batch.StartLine + firstLine - 1 })
            .ToList();
        if (batches.Count == 0)
        {
            Status = "Nothing to run.";
            return;
        }

        SqlQueryWindow window = ActiveWindow;
        SqlSessionState session = _session;
        window.Results.Clear();
        window.Messages.Clear();
        window.ShowsPlan = false;
        window.IsRunning = true;
        var run = new CancellationTokenSource();
        _run = run;
        RefreshLines();
        Status = $"Running {batches.Sum(batch => batch.Repeat)} batch(es)…";
        Start(async token =>
        {
            int failed = 0;
            foreach (SqlBatch batch in batches)
            {
                for (int repeat = 0; repeat < batch.Repeat && !token.IsCancellationRequested; repeat++)
                {
                    SqlBatchResult result = await OnGateAsync(session.Database, token, db => db.ExecuteBatchAsync(batch, token));
                    if (!result.Succeeded) failed++;
                    Post(() => ReportBatch(window, session, result));
                }
            }

            Post(() =>
            {
                window.IsRunning = false;
                _run = null;
                run.Dispose();
                Status = failed == 0 ? "Batches completed." : $"Batches completed with {failed} error(s).";
                RefreshLines();
            });
        }, "The run stopped");
    }

    /// <summary>Estimates the plan of the first batch of <paramref name="text"/> (F6). The batch is not run.</summary>
    public void ExecutionPlan(string text, int firstLine = 1)
    {
        if (_session is null)
        {
            Status = "Connect first (F9).";
            return;
        }

        SqlBatch? batch = SqlBatchSplitter.Split(text).Select(b => b with { StartLine = b.StartLine + firstLine - 1 }).FirstOrDefault();
        if (batch is null) return;
        SqlQueryWindow window = ActiveWindow;
        SqlSessionState session = _session;
        Start(async token =>
        {
            IReadOnlyList<string> plan = await OnGateAsync(session.Database, token, db => db.ExecutionPlanAsync(batch, token));
            Post(() =>
            {
                window.Plan.Clear();
                window.Plan.AddRange(plan);
                window.ShowsPlan = true;
                Status = "Estimated plan of the first batch.";
                RefreshLines();
            });
        }, "The plan is not available");
    }

    public void CancelRun()
    {
        if (_run is null) return;
        _run.Cancel();
        Status = "Cancelling…";
    }

    private void ReportBatch(SqlQueryWindow window, SqlSessionState session, SqlBatchResult result)
    {
        window.Results.Add(result);
        window.Messages.Add($"-- batch at line {result.StartLine}");
        foreach (SqlMessage message in result.Messages)
        {
            window.Messages.Add(message.Text);
        }

        if (result.Error is not null)
        {
            window.Messages.Add(result.ErrorLine is { } line ? $"Msg: line {line}: {result.Error}" : $"Msg: {result.Error}");
        }
        else if (result.RowsAffected >= 0)
        {
            window.Messages.Add($"({result.RowsAffected} row(s) affected)");
        }

        window.Messages.Add($"Completed in {result.Elapsed.TotalMilliseconds.ToString("0", CultureInfo.InvariantCulture)} ms");
        int rows = result.ResultSets.Sum(set => set.Rows.Count);
        _history.Add(new SqlHistoryEntry(DateTimeOffset.Now, session.Profile.Label, session.CurrentDatabase, result.Text, result.Succeeded, rows, result.Elapsed));
        RefreshLines();
    }

    /// <summary>Writes the result sets of the active window's last run as CSV files in <paramref name="folder"/>; returns the files.</summary>
    public void ExportResults(string folder)
    {
        SqlQueryWindow window = ActiveWindow;
        var sets = window.Results.SelectMany(result => result.ResultSets).ToList();
        if (sets.Count == 0)
        {
            Status = "No results to export.";
            return;
        }

        Start(async token =>
        {
            Directory.CreateDirectory(folder);
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            var files = new List<string>();
            for (int i = 0; i < sets.Count; i++)
            {
                string path = System.IO.Path.Combine(folder, $"results-{stamp}-{i + 1}.csv");
                await File.WriteAllTextAsync(path, SqlCsvWriter.Write(sets[i]), token);
                files.Add(path);
            }

            Post(() => Status = $"Exported {files.Count} result set(s) to {folder}.");
        }, "The export failed");
    }

    // ---------------------------------------------------------------- the background plumbing

    /// <summary>Runs one server call with the connection to itself: the calls of one connection never overlap.</summary>
    private async Task<T> OnGateAsync<T>(ISqlDatabase database, CancellationToken token, Func<ISqlDatabase, Task<T>> work)
    {
        await _gate.WaitAsync(token);
        try
        {
            return await work(database);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Starts work on a background task. A failure is shown in the status line, never thrown into the dialog.</summary>
    private void Start(Func<CancellationToken, Task> work, string failure)
    {
        CancellationToken token = _run?.Token ?? CancellationToken.None;
        _ = Task.Run(async () =>
        {
            try
            {
                await work(token);
            }
            catch (OperationCanceledException)
            {
                Post(() => Status = "Cancelled.");
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                string message = exception.Message;
                Post(() => Status = $"{failure}: {message}");
            }
        });
    }

    private void Post(Action action) => _posted.Enqueue(action);

    /// <summary>Applies what background work has produced. Called from the dialog's idle pass.</summary>
    public void Tick()
    {
        bool changed = false;
        while (_posted.TryDequeue(out Action? action))
        {
            action();
            changed = true;
        }

        if (changed)
        {
            OnPropertyChanged(nameof(ConnectionLabel));
            OnPropertyChanged(nameof(WindowTabs));
        }
    }

    private void RebuildRows()
    {
        Rows = SqlExplorerFlattener.Flatten(_roots);
        OnPropertyChanged(nameof(ConnectionLabel));
    }

    private void RefreshLines()
    {
        SqlQueryWindow window = ActiveWindow;
        if (_showHistory)
        {
            ResultLines = window.ShowsPlan ? window.Plan.ToList() : [];
            MessageLines = _history.Entries().Select(entry =>
                $"{entry.At:HH:mm:ss}  {(entry.Succeeded ? "ok " : "ERR")}  {entry.RowCount,6} rows  {entry.Elapsed.TotalMilliseconds,6:0} ms  {entry.Connection}/{entry.Database}  {Flat(entry.Text)}")
                .ToList();
        }
        else
        {
            ResultLines = window.ShowsPlan
                ? window.Plan.ToList()
                : window.Results.SelectMany(result => new[] { $"-- batch at line {result.StartLine}" }
                    .Concat(result.ResultSets.SelectMany(set => SqlGridText.Lines(set).Append(string.Empty))))
                    .ToList();
            MessageLines = window.Messages.ToList();
        }

        OnPropertyChanged(nameof(WindowTabs));
    }

    private static string Flat(string text)
    {
        string line = text.ReplaceLineEndings(" ").Trim();
        return line.Length > 80 ? line[..79] + "…" : line;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        CancelRun();
        DisconnectNow();
        _gate.Dispose();
    }
}
