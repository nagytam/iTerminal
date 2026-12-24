using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Test;

[TestClass]
public class SqlScriptAndFormatTest
{
    private static readonly SqlObject Orders = new("dbo", "Orders", SqlObjectKind.Table);

    private static readonly IReadOnlyList<SqlColumn> OrderColumns =
    [
        new("Id", "int", false, true),
        new("Customer", "nvarchar(50)", true, false),
    ];

    [TestMethod]
    public void SqlServerNamesAreBracketed_AndSchemaQualified()
    {
        var builder = new SqlScriptBuilder(SqlProvider.SqlServer);

        Assert.AreEqual("SELECT TOP (1000) * FROM [dbo].[Orders];", builder.SelectTop(Orders));
        Assert.AreEqual("[we]]ird]", builder.Quote("we]ird"));
    }

    [TestMethod]
    public void SqliteNamesAreDoubleQuoted_AndUnqualified()
    {
        var builder = new SqlScriptBuilder(SqlProvider.Sqlite);

        Assert.AreEqual("SELECT * FROM \"Orders\" LIMIT 1000;", builder.SelectTop(new SqlObject("main", "Orders", SqlObjectKind.Table)));
        Assert.AreEqual("\"a\"\"b\"", builder.Quote("a\"b"));
    }

    [TestMethod]
    public void InsertAndUpdateTemplates_NameEveryColumn_AndUpdateUsesThePrimaryKey()
    {
        var builder = new SqlScriptBuilder(SqlProvider.SqlServer);

        Assert.AreEqual("INSERT INTO [dbo].[Orders] ([Id], [Customer])\nVALUES (NULL, NULL);", builder.Insert(Orders, OrderColumns));
        string update = builder.Update(Orders, OrderColumns);
        StringAssert.Contains(update, "[Customer] = NULL");
        StringAssert.Contains(update, "WHERE [Id] = NULL /* value */");
    }

    [TestMethod]
    public void TableWithNoPrimaryKey_GetsAPlaceholderWhere()
    {
        var builder = new SqlScriptBuilder(SqlProvider.Sqlite);
        IReadOnlyList<SqlColumn> columns = [new("Note", "text", true, false)];

        StringAssert.Contains(builder.Delete(Orders, columns), "1 = 0");
    }

    [TestMethod]
    public void CreateTable_HasTheKeysAndTheIndexesButNotThePrimaryKeyIndex()
    {
        var builder = new SqlScriptBuilder(SqlProvider.SqlServer);
        IReadOnlyList<SqlIndex> indexes =
        [
            new("PK_Orders", true, true, ["Id"]),
            new("IX_Orders_Customer", false, false, ["Customer"]),
        ];
        IReadOnlyList<SqlForeignKey> keys = [new("FK_Orders_Customers", ["Customer"], "Customers", ["Name"])];

        string sql = builder.CreateTable(Orders, OrderColumns, indexes, keys);

        StringAssert.Contains(sql, "CREATE TABLE [dbo].[Orders] (");
        StringAssert.Contains(sql, "[Id] int NOT NULL");
        StringAssert.Contains(sql, "[Customer] nvarchar(50) NULL");
        StringAssert.Contains(sql, "PRIMARY KEY ([Id])");
        StringAssert.Contains(sql, "FOREIGN KEY ([Customer]) REFERENCES [Customers] ([Name])");
        StringAssert.Contains(sql, "CREATE INDEX [IX_Orders_Customer] ON [dbo].[Orders] ([Customer]);");
        Assert.IsFalse(sql.Contains("PK_Orders", StringComparison.Ordinal));
    }

    [TestMethod]
    public void DropAndExecute_UseTheKeywordOfTheKind()
    {
        var builder = new SqlScriptBuilder(SqlProvider.SqlServer);

        Assert.AreEqual("DROP TABLE [dbo].[Orders];", builder.Drop(Orders));
        Assert.AreEqual("DROP VIEW [dbo].[Orders];", builder.Drop(Orders with { Kind = SqlObjectKind.View }));
        Assert.AreEqual("DROP PROCEDURE [dbo].[Orders];", builder.Drop(Orders with { Kind = SqlObjectKind.Procedure }));
        Assert.AreEqual("EXEC [dbo].[Orders];", builder.Execute(Orders with { Kind = SqlObjectKind.Procedure }));
        Assert.AreEqual("SELECT * FROM [dbo].[Orders]();", builder.Execute(Orders with { Kind = SqlObjectKind.Function }));
    }

