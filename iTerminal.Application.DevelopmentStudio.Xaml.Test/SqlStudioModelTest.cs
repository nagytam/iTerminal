using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;
using iTerminal.Application.DevelopmentStudio.Xaml.Models;
using Microsoft.Data.Sqlite;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Test;

/// <summary>The SQL studio's model, over a real SQLite file. Its background work is waited for by ticking the model, as the dialog's idle pass does.</summary>
[TestClass]
public class SqlStudioModelTest
{
    private string _folder = string.Empty;
    private string _database = string.Empty;
    private SqlStudioModel _model = null!;
    private ManagerSettings _settings = null!;
    private SqlQueryHistory _history = null!;

    [TestInitialize]
    public void Setup()
    {
        _folder = Path.Combine(Path.GetTempPath(), "sqlstudio_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        _database = Path.Combine(_folder, "shop.db");
        using (var connection = new SqliteConnection("Data Source=" + _database + ";Mode=ReadWriteCreate"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "CREATE TABLE Customers (Id INTEGER PRIMARY KEY, Name TEXT); INSERT INTO Customers (Name) VALUES ('Ann');";
            command.ExecuteNonQuery();
        }

        _settings = new ManagerSettings();
        _history = new SqlQueryHistory();
        _model = new SqlStudioModel(_settings, _history);
    }

    [TestCleanup]
    public void Teardown()
    {
        _model.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, recursive: true);
    }

    private static SqlConnectionProfile Profile(string path) => new("Shop", SqlProvider.Sqlite, Database: path);

    /// <summary>Ticks the model until the condition holds, or fails after a few seconds.</summary>
    private void WaitUntil(Func<bool> condition, string what)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            _model.Tick();
            if (condition()) return;
            Thread.Sleep(20);
        }

