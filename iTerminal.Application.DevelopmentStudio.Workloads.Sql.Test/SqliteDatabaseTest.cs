using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;
using iTerminal.Application.DevelopmentStudio.Workloads.Testing;
using Microsoft.Data.Sqlite;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Test;

/// <summary>The SQLite engine against a real database file in the test's folder.</summary>
[TestClass]
public class SqliteDatabaseTest : WorkloadTestBase
{
    /// <summary>The file is made on an unpooled connection: a pooled one keeps the file open after it is disposed, and Windows will not delete the folder then.</summary>
    private string CreateDatabase()
    {
        string path = Path.Combine(CreateFolder("sqlite"), "shop.db");
        using var connection = new SqliteConnection("Data Source=" + path + ";Mode=ReadWriteCreate;Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE Customers (Id INTEGER PRIMARY KEY, Name TEXT NOT NULL);
            CREATE TABLE Orders (Id INTEGER PRIMARY KEY, Customer INTEGER REFERENCES Customers (Id), Total REAL);
            CREATE INDEX IX_Orders_Customer ON Orders (Customer);
            CREATE VIEW CustomerTotals AS SELECT c.Name, SUM(o.Total) AS Total FROM Customers c JOIN Orders o ON o.Customer = c.Id GROUP BY c.Name;
            INSERT INTO Customers (Name) VALUES ('Ann'), ('Bob');
            INSERT INTO Orders (Customer, Total) VALUES (1, 10.5), (2, 3);
            """;
        command.ExecuteNonQuery();
        return path;
    }

    private static async Task<ISqlDatabase> OpenAsync(string path) =>
        await SqlDatabaseFactory.OpenAsync(new SqlConnectionProfile("t", SqlProvider.Sqlite, Database: path), null, CancellationToken.None);

    [TestMethod]
    public async Task ListsTablesAndViews_NotTheSystemTables()
    {
        await using var database = await OpenAsync(CreateDatabase());

        var objects = await database.ListObjectsAsync(CancellationToken.None);

        CollectionAssert.AreEquivalent(
            new[] { "Customers", "Orders", "CustomerTotals" },
            objects.Select(item => item.Name).ToArray());
        Assert.AreEqual(SqlObjectKind.View, objects.Single(item => item.Name == "CustomerTotals").Kind);
    }

    [TestMethod]
    public async Task ReadsColumnsIndexesAndForeignKeys()
    {
        await using var database = await OpenAsync(CreateDatabase());
        var orders = new SqlObject("main", "Orders", SqlObjectKind.Table);

        var columns = await database.ListColumnsAsync(orders, CancellationToken.None);
        var indexes = await database.ListIndexesAsync(orders, CancellationToken.None);
        var keys = await database.ListForeignKeysAsync(orders, CancellationToken.None);

        Assert.AreEqual(3, columns.Count);
        Assert.IsTrue(columns.Single(column => column.Name == "Id").IsPrimaryKey);
        Assert.AreEqual("REAL", columns.Single(column => column.Name == "Total").DataType);
        Assert.IsTrue(indexes.Any(index => index.Name == "IX_Orders_Customer" && index.Columns.SequenceEqual(["Customer"])));
        Assert.AreEqual(1, keys.Count);
        Assert.AreEqual("Customers", keys[0].ReferencedTable);
        CollectionAssert.AreEqual(new[] { "Customer" }, keys[0].Columns.ToArray());
        CollectionAssert.AreEqual(new[] { "Id" }, keys[0].ReferencedColumns.ToArray());
    }

    [TestMethod]
    public async Task ABatchReturnsEachResultSetAndTheRowsItChanged()
    {
        await using var database = await OpenAsync(CreateDatabase());

        var result = await database.ExecuteBatchAsync(new SqlBatch(1, "SELECT Id, Name FROM Customers ORDER BY Id;\nSELECT COUNT(*) AS n FROM Orders;"), CancellationToken.None);

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(2, result.ResultSets.Count);
        CollectionAssert.AreEqual(new[] { "Id", "Name" }, result.ResultSets[0].Columns.ToArray());
        Assert.AreEqual("Ann", result.ResultSets[0].Rows[0][1]);
        Assert.AreEqual("2", result.ResultSets[1].Rows[0][0]);
    }

    [TestMethod]
    public async Task AWriteCountsTheRowsItChanged()
    {
        await using var database = await OpenAsync(CreateDatabase());

        var result = await database.ExecuteBatchAsync(new SqlBatch(4, "UPDATE Orders SET Total = 0;"), CancellationToken.None);

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(2, result.RowsAffected);
        Assert.AreEqual(4, result.StartLine);
    }

    [TestMethod]
    public async Task AnErrorIsReturnedInTheResult_AndTheConnectionStaysUsable()
    {
        await using var database = await OpenAsync(CreateDatabase());

        var failed = await database.ExecuteBatchAsync(new SqlBatch(1, "SELECT * FROM NoSuchTable;"), CancellationToken.None);
        var next = await database.ExecuteBatchAsync(new SqlBatch(2, "SELECT 1;"), CancellationToken.None);

        Assert.IsFalse(failed.Succeeded);
        StringAssert.Contains(failed.Error!, "NoSuchTable");
        Assert.IsTrue(next.Succeeded);
    }

    [TestMethod]
    public async Task TheExecutionPlanIsReadWithoutRunningTheBatch()
    {
        await using var database = await OpenAsync(CreateDatabase());

        var plan = await database.ExecutionPlanAsync(new SqlBatch(1, "DELETE FROM Orders;"), CancellationToken.None);
        var rows = await database.ExecuteBatchAsync(new SqlBatch(1, "SELECT COUNT(*) FROM Orders;"), CancellationToken.None);

        Assert.IsTrue(plan.Count > 0);
        Assert.AreEqual("2", rows.ResultSets[0].Rows[0][0], "the plan must not delete anything");
    }

    [TestMethod]
    public async Task TheDefinitionOfAViewIsItsCreateText()
    {
        await using var database = await OpenAsync(CreateDatabase());

        string text = await database.GetDefinitionAsync(new SqlObject("main", "CustomerTotals", SqlObjectKind.View), CancellationToken.None);

        StringAssert.StartsWith(text, "CREATE VIEW CustomerTotals");
    }

    [TestMethod]
    public async Task AMissingFileIsAnErrorAndIsNotCreated()
    {
        string path = Path.Combine(CreateFolder("sqlite"), "missing.db");

        await Assert.ThrowsExactlyAsync<SqliteException>(async () => await OpenAsync(path));
        Assert.IsFalse(File.Exists(path));
    }
}