    [TestMethod]
    public void CsvWriter_QuotesOnlyWhatNeedsIt_AndWritesNullAsEmpty()
    {
        var set = new SqlResultSet(["name", "note"], [new string?[] { "a,b", null }, new string?[] { "say \"hi\"", "two\nlines" }]);

        string csv = SqlCsvWriter.Write(set);

        Assert.AreEqual("name,note\r\n\"a,b\",\r\n\"say \"\"hi\"\"\",\"two\nlines\"\r\n", csv);
    }

    [TestMethod]
    public void ErrorLocator_MapsTheBatchLineToTheScript()
    {
        Assert.AreEqual(12, SqlErrorLocator.ScriptLine(10, 3));
        Assert.AreEqual(10, SqlErrorLocator.ScriptLine(10, 0));
        Assert.AreEqual(3, SqlErrorLocator.LineInMessage("Incorrect syntax near 'x'. Line 3 is bad"));
        Assert.IsNull(SqlErrorLocator.LineInMessage("no line here"));
    }

    [TestMethod]
    public void QueryHistory_IsNewestFirst_AndKeepsTheCapacity()
    {
        var history = new SqlQueryHistory();
        for (int i = 0; i < SqlQueryHistory.Capacity + 5; i++)
        {
            history.Add(new SqlHistoryEntry(DateTimeOffset.UnixEpoch, "c", "db", "SELECT " + i, true, 0, TimeSpan.Zero));
        }

        var entries = history.Entries();
        Assert.AreEqual(SqlQueryHistory.Capacity, entries.Count);
        Assert.AreEqual("SELECT " + (SqlQueryHistory.Capacity + 4), entries[0].Text);
        history.Clear();
        Assert.AreEqual(0, history.Entries().Count);
    }

    [TestMethod]
    public void ConnectionProfiles_RoundTrip_AndADamagedValueReadsAsNone()
    {
        var profiles = new[] { new SqlConnectionProfile("Local", SqlProvider.SqlServer, "localhost", "Shop", IntegratedSecurity: true) };

        var decoded = SqlConnectionProfiles.Decode(SqlConnectionProfiles.Encode(profiles));

        Assert.AreEqual("Local", decoded[0].Name);
        Assert.AreEqual(SqlProvider.SqlServer, decoded[0].Provider);
        Assert.AreEqual(0, SqlConnectionProfiles.Decode("{not json").Count);
        Assert.AreEqual(0, SqlConnectionProfiles.Decode(null).Count);
    }

    [TestMethod]
    public void SqlServerConnectionString_EscapesValues_AndTheLoginPasswordIsOnlyTheGivenOne()
    {
        var windows = new SqlConnectionProfile("w", SqlProvider.SqlServer, "srv", "db", IntegratedSecurity: true);
        string integrated = SqlServerDatabase.BuildConnectionString(windows, "ignored");
        StringAssert.Contains(integrated, "Integrated Security=True");
        Assert.IsFalse(integrated.Contains("ignored", StringComparison.Ordinal));

        var login = new SqlConnectionProfile("l", SqlProvider.SqlServer, "srv", "db", "ann", IntegratedSecurity: false);
        string sql = SqlServerDatabase.BuildConnectionString(login, "pa;ss=word");
        var parsed = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(sql);
        Assert.AreEqual("pa;ss=word", parsed.Password);
        Assert.AreEqual("ann", parsed.UserID);
    }

    [TestMethod]
    public void TypeText_WritesTheLengthAsSqlServerDoes()
    {
        Assert.AreEqual("nvarchar(max)", SqlServerDatabase.TypeText("nvarchar", "-1", null, null));
        Assert.AreEqual("varchar(20)", SqlServerDatabase.TypeText("varchar", "20", null, null));
        Assert.AreEqual("decimal(10, 2)", SqlServerDatabase.TypeText("decimal", null, "10", "2"));
        Assert.AreEqual("int", SqlServerDatabase.TypeText("int", null, null, null));
    }
}
