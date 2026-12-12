using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Documentation;

/// <summary>
/// Reads the XML documentation a .NET project's builds write. A build with <c>GenerateDocumentationFile</c> puts a <c>doc</c> file
/// beside each assembly under the project's <c>bin</c> folder; this scanner walks that folder, reads the newest such file and builds
/// the project's tree with <see cref="XmlDocumentationTree"/>. Files that are not documentation, or cannot be read, are skipped.
/// </summary>
public static class XmlDocumentationScanner
{
    /// <summary>How deep under <c>bin</c> the scan looks: <c>bin/Configuration/TargetFramework</c> is two levels down.</summary>
    private const int MaxSearchDepth = 4;

    /// <summary>The summary text kept per member: a longer one is cut, so a row stays one line.</summary>
    private const int MaxSummaryLength = 240;

    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.None, TimeSpan.FromSeconds(1));

    /// <summary>
    /// The project's documentation as a tree: the newest documentation file under its <c>bin</c> folder, read and built. The root is the
    /// project, keyed by <paramref name="projectKey"/>; it has no children when the project has no documentation file that can be read.
    /// </summary>
    public static DocumentationNode ForProject(string projectKey, string projectName, string projectDirectory)
    {
        string? newest = FindDocumentationFiles(projectDirectory)
            .OrderByDescending(path => File.GetLastWriteTimeUtc(path))
            .FirstOrDefault();
        if (newest is not null)
        {
            try
            {
                return XmlDocumentationTree.Build(projectKey, projectName, ReadMembers(newest));
            }
            catch (Exception exception) when (exception is XmlException or IOException or UnauthorizedAccessException)
            {
                // A file that cannot be read shows the project with no documentation, as one that was never built does.
            }
        }

        return new DocumentationNode(projectKey, projectName, DocumentationNodeKind.Project, string.Empty, []);
    }

    /// <summary>The documentation files (XML files whose root is <c>doc</c>) under the <c>bin</c> folder of a project directory.</summary>
    public static IReadOnlyList<string> FindDocumentationFiles(string projectDirectory)
    {
        string bin = Path.Combine(projectDirectory, "bin");
        var found = new List<string>();
        if (Directory.Exists(bin)) Collect(bin, 0, found);
        return found;
    }

    /// <summary>The members of a documentation file, as their IDs with their summaries.</summary>
    public static IReadOnlyList<(string Id, string Summary)> ReadMembers(string path)
    {
        XDocument document = Load(path);
        XElement? members = document.Root?.Element("members");
        if (members is null) return [];

        var result = new List<(string, string)>();
        foreach (XElement member in members.Elements("member"))
        {
            string? id = (string?)member.Attribute("name");
            if (!string.IsNullOrEmpty(id)) result.Add((id, SummaryText(member.Element("summary"))));
        }

        return result;
    }

    private static void Collect(string folder, int depth, List<string> found)
    {
        try
        {
            found.AddRange(Directory.EnumerateFiles(folder, "*.xml").Where(IsDocumentation));

            if (depth >= MaxSearchDepth) return;
            foreach (string subfolder in Directory.EnumerateDirectories(folder)) Collect(subfolder, depth + 1, found);
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            // A folder that cannot be listed holds no documentation the explorer can show.
        }
    }

    /// <summary>Whether an XML file's root element is <c>doc</c>. Only the root is read, so a large file that is not documentation costs little.</summary>
    private static bool IsDocumentation(string path)
    {
        try
        {
            using var reader = XmlReader.Create(path, SafeSettings());
            reader.MoveToContent();
            return reader.NodeType == XmlNodeType.Element && reader.LocalName == "doc";
        }
        catch (Exception exception) when (exception is XmlException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static XDocument Load(string path)
    {
        using var reader = XmlReader.Create(path, SafeSettings());
        return XDocument.Load(reader);
    }

    /// <summary>Documentation files are local build output, but no DTD is ever read from one.</summary>
    private static XmlReaderSettings SafeSettings() => new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };

    /// <summary>
    /// The text of a summary as one line: the references (<c>see cref</c>) show the name they point at, and the whitespace is collapsed.
    /// </summary>
    private static string SummaryText(XElement? summary)
    {
        if (summary is null) return string.Empty;

        var text = new StringBuilder();
        AppendText(summary, text);
        string line = Whitespace.Replace(text.ToString(), " ").Trim();
        return line.Length <= MaxSummaryLength ? line : string.Concat(line.AsSpan(0, MaxSummaryLength - 1), "…");
    }

    private static void AppendText(XElement element, StringBuilder into)
    {
        foreach (XNode node in element.Nodes())
        {
            switch (node)
            {
                case XText text:
                    into.Append(text.Value);
                    break;

                case XElement { Name.LocalName: "see" or "seecref" } reference:
                    into.Append(ReferenceName(reference));
                    break;

                case XElement { Name.LocalName: "paramref" or "typeparamref" } parameter:
                    into.Append((string?)parameter.Attribute("name"));
                    break;

                case XElement child:
                    AppendText(child, into);
                    break;
            }
        }
    }

    /// <summary>The name a reference points at: the last segment of its <c>cref</c>, or the keyword of a <c>langword</c>.</summary>
    private static string ReferenceName(XElement reference)
    {
        if ((string?)reference.Attribute("cref") is { Length: > 0 } cref)
        {
            string body = cref.Length > 2 && cref[1] == ':' ? cref[2..] : cref;
            string plain = body.Split('(')[0];
            return plain[(plain.LastIndexOf('.') + 1)..];
        }

        return (string?)reference.Attribute("langword") ?? string.Empty;
    }
}