        Assert.Fail("Timed out waiting for: " + what + " (status: " + _model.Status + ")");
    }

    private SqlExplorerRow RowNamed(string fragment) => _model.Rows.First(row => row.Display.Contains(fragment, StringComparison.Ordinal));

    [TestMethod]
    public void ConnectingListsTheDatabase_AndSavesTheConnectionWithoutItsPassword()
    {
        _model.Connect(Profile(_database), null);

        WaitUntil(() => _model.Rows.Any(row => row.Node.Kind == SqlNodeKind.Database), "the database row");
        StringAssert.Contains(_settings.Values[SqlConnectionProfiles.SettingsKey], "shop.db");
        Assert.IsFalse(_settings.Values[SqlConnectionProfiles.SettingsKey].Contains("password", StringComparison.OrdinalIgnoreCase));
        StringAssert.Contains(_model.ConnectionLabel, "Sqlite");
    }

    [TestMethod]
    public void ExpandingTheDatabase_ListsItsTablesAndTheirColumns()
    {
        _model.Connect(Profile(_database), null);
        WaitUntil(() => _model.Rows.Any(row => row.Node.Kind == SqlNodeKind.Database), "the database row");
        _model.Toggle(RowNamed("main"));
        WaitUntil(() => _model.Rows.Any(row => row.Display.Contains("Tables (1)", StringComparison.Ordinal)), "the Tables group");
        _model.Toggle(RowNamed("Tables (1)"));
        WaitUntil(() => _model.Rows.Any(row => row.Node.Kind == SqlNodeKind.Object && row.Node.Item?.Name == "Customers"), "the Customers table");
        _model.Toggle(RowNamed("Customers"));
        WaitUntil(() => _model.Rows.Any(row => row.Node.Kind == SqlNodeKind.Column && row.Display.Contains("Name", StringComparison.Ordinal)), "the columns");
    }

    [TestMethod]
    public void ExpandingTheDatabase_ReadsTheTablesAndColumnsForCompletion()
    {
        Assert.AreEqual(0, _model.CompletionSchema.Objects.Count, "nothing is read before a database is listed");

        _model.Connect(Profile(_database), null);
        WaitUntil(() => _model.Rows.Any(row => row.Node.Kind == SqlNodeKind.Database), "the database row");
        _model.Toggle(RowNamed("main"));
        WaitUntil(() => _model.CompletionSchema.Objects.Contains("Customers"), "the completion schema");

        CollectionAssert.Contains(_model.CompletionSchema.ColumnsOf("Customers").ToList(), "Name");
        CollectionAssert.Contains(_model.CompletionSchema.ColumnsOf("customers").ToList(), "Id", "the lookup ignores case");
    }

    [TestMethod]
    public void Disconnecting_ClearsTheCompletionSchema()
    {
        _model.Connect(Profile(_database), null);
        WaitUntil(() => _model.Rows.Any(row => row.Node.Kind == SqlNodeKind.Database), "the database row");
        _model.Toggle(RowNamed("main"));
        WaitUntil(() => _model.CompletionSchema.Objects.Contains("Customers"), "the completion schema");

        _model.Disconnect();

        Assert.AreEqual(0, _model.CompletionSchema.Objects.Count);
    }

    [TestMethod]
    public void ARunReturnsTheResultsAndWritesTheMessages()
    {
        _model.Connect(Profile(_database), null);
        WaitUntil(() => _model.Rows.Any(row => row.Node.Kind == SqlNodeKind.Database), "the database row");

        _model.Execute("SELECT Name FROM Customers;\nGO\nSELECT * FROM Missing;", 1);

        WaitUntil(() => !_model.IsBusy, "the run to finish");
        StringAssert.Contains(string.Join('\n', _model.ResultLines), "Ann");
        var messages = string.Join('\n', _model.MessageLines);
        StringAssert.Contains(messages, "-- batch at line 3");
        StringAssert.Contains(messages, "Msg: SQLite Error");
        Assert.AreEqual(2, _model.ActiveWindow.Results.Count);
        Assert.AreEqual(2, _history.Entries().Count);
    }

    [TestMethod]
    public void ScriptingATableOpensAQueryWindowWithTheSelect()
    {
        _model.Connect(Profile(_database), null);
        WaitUntil(() => _model.Rows.Any(row => row.Node.Kind == SqlNodeKind.Database), "the database row");
        _model.Toggle(RowNamed("main"));
        WaitUntil(() => _model.Rows.Any(row => row.Display.Contains("Tables (1)", StringComparison.Ordinal)), "the Tables group");
        _model.Toggle(RowNamed("Tables (1)"));
        WaitUntil(() => _model.Rows.Any(row => row.Node.Kind == SqlNodeKind.Object), "the table row");

        _model.Script(RowNamed("Customers"), SqlScriptKind.Select);

        WaitUntil(() => _model.ActiveWindow.Title == "main.Customers", "the new window");
        StringAssert.Contains(_model.ActiveWindow.Text, "SELECT * FROM \"Customers\" LIMIT 1000;");
    }

    [TestMethod]
    public void ExportingWritesTheResultSetsAsCsv()
    {
        _model.Connect(Profile(_database), null);
        WaitUntil(() => _model.Rows.Any(row => row.Node.Kind == SqlNodeKind.Database), "the database row");
        _model.Execute("SELECT Id, Name FROM Customers;", 1);
        WaitUntil(() => !_model.IsBusy, "the run to finish");

        string target = Path.Combine(_folder, "exports");
        _model.ExportResults(target);

        // The export writes the file on a background task and posts its status when every file is written. The file is open while it
        // is written, and Windows refuses to read it then, so the test waits for that status rather than for the file to exist.
        WaitUntil(() => _model.Status.StartsWith("Exported 1 result set", StringComparison.Ordinal), "the export to finish");
        string csv = File.ReadAllText(Directory.EnumerateFiles(target, "*.csv").First());
        Assert.AreEqual("Id,Name\r\n1,Ann\r\n", csv);
    }

    [TestMethod]
    public void TheWindowsAreKeptAndCanBeSwitched()
    {
        _model.NewWindow();
        _model.NewWindow();
        Assert.AreEqual(3, _model.WindowTabs.Split("   ").Length);

        _model.SwitchWindow(1);
        Assert.AreEqual("Query 1", _model.ActiveWindow.Title);

        _model.CloseActiveWindow();
        _model.CloseActiveWindow();
        _model.CloseActiveWindow();
        Assert.AreEqual(1, _model.WindowTabs.Split("   ").Length, "the last window is kept, emptied");
    }

    [TestMethod]
    public void ExecuteWithoutAConnectionSaysSo()
    {
        _model.Execute("SELECT 1;");

        Assert.AreEqual("Connect first (F9).", _model.Status);
        Assert.IsFalse(_model.IsBusy);
    }

    [TestMethod]
    public void TheExplorerFlattensOnlyTheExpandedChildren()
    {
        var root = new SqlExplorerNode(SqlNodeKind.Connection, "root") { Expandable = true, Expanded = false };
        root.Children.Add(new SqlExplorerNode(SqlNodeKind.Database, "child", root));

        Assert.AreEqual(1, SqlExplorerFlattener.Flatten([root]).Count);

        root.Expanded = true;
        var rows = SqlExplorerFlattener.Flatten([root]);
        Assert.AreEqual(2, rows.Count);
        Assert.AreEqual(1, rows[1].Depth);
        StringAssert.Contains(rows[0].Display, SqlExplorerFlattener.ExpandedGlyph);
    }

    [TestMethod]
    public void TheGridDrawsHeadersRulesRowsAndACountAndCutsLongCells()
    {
        var set = new SqlResultSet(["Id", "Note"], [new string?[] { "1", null }, new string?[] { "2", new string('x', 60) }]);

        var lines = SqlGridText.Lines(set);

        Assert.AreEqual("Id  Note", lines[0]);
        StringAssert.StartsWith(lines[1], "--");
        Assert.AreEqual("1   NULL", lines[2]);
        Assert.IsTrue(lines[3].EndsWith('…'), "a long cell is cut with an ellipsis");
        Assert.AreEqual("(2 rows)", lines[^1]);
    }
}
