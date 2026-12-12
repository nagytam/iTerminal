using System.Text.RegularExpressions;
using iTerminal.Application.DevelopmentStudio.Model;
using iTerminal.Application.DevelopmentStudio.Services;
using iTerminal.Application.DevelopmentStudio.Workloads;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Java;

/// <summary>
/// Java: Maven or Gradle for project folders (<c>pom.xml</c>, <c>build.gradle</c>). A single file is compiled with
/// <c>javac</c> and the source root of its package on the source path, so a file that uses its package's other classes
/// compiles; the classes go to <see cref="JavaSourceLayout.ClassesFolderName"/> under that root. A run starts the compiled
/// class when there is one, and otherwise hands a single-file program to the source launcher (<c>java File.java</c>). A single
/// file is analysed with <c>javac -Xlint:all</c> and profiled with the JDK's flight recorder (JFR). Coverage is not measured
/// (it needs a JaCoCo agent the studio does not ship), and no debugger is offered: the Eclipse java-debug adapter needs a jar
/// the Development Studio does not ship, so debugging Java says so rather than failing silently.
/// </summary>
public sealed class JavaToolchain : IDevelopmentToolchain
{
    public DevelopmentLanguage Language => DevelopmentLanguage.Java;

    public string Maven { get; init; } = "mvn";

    public string Gradle { get; init; } = "gradle";

    public string Javac { get; init; } = "javac";

    public string JavaRuntime { get; init; } = "java";

    /// <summary>The flight recorder's reader: <c>jfr print</c> turns a recording into JSON.</summary>
    public string Jfr { get; init; } = "jfr";

    /// <summary>
    /// The JDK the commands run with: its <c>bin</c> holds <c>javac</c>, <c>java</c>, and it becomes <c>JAVA_HOME</c> for Maven and
    /// Gradle. Null runs the tools on the PATH.
    /// </summary>
    public string? JavaHome { get; init; }

    public ProcessCommand Build(DevelopmentProject project)
    {
        if (project.Kind == DevelopmentProjectKind.Script)
        {
            string root = JavaSourceLayout.RootOf(project.Path);
            return Command(ToolPath(Javac), ["-d", JavaSourceLayout.ClassesFolder(root), "-sourcepath", root, project.Path], project.Directory);
        }

        return project.Path.EndsWith("pom.xml", StringComparison.OrdinalIgnoreCase)
            ? Command(Maven, ["-B", "-q", "compile"], project.Directory)
            : Command(GradleHost(project), ["build", "-x", "test"], project.Directory);
    }

    public ProcessCommand? Run(DevelopmentProject project)
    {
        if (project.Kind == DevelopmentProjectKind.Script) return ScriptLaunch(project, []);

        return project.Path.EndsWith("pom.xml", StringComparison.OrdinalIgnoreCase)
            ? Command(Maven, ["-B", "-q", "exec:java"], project.Directory)
            : Command(GradleHost(project), ["run"], project.Directory);
    }

    /// <summary>
    /// <c>javac -Xlint:all</c> on a single file: the lint warnings are read as diagnostics, like the compiler's. A project has no
    /// analysis here (its lint options belong in its build file).
    /// </summary>
    public ProcessCommand? Analyze(DevelopmentProject project)
    {
        if (project.Kind != DevelopmentProjectKind.Script) return null;
        string root = JavaSourceLayout.RootOf(project.Path);
        return Command(ToolPath(Javac), ["-Xlint:all", "-d", JavaSourceLayout.ClassesFolder(root), "-sourcepath", root, project.Path], project.Directory);
    }

    /// <summary>
    /// A single file runs under the flight recorder, with the <c>profile</c> settings, and the recording is written to
    /// <paramref name="profilePath"/> when the JVM exits. A project has none here: the recorder's option would have to reach the
    /// JVM the build tool starts.
    /// </summary>
    public ProcessCommand? Profile(DevelopmentProject project, string profilePath)
    {
        if (project.Kind != DevelopmentProjectKind.Script) return null;
        return ScriptLaunch(project, ["-XX:StartFlightRecording:filename=" + profilePath + ",settings=profile,dumponexit=true"]);
    }

    /// <summary>The recording's execution samples as JSON, with the stack deep enough for <see cref="JfrProfileParser"/>.</summary>
    public ProcessCommand? ProfileSummary(DevelopmentProject project, string profilePath)
    {
        if (project.Kind != DevelopmentProjectKind.Script) return null;
        return Command(ToolPath(Jfr), ["print", "--json", "--stack-depth", JfrProfileParser.StackDepth.ToString(System.Globalization.CultureInfo.InvariantCulture), "--events", "jdk.ExecutionSample", profilePath], project.Directory);
    }

    public IReadOnlyList<ProfileEntry> ParseProfile(IEnumerable<string> summaryLines) => JfrProfileParser.Parse(summaryLines);

    public ProcessCommand? Test(DevelopmentProject project)
    {
        if (project.Kind == DevelopmentProjectKind.Script) return null;
        return project.Path.EndsWith("pom.xml", StringComparison.OrdinalIgnoreCase)
            ? Command(Maven, ["-B", "test"], project.Directory)
            : Command(GradleHost(project), ["test"], project.Directory);
    }

