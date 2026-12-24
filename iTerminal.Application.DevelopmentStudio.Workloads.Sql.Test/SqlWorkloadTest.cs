using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;
using iTerminal.Application.DevelopmentStudio.Workloads.Testing;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Test;

[TestClass]
public class SqlWorkloadTest : WorkloadTestBase
{
    [TestMethod]
    public void TheWorkloadIsTheSqlLanguage_WithNoProcessCommands()
    {
        var workload = new SqlWorkload();
        var toolchain = workload.CreateToolchain(WorkloadSettings.Default);
        var project = new DevelopmentProject("orders.sql", DevelopmentLanguage.Sql, DevelopmentProjectKind.Script, Path.Combine(CreateFolder("sql"), "orders.sql"));

        Assert.AreEqual(DevelopmentLanguage.Sql, workload.Language);
        Assert.AreEqual("SQL", workload.Label);
        Assert.AreEqual(DevelopmentLanguage.Sql, toolchain.Language);
        Assert.IsNull(toolchain.Build(project));
        Assert.IsNull(toolchain.Run(project));
        Assert.IsNull(toolchain.Test(project));
        Assert.IsNull(toolchain.Clean(project));
        Assert.IsNull(toolchain.PlanDebug(project, null, false));
        CollectionAssert.AreEqual(Array.Empty<string>(), toolchain.CacheFolders(project).ToArray());
    }

    [TestMethod]
    public void AProfileNamesItselfWhenItHasNoName()
    {
        Assert.AreEqual("localhost/Shop", new SqlConnectionProfile("", SqlProvider.SqlServer, "localhost", "Shop").Label);
        Assert.AreEqual("Local", new SqlConnectionProfile("Local", SqlProvider.SqlServer, "localhost", "Shop").Label);
        Assert.AreEqual("/data/shop.db", new SqlConnectionProfile("", SqlProvider.Sqlite, Database: "/data/shop.db").Label);
    }

    /// <summary>The SQL Server engine runs only where a server is named: ITERMINAL_SQLSERVER holds its server, as in Server.</summary>
    [TestMethod]
    public async Task SqlServer_ConnectsAndReadsItsCatalog_WhenAServerIsGiven()
    {
        string? server = Environment.GetEnvironmentVariable("ITERMINAL_SQLSERVER");
        if (string.IsNullOrWhiteSpace(server))
        {
            Assert.Inconclusive("Set ITERMINAL_SQLSERVER to a SQL Server to run this test.");
        }

        var profile = new SqlConnectionProfile("ci", SqlProvider.SqlServer, server, "master", IntegratedSecurity: true, TrustServerCertificate: true);
        await using var database = await SqlDatabaseFactory.OpenAsync(profile, null, CancellationToken.None);

        var databases = await database.ListDatabasesAsync(CancellationToken.None);
        var result = await database.ExecuteBatchAsync(new SqlBatch(1, "PRINT 'hello';\nSELECT 1 AS one;"), CancellationToken.None);

        Assert.IsTrue(databases.Contains("master"));
        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual("hello", result.Messages.Single().Text);
        Assert.AreEqual("1", result.ResultSets[0].Rows[0][0]);
    }
}
