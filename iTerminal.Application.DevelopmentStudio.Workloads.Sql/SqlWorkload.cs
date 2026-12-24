using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql;

/// <summary>
/// The SQL workload. A database is not a build: a script has no build, run, test, clean or debugger in the process sense, so
/// the toolchain offers none of them. The work is in the SQL studio, which connects to SQL Server or SQLite, runs batches, and
/// browses the objects; the explorer lists the <c>.sql</c> files so that the studio can open them.
/// </summary>
public sealed class SqlToolchain : IDevelopmentToolchain
{
    public DevelopmentLanguage Language => DevelopmentLanguage.Sql;

    public ProcessCommand? Build(DevelopmentProject project) => null;

    public ProcessCommand? Run(DevelopmentProject project) => null;

    public ProcessCommand? Test(DevelopmentProject project) => null;

    public ProcessCommand? Clean(DevelopmentProject project) => null;

    public IReadOnlyList<string> CacheFolders(DevelopmentProject project) => [];

    public DebugPlan? PlanDebug(DevelopmentProject project, string? builtAssembly, bool debugTests) => null;
}

/// <summary>The SQL workload: SQL Server and SQLite scripts, with the SQL studio as their editor and runner.</summary>
public sealed class SqlWorkload : IDevelopmentWorkload
{
    public DevelopmentLanguage Language => DevelopmentLanguage.Sql;

    public string Label => "SQL";

    public IDevelopmentToolchain CreateToolchain(WorkloadSettings settings) => new SqlToolchain();
}
