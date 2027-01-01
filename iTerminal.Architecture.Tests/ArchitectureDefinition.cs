using System.Reflection;
using System.Text.RegularExpressions;
using ArchUnitNET.Loader;
using ArchUnitNETArchitecture = ArchUnitNET.Domain.Architecture;

namespace iTerminal.Architecture.Tests;

/// <summary>
/// The layers of the solution, the projects that belong to each, and the layers each one may depend on.
/// The rules in <see cref="LayerDependencyTests"/> and <see cref="ProjectStructureTests"/> are generated from this table,
/// so a production project added to the solution must be classified here, or listed in <see cref="Unlayered"/> with a reason.
/// </summary>
internal static class ArchitectureDefinition
{
    // Framework: the terminal UI library. It knows nothing about iTerminal.
    public const string Framework = "Framework";

    // Library: self-contained libraries with no iTerminal layering: file formats, media decoders, games, security rules.
    public const string Library = "Library";

    // The four layers of the clean architecture, innermost first.
    public const string Domain = "Domain";
    public const string Application = "Application";
    public const string Infrastructure = "Infrastructure";
    public const string Presentation = "Presentation";

    // Feature modules and the composition root, which sit beside or above the layers.
    public const string Widgets = "Widgets";
    public const string Workloads = "Workloads";
    public const string Copilot = "Copilot";
    public const string DevelopmentStudio = "DevelopmentStudio";
    public const string Composition = "Composition";

    /// <summary>Every project the architecture covers, mapped to its layer. The assembly name is the project name.</summary>
    private static readonly IReadOnlyDictionary<string, string> LayerOfAssembly = new Dictionary<string, string>
    {
        ["iConsole"] = Framework,
        ["iConsole.Inputs.Posix"] = Framework,
        ["iConsole.Inputs.Windows"] = Framework,
        ["iConsole.Xaml"] = Framework,

        ["iTerminal.Security"] = Library,
        ["iTerminal.Application.Games"] = Library,
        ["iTerminal.Application.Formats"] = Library,
        ["iTerminal.Application.Media.Audio"] = Library,
        ["iTerminal.Application.Media.Speech"] = Library,
        ["iTerminal.Application.Media.Video"] = Library,

        ["iTerminal.Domain"] = Domain,
        ["iTerminal.Application"] = Application,
        ["iTerminal.Infrastructure"] = Infrastructure,
        ["iTerminal.Presentation"] = Presentation,
        ["iTerminal.Presentation.Xaml"] = Presentation,

        ["iTerminal.Presentation.Widgets"] = Widgets,
        ["iTerminal.Presentation.Widgets.Xaml"] = Widgets,
        ["iTerminal.Application.DevelopmentStudio.Workloads"] = Workloads,
        ["iTerminal.Application.DevelopmentStudio.Workloads.DotNet"] = Workloads,
        ["iTerminal.Application.DevelopmentStudio.Workloads.Python"] = Workloads,
        ["iTerminal.Application.DevelopmentStudio.Workloads.Java"] = Workloads,
        ["iTerminal.Application.DevelopmentStudio.Workloads.PowerShell"] = Workloads,
        ["iTerminal.Application.DevelopmentStudio.Workloads.Rust"] = Workloads,
        ["iTerminal.Application.DevelopmentStudio.Workloads.Sql"] = Workloads,
        ["iTerminal.Application.DevelopmentStudio.Workloads.Math"] = Workloads,
        ["iTerminal.Application.DevelopmentStudio.Copilot"] = Copilot,
        ["iTerminal.Application.DevelopmentStudio"] = DevelopmentStudio,
        ["iTerminal.Application.DevelopmentStudio.Xaml"] = DevelopmentStudio,
        ["iTerminal.Composition"] = Composition,
    };

    /// <summary>
    /// Production projects that sit outside the layers, with the reason. They are not checked against the table, but the
    /// solution must still name them here, so that a new project is a decision and not an omission.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Unlayered = new Dictionary<string, string>
    {
        ["iTerminal"] = "The host: Program.cs only starts the host. It may reference every layer.",
        ["iConsole.Xaml.Generator"] = "A Roslyn source generator that iConsole.Xaml runs at build time. The compiler loads it, not the test host, so it has no layer.",
        ["iTerminal.Installer"] = "The Windows installer (WiX). It has no code to layer.",
    };

