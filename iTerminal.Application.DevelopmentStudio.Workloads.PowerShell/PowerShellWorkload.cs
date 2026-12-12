using iTerminal.Application.DevelopmentStudio.Model;
using iTerminal.Application.DevelopmentStudio.Services;
using iTerminal.Application.DevelopmentStudio.Workloads;

namespace iTerminal.Application.DevelopmentStudio.Workloads.PowerShell;

/// <summary>
/// PowerShell: <c>pwsh</c> runs scripts, the Parser checks the syntax, Pester runs the tests and PSScriptAnalyzer analyses the
/// code. No debugger is offered.
/// </summary>
public sealed class PowerShellToolchain : IDevelopmentToolchain
{
    public DevelopmentLanguage Language => DevelopmentLanguage.PowerShell;

    public string Shell { get; init; } = "pwsh";

    /// <summary>
    /// The Parser's syntax check. Each syntax error is printed as <c>file(line,column): error PowerShell: message</c>, the shape
    /// the build's Errors list reads.
    /// </summary>
    public ProcessCommand Build(DevelopmentProject project)
    {
        string path = QuoteForPowerShell(project.Path);
        string script = "$t=$null;$e=$null;" +
            $"[System.Management.Automation.Language.Parser]::ParseFile('{path}',[ref]$t,[ref]$e)|Out-Null;" +
            $"if($e){{$e|ForEach-Object{{'{{0}}({{1}},{{2}}): error PowerShell: {{3}}' -f '{path}',$_.Extent.StartLineNumber,$_.Extent.StartColumnNumber,$_.Message}};exit 1}}" +
            "else{'Syntax check passed.'}";
        return Pwsh(project, "-Command", script);
    }

    /// <summary>
    /// PSScriptAnalyzer's errors, parse errors and warnings (information is left out), printed as
    /// <c>file(line,column): error|warning Rule: message</c> so the Analysis tab reads them the way it reads a build's diagnostics.
    /// Without the module it says how to install it and fails. The path is escaped as a wildcard pattern, so <c>[</c> in a name is literal.
    /// </summary>
    public ProcessCommand? Analyze(DevelopmentProject project)
    {
        string path = QuoteForPowerShell(project.Path);
        string script = "if(-not(Get-Module -ListAvailable PSScriptAnalyzer)){'PSScriptAnalyzer is not installed: run Install-Module PSScriptAnalyzer.';exit 1};" +
            $"Invoke-ScriptAnalyzer -Path ([WildcardPattern]::Escape('{path}')) -Severity Error,ParseError,Warning|ForEach-Object{{'{{0}}({{1}},{{2}}): {{3}} {{4}}: {{5}}' -f $_.ScriptPath,$_.Line,$_.Column," +
            "$(if($_.Severity -eq 'Warning'){'warning'}else{'error'}),$_.RuleName,$_.Message}";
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

    /// <summary>
    /// Doubles every single-quote character PowerShell accepts (the ASCII apostrophe and the typographic ones U+2018 to U+201B),
    /// so a path can sit inside a quoted PowerShell string without ending it early.
    /// </summary>
    public static string QuoteForPowerShell(string path)
    {
        var builder = new System.Text.StringBuilder(path.Length + 8);
        foreach (char character in path)
        {
            if (character is '\'' or '‘' or '’' or '‚' or '‛') builder.Append(character).Append(character);
            else builder.Append(character);
        }

        return builder.ToString();
    }
}

/// <summary>The PowerShell workload: <c>pwsh</c>, the Parser, Pester and PSScriptAnalyzer.</summary>
public sealed class PowerShellWorkload : IDevelopmentWorkload
{
    public DevelopmentLanguage Language => DevelopmentLanguage.PowerShell;

    public string Label => "PowerShell";

    public IDevelopmentToolchain CreateToolchain(WorkloadSettings settings) => new PowerShellToolchain();
}
