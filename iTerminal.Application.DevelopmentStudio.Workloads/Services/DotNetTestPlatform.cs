using System.Text.RegularExpressions;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Services;

/// <summary>
/// Tells whether a .NET test project runs on Microsoft Testing Platform rather than VSTest. <c>dotnet test --list-tests</c> does not
/// list such a project: the platform ignores the option and runs the tests, so the background discovery leaves these projects out.
/// </summary>
public static partial class DotNetTestPlatform
{
    [GeneratedRegex(@"<(TestingPlatformDotnetTestSupport|UseMicrosoftTestingPlatformRunner)>\s*true\s*</\1>", RegexOptions.IgnoreCase)]
    private static partial Regex TestingPlatformRegex();

    /// <summary>
    /// Whether the project file turns Microsoft Testing Platform on. A property set in a shared props file is not seen here. A
    /// project file that cannot be read counts as VSTest.
    /// </summary>
    public static bool UsesMicrosoftTestingPlatform(string projectPath)
    {
        try
        {
            return TestingPlatformRegex().IsMatch(File.ReadAllText(projectPath));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