    /// <summary>
    /// The layers each layer may depend on (itself included). Anything else is a violation. The table is the whole
    /// rule set: a project reference, or a type dependency, that is not listed here fails the architecture tests.
    /// Widgets and Workloads may reach Infrastructure for the adapters they use (see the known debt in
    /// software-architecture.md). Widgets may not reach the application's Dialogs project (it no longer exists: the dialog base lives in Presentation).
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string[]> MayDependOn = new Dictionary<string, string[]>
    {
        [Framework] = [Framework],
        [Library] = [Library, Framework],
        [Domain] = [Domain, Library, Framework],
        [Application] = [Application, Domain, Library, Framework],
        [Infrastructure] = [Infrastructure, Application, Domain, Library, Framework],
        [Presentation] = [Presentation, Application, Domain, Library, Framework],
        [Widgets] = [Widgets, Presentation, Infrastructure, Application, Domain, Library, Framework],
        [Workloads] = [Workloads, Presentation, Application, Domain, Library, Framework],
        [Copilot] = [Copilot, Workloads, Presentation, Application, Domain, Library, Framework],
        [DevelopmentStudio] = [DevelopmentStudio, Copilot, Workloads, Presentation, Application, Domain, Library, Framework],
        [Composition] = [Composition, Presentation, Infrastructure, Application, Domain, Library, Framework],
    };

    private static ArchUnitNETArchitecture? loaded;

    /// <summary>All layers, in the order of the table above.</summary>
    public static IEnumerable<string> Layers => MayDependOn.Keys;

    /// <summary>The project names that belong to <paramref name="layer"/>.</summary>
    public static IEnumerable<string> AssembliesIn(string layer) =>
        LayerOfAssembly.Where(pair => pair.Value == layer).Select(pair => pair.Key);

    /// <summary>The project names of every layer that <paramref name="layer"/> may not depend on.</summary>
    public static IEnumerable<string> ForbiddenFor(string layer) =>
        LayerOfAssembly.Where(pair => !MayDependOn[layer].Contains(pair.Value)).Select(pair => pair.Key);

    /// <summary>The layer of a classified project, or null when the project is not in the table.</summary>
    public static string? LayerOf(string assembly) =>
        LayerOfAssembly.TryGetValue(assembly, out string? layer) ? layer : null;

    /// <summary>Whether a project of layer <paramref name="from"/> may reference a project of layer <paramref name="to"/>.</summary>
    public static bool MayDependOnLayer(string from, string to) => MayDependOn[from].Contains(to);

    /// <summary>All project names in the table, for checking that the architecture covers each of them.</summary>
    public static IEnumerable<string> AllAssemblies => LayerOfAssembly.Keys;

    /// <summary>
    /// Whether a project name is a test project or a shared test helper. They may reach any project, so the solution
    /// check skips them.
    /// </summary>
    public static bool IsTestProject(string name) =>
        name.EndsWith(".Test", StringComparison.Ordinal)
        || name.EndsWith(".Tests", StringComparison.Ordinal)
        || name.Contains(".Test.", StringComparison.Ordinal)
        || name.EndsWith("TestBase", StringComparison.Ordinal);

    /// <summary>
    /// The project names of the solution, read from <c>iTerminal.slnx</c> in <paramref name="repositoryRoot"/>. A path in the
    /// solution file uses backslashes, so the name is taken from the last segment of either separator.
    /// </summary>
    public static IReadOnlyList<string> SolutionProjects(string repositoryRoot)
    {
        string solution = File.ReadAllText(Path.Combine(repositoryRoot, "iTerminal.slnx"));
        return Regex.Matches(solution, "Project Path=\"([^\"]+)\"")
            .Select(match => Path.GetFileNameWithoutExtension(match.Groups[1].Value.Split('\\', '/').Last()))
            .ToList();
    }

    /// <summary>
    /// The folder that holds <c>iTerminal.slnx</c>, found by walking up from the test assembly. The project files are read from it.
    /// </summary>
    public static string RepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "iTerminal.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("iTerminal.slnx was not found above the test assembly.");
    }

    /// <summary>
    /// A regular expression that matches exactly the given assembly names. ArchUnitNET matches it against the
    /// assembly's full name, which may carry a ", Version=..." suffix, so the name must end at a comma or the end.
    /// </summary>
    public static string ExactNames(IEnumerable<string> names) =>
        "^(" + string.Join("|", names.Select(Regex.Escape)) + ")(,|$)";

    /// <summary>
    /// Loads the referenced projects once. Each one is loaded by name, so the test project must reference
    /// every project in the table (it does, through ProjectReference).
    /// </summary>
    public static ArchUnitNETArchitecture Load()
    {
        if (loaded is not null)
        {
            return loaded;
        }

        List<Assembly> assemblies = [.. AllAssemblies.Select(Assembly.Load)];
        loaded = new ArchLoader().LoadAssemblies(assemblies.ToArray()).Build();
        return loaded;
    }
}
