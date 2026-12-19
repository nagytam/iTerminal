using System.Diagnostics;

namespace iConsole.Xaml.Generator.Test;

/// <summary>
/// The MSBuild side of the markup compiler: <c>build/iConsole.Xaml.Generator.targets</c> makes every <c>.xaml</c> of a project a
/// <c>ConsolePage</c> and passes it to the generator as an additional file, as WPF makes every <c>.xaml</c> a <c>Page</c>. Each test
/// evaluates a small project in a temporary folder with <c>dotnet msbuild -getItem</c>; nothing is built.
/// </summary>
[TestClass]
public class MarkupItemsTest
{
    private static string TargetsPath()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "iConsole.Xaml.Generator", "build", "iConsole.Xaml.Generator.targets");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }
        throw new FileNotFoundException("iConsole.Xaml.Generator.targets is not above the test folder.");
    }

    /// <summary>Evaluates a project with the given body and returns the identities of the items of <paramref name="itemType"/>, with their metadata.</summary>
    private static List<(string Identity, string Metadata)> Items(string extra, string itemType, string metadata, params string[] files)
    {
        var folder = Path.Combine(Path.GetTempPath(), "xaml-items-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            foreach (var file in files)
            {
                var path = Path.Combine(folder, file);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, "<StackPanel />");
            }
            var project = Path.Combine(folder, "Probe.csproj");
            File.WriteAllText(project, $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup><TargetFramework>net11.0</TargetFramework></PropertyGroup>
                  {extra}
                  <Import Project="{TargetsPath()}" />
                </Project>
                """);

            var start = new ProcessStartInfo("dotnet", ["msbuild", project, "-getItem:" + itemType, "-nologo"])
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = folder,
            };
            start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
            start.Environment["MSBUILDNODEREUSE"] = "0";
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(120_000);
            Assert.AreEqual(0, process.ExitCode, output + process.StandardError.ReadToEnd());

            using var json = System.Text.Json.JsonDocument.Parse(output);
            return json.RootElement.GetProperty("Items").GetProperty(itemType).EnumerateArray()
                .Select(item => (
                    Path.GetRelativePath(folder, Path.Combine(folder, item.GetProperty("Identity").GetString()!)).Replace('\\', '/'),
                    item.TryGetProperty(metadata, out var value) ? value.GetString() ?? string.Empty : string.Empty))
                .OrderBy(item => item.Item1, StringComparer.Ordinal)
                .ToList();
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void EveryXamlOfTheProject_IsAPage_PassedToTheGenerator()
    {
        var pages = Items(string.Empty, "AdditionalFiles", "ConsoleXamlPage", "Screens/Main.xaml", "Dialogs/About.xaml", "obj/Stale.xaml", "notes.txt");

        CollectionAssert.AreEqual(new[] { "Dialogs/About.xaml", "Screens/Main.xaml" }, pages.Select(p => p.Identity).ToArray());
        Assert.IsTrue(pages.All(p => p.Metadata == "true"), string.Join(", ", pages));
    }

    [TestMethod]
    public void Pages_CarryWpfsGeneratorMetadata()
    {
        var pages = Items(string.Empty, "ConsolePage", "Generator", "Main.xaml");

        Assert.AreEqual("MSBuild:Compile", pages.Single().Metadata);
    }

    [TestMethod]
    public void APageListedByHand_IsPassedOnce()
    {
        var pages = Items("""<ItemGroup><AdditionalFiles Include="Main.xaml" /></ItemGroup>""", "AdditionalFiles", "ConsoleXamlPage", "Main.xaml");

        Assert.AreEqual(1, pages.Count, string.Join(", ", pages));
    }

    [TestMethod]
    public void DefaultItems_CanBeTurnedOff()
    {
        var pages = Items(
            """<PropertyGroup><EnableDefaultConsolePageItems>false</EnableDefaultConsolePageItems></PropertyGroup><ItemGroup><ConsolePage Include="Only.xaml" /></ItemGroup>""",
            "AdditionalFiles", "ConsoleXamlPage", "Only.xaml", "Other.xaml");

        CollectionAssert.AreEqual(new[] { "Only.xaml" }, pages.Select(p => p.Identity).ToArray());
    }
}
