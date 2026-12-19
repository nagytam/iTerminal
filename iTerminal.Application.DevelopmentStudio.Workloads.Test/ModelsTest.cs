using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Test;

[TestClass]
public class StartupProjectStoreTest
{
    [TestMethod]
    public void SetKeepsThePathUntilItIsCleared()
    {
        var store = new StartupProjectStore();
        Assert.AreEqual(string.Empty, store.Path);

        store.Set(@"C:\src\App\App.csproj");
        Assert.AreEqual(@"C:\src\App\App.csproj", store.Path);

        store.Clear();
        Assert.AreEqual(string.Empty, store.Path);
    }

    [TestMethod]
    public void SetRefusesAnEmptyPath()
    {
        Assert.ThrowsExactly<ArgumentException>(() => new StartupProjectStore().Set(string.Empty));
    }
}

[TestClass]
public class DevelopmentProjectTest
{
    [TestMethod]
    public void AConsoleProjectIsStartable_ALibraryAndATestProjectAreNot()
    {
        var console = new DevelopmentProject("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, "App.csproj",
            Output: DotNetOutputKind.Console);
        var library = console with { Output = DotNetOutputKind.Library };
        var test = console with { IsTest = true };
        var solution = new DevelopmentProject("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.Solution, "App.sln");

        Assert.IsTrue(console.IsStartable);
        Assert.IsFalse(library.IsStartable);
        Assert.IsFalse(test.IsStartable);
        Assert.IsFalse(solution.IsStartable);
    }
}

[TestClass]
public class BuildDiagnosticParserTest
{
    [TestMethod]
    public void AnOrdinaryLineHoldsNoDiagnostic()
    {
        Assert.IsNull(BuildDiagnosticParser.Parse("Build succeeded."));
        Assert.IsNull(BuildDiagnosticParser.Parse(string.Empty));
    }
}
