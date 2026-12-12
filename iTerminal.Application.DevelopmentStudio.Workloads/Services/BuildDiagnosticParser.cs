using System.Text.RegularExpressions;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Services;

/// <summary>
/// Reads the errors and warnings out of the output lines of a build, test or run. It knows three shapes: MSBuild and
/// the C# compiler (<c>Program.cs(3,5): error CS1002: ; expected [App.csproj]</c>), the gcc, clang and javac style
/// (<c>Main.java:3: error: ';' expected</c>, <c>file.c:3:5: error: ...</c>, and the short form of rustc and cargo, which
/// names the code of an error: <c>src/main.rs:3:5: error[E0425]: cannot find value</c>), and the linter style of ruff and flake8
/// (<c>tool.py:3:1: F401 'os' imported but unused</c>), which is a warning whose message starts with its rule code.
/// Any other line is not a diagnostic.
/// </summary>
public static partial class BuildDiagnosticParser
{
    [GeneratedRegex(@"^\s*(?<file>.+?)\((?<line>\d+)(?:,(?<column>\d+))?\)\s*:\s*(?<kind>error|warning)\s+(?<message>.*?)\s*$")]
    private static partial Regex MsBuildShape();

    [GeneratedRegex(@"^\s*(?<file>.+?):(?<line>\d+)(?::(?<column>\d+))?:\s*(?<kind>(?:fatal )?error|warning)(?:\[\w+\])?:\s*(?<message>.*?)\s*$")]
    private static partial Regex CompilerShape();

    [GeneratedRegex(@"^\s*(?<file>.+?):(?<line>\d+):(?<column>\d+): (?<code>[A-Z]{1,5}\d{1,4}) (?<message>.*?)\s*$")]
    private static partial Regex LinterShape();

    [GeneratedRegex(@"\s*\[[^\[\]]*\]$")]
    private static partial Regex TrailingProjectSuffix();

    [GeneratedRegex(@"^\s*(?<project>\S.*?) -> (?<output>\S.*?)\s*$")]
    private static partial Regex ProjectBuiltShape();

    /// <summary>The diagnostic the line holds, or null when it is not an error or a warning with a file and a line.</summary>
    public static BuildDiagnostic? Parse(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;

        Match match = MsBuildShape().Match(line);
        if (!match.Success) match = CompilerShape().Match(line);
        if (!match.Success) return LinterDiagnostic(line);

        string message = TrailingProjectSuffix().Replace(match.Groups["message"].Value, string.Empty).TrimEnd();
        if (message.Length == 0) return null;

        int.TryParse(match.Groups["line"].ValueSpan, out int number);
        int column = match.Groups["column"].Success && int.TryParse(match.Groups["column"].ValueSpan, out int parsed) ? parsed : 0;
        bool isError = match.Groups["kind"].Value.EndsWith("error", StringComparison.Ordinal);
        return new BuildDiagnostic(isError, match.Groups["file"].Value, number, column, message, line.Trim());
    }

    /// <summary>A linter's finding, a warning with its rule code in front of the message; null when the line is not one.</summary>
    private static BuildDiagnostic? LinterDiagnostic(string line)
    {
        Match match = LinterShape().Match(line);
        if (!match.Success) return null;

        int.TryParse(match.Groups["line"].ValueSpan, out int number);
        int.TryParse(match.Groups["column"].ValueSpan, out int column);
        string message = match.Groups["code"].Value + " " + match.Groups["message"].Value.TrimEnd();
        return new BuildDiagnostic(false, match.Groups["file"].Value, number, column, message, line.Trim());
    }

    /// <summary>
    /// The project a line reports as built (<c>App -> bin/Debug/net11.0/App.dll</c>, which MSBuild prints when a project finishes),
    /// or null when the line is not such a report. Used to count the projects of a build as its output streams in.
    /// </summary>
    public static string? ProjectBuilt(string line)
    {
        Match match = ProjectBuiltShape().Match(line);
        if (!match.Success) return null;

        string output = match.Groups["output"].Value;
        return output.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) || output.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? match.Groups["project"].Value
            : null;
    }
}
