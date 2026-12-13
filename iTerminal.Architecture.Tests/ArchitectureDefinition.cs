using System.Reflection;
using System.Text.RegularExpressions;
using ArchUnitNET.Loader;
using ArchUnitNETArchitecture = ArchUnitNET.Domain.Architecture;

namespace iTerminal.Architecture.Tests;

/// <summary>
/// The layers of the solution, the projects that belong to each, and the layers each one may depend on.
/// The rules in <see cref="LayerDependencyTests"/> are generated from this table, so a project that is
/// added to the architecture test project must be classified here as well.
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
    public const string Dialogs = "Dialogs";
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

        ["iTerminal.Presentation.Dialogs"] = Dialogs,
        ["iTerminal.Presentation.Widgets"] = Widgets,
        ["iTerminal.Presentation.Widgets.Xaml"] = Widgets,
        ["iTerminal.Application.DevelopmentStudio.Workloads"] = Workloads,
        ["iTerminal.Application.DevelopmentStudio.Workloads.DotNet"] = Workloads,
        ["iTerminal.Application.DevelopmentStudio.Workloads.Python"] = Workloads,
        ["iTerminal.Application.DevelopmentStudio.Workloads.Java"] = Workloads,
        ["iTerminal.Application.DevelopmentStudio.Workloads.PowerShell"] = Workloads,
        ["iTerminal.Application.DevelopmentStudio.Workloads.Rust"] = Workloads,
        ["iTerminal.Application.DevelopmentStudio.Copilot"] = Copilot,
        ["iTerminal.Application.DevelopmentStudio"] = DevelopmentStudio,
        ["iTerminal.Composition"] = Composition,
    };

    /// <summary>
    /// The layers each layer may depend on (itself included). Anything else is a violation.
    /// Widgets and Workloads may reach Infrastructure, which the documentation records as known debt.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string[]> MayDependOn = new Dictionary<string, string[]>
    {
        [Framework] = [Framework],
        [Library] = [Library, Framework],
        [Domain] = [Domain, Library, Framework],
        [Application] = [Application, Domain, Library, Framework],
        [Infrastructure] = [Infrastructure, Application, Domain, Library, Framework],
        [Presentation] = [Presentation, Application, Domain, Library, Framework],
        [Dialogs] = [Dialogs, Presentation, Application, Domain, Library, Framework],
        [Widgets] = [Widgets, Dialogs, Presentation, Infrastructure, Application, Domain, Library, Framework],
        [Workloads] = [Workloads, Presentation, Infrastructure, Application, Domain, Library, Framework],
        [Copilot] = [Copilot, Workloads, Presentation, Application, Domain, Library, Framework],
        [DevelopmentStudio] = [DevelopmentStudio, Copilot, Workloads, Dialogs, Presentation, Application, Domain, Library, Framework],
        [Composition] = [Composition, Dialogs, Presentation, Infrastructure, Application, Domain, Library, Framework],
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

    /// <summary>All project names in the table, for checking that the architecture covers each of them.</summary>
    public static IEnumerable<string> AllAssemblies => LayerOfAssembly.Keys;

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