    /// <summary>A project is cleaned by its build tool; a single file's classes are removed as its cache folder.</summary>
    public ProcessCommand? Clean(DevelopmentProject project)
    {
        if (project.Kind == DevelopmentProjectKind.Script) return null;
        return project.Path.EndsWith("pom.xml", StringComparison.OrdinalIgnoreCase)
            ? Command(Maven, ["-B", "clean"], project.Directory)
            : Command(GradleHost(project), ["clean"], project.Directory);
    }

    public IReadOnlyList<string> CacheFolders(DevelopmentProject project)
    {
        if (project.Kind != DevelopmentProjectKind.Script) return [];
        string classes = JavaSourceLayout.ClassesFolder(JavaSourceLayout.RootOf(project.Path));
        return Directory.Exists(classes) ? [classes] : [];
    }

    public DebugPlan? PlanDebug(DevelopmentProject project, string? builtAssembly, bool debugTests) => null;

    /// <summary>
    /// A single file on the JVM: its compiled class when the build left one (<c>java -cp</c>), otherwise the file itself through the
    /// source launcher. <paramref name="options"/> are the JVM's options before the class or the file.
    /// </summary>
    private ProcessCommand ScriptLaunch(DevelopmentProject project, IReadOnlyList<string> options)
    {
        string root = JavaSourceLayout.RootOf(project.Path);
        string classes = JavaSourceLayout.ClassesFolder(root);
        string name = JavaSourceLayout.QualifiedName(project.Path);
        IReadOnlyList<string> target = File.Exists(Path.Combine(classes, name.Replace('.', Path.DirectorySeparatorChar) + ".class"))
            ? ["-cp", classes, name]
            : [project.Path];
        return Command(ToolPath(JavaRuntime), [.. options, .. target], project.Directory);
    }

    /// <summary>The project's Gradle wrapper when it has one (the usual setup), otherwise the <c>gradle</c> on the PATH.</summary>
    private string GradleHost(DevelopmentProject project)
    {
        string wrapper = Path.Combine(project.Directory, OperatingSystem.IsWindows() ? "gradlew.bat" : "gradlew");
        return File.Exists(wrapper) ? wrapper : Gradle;
    }

    /// <summary>A tool of the chosen JDK (<c>bin/javac</c>), or the tool name itself on the PATH.</summary>
    private string ToolPath(string tool)
    {
        if (JavaHome is null) return tool;
        string executable = OperatingSystem.IsWindows() && !tool.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? tool + ".exe" : tool;
        return Path.Combine(JavaHome, "bin", executable);
    }

    private ProcessCommand Command(string fileName, IReadOnlyList<string> arguments, string workingDirectory) =>
        new(fileName, arguments, workingDirectory, JavaHome is null ? null : new Dictionary<string, string> { ["JAVA_HOME"] = JavaHome });
}

/// <summary>
/// Where a Java file's source tree starts and where its compiled classes go. The tree's root is the folder above the file's
/// package folders (a file in <c>src/app/util</c> declaring <c>package app.util;</c> has <c>src</c> as its root), or the
/// file's own folder for the default package or when the file is not in the folders its package names.
/// </summary>
public static partial class JavaSourceLayout
{
    /// <summary>The folder under the source root that holds the compiled classes of the single-file builds.</summary>
    public const string ClassesFolderName = ".iterminal-classes";

    [GeneratedRegex(@"^\s*package\s+([A-Za-z_][\w.]*)\s*;", RegexOptions.Multiline)]
    private static partial Regex PackageRegex();

    /// <summary>The package the file declares, read from the start of the file (empty for the default package).</summary>
    public static string PackageOf(string sourcePath)
    {
        try
        {
            using var reader = new StreamReader(sourcePath);
            char[] head = new char[16384];
            int read = reader.ReadBlock(head, 0, head.Length);
            return PackageRegex().Match(new string(head, 0, read)) is { Success: true } match ? match.Groups[1].Value : string.Empty;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }

    /// <summary>The source root of the file (see the class summary).</summary>
    public static string RootOf(string sourcePath)
    {
        string folder = Path.GetDirectoryName(sourcePath) ?? string.Empty;
        string package = PackageOf(sourcePath);
        if (package.Length == 0) return folder;

        string[] segments = package.Split('.');
        StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        string full = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar);
        if (!full.EndsWith(Path.DirectorySeparatorChar + string.Join(Path.DirectorySeparatorChar, segments), comparison)) return folder;

        string root = full;
        foreach (string _ in segments)
        {
            root = Path.GetDirectoryName(root) ?? root;
        }

        return root;
    }

    /// <summary>The folder the compiled classes of a source root go to.</summary>
    public static string ClassesFolder(string root) => Path.Combine(root, ClassesFolderName);

    /// <summary>The class name the file declares: its package and its file name (<c>app.util.Util</c>), or the file name alone.</summary>
    public static string QualifiedName(string sourcePath)
    {
        string simple = Path.GetFileNameWithoutExtension(sourcePath);
        string package = PackageOf(sourcePath);
        return package.Length == 0 ? simple : package + "." + simple;
    }
}
