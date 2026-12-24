namespace iTerminal.Application.DevelopmentStudio.Workloads.Model;

/// <summary>The languages the Development Studio builds, runs, tests and debugs. Sql is the SQL workload: its scripts are opened in the SQL studio.</summary>
public enum DevelopmentLanguage
{
    DotNet,
    Python,
    PowerShell,
    Java,
    Rust,
    Sql,
}
