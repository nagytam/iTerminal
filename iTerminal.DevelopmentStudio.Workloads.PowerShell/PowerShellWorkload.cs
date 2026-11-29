using iTerminal.DevelopmentStudio.Model;
using iTerminal.DevelopmentStudio.Services;
using iTerminal.DevelopmentStudio.Workloads;

namespace iTerminal.DevelopmentStudio.Workloads.PowerShell;

/// <summary>PowerShell: <c>pwsh</c> runs scripts, the Parser checks the syntax, Pester runs the tests. No debugger is offered.</summary>
public sealed class PowerShellToolchain : IDevelopmentToolchain
{
    public DevelopmentLanguage Language => DevelopmentLanguage.PowerShell;

    public string Shell { get; init; } = "pwsh";

    public ProcessCommand Build(DevelopmentProject project)
    {
        string path = QuoteForPowerShell(project.Path);
        string script = "$t=$null;$e=$null;" +
            $"[System.Management.Automation.Language.Parser]::ParseFile('{path}',[ref]$t,[ref]$e)|Out-Null;" +
            "if($e){$e|ForEach-Object{$_.Message};exit 1}else{'Syntax check passed.'}";
        return Pwsh(project, "-Command", script);
    }

    public ProcessCommand Run(DevelopmentProject project) => Pwsh(project, "-File", project.Path);

    public ProcessCommand Test(DevelopmentProject project) =>
        Pwsh(project, "-Command", $"Invoke-Pester -Path '{QuoteForPowerShell(project.Path)}'");

    public ProcessCommand? Clean(DevelopmentProject project) => null;

    public IReadOnlyList<string> CacheFolders(DevelopmentProject project) => [];

    public DebugPlan? PlanDebug(DevelopmentProject project, string? builtAssembly, bool debugTests) => null;

    private ProcessCommand Pwsh(DevelopmentProject project, params string[] arguments) =>
        new(Shell, ["-NoProfile", .. arguments], project.Directory);

    /// <summary>Doubles the single quotes of a path, so it can sit inside a quoted PowerShell string.</summary>
    public static string QuoteForPowerShell(string path) => path.Replace("'", "''");
}

/// <summary>The PowerShell workload: <c>pwsh</c>, the Parser, and Pester.</summary>
public sealed class PowerShellWorkload : IDevelopmentWorkload
{
    public DevelopmentLanguage Language => DevelopmentLanguage.PowerShell;

    public string Label => "PowerShell";

    public IDevelopmentToolchain CreateToolchain(WorkloadSettings settings) => new PowerShellToolchain();
}
