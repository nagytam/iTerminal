using System.Text;
using System.Text.RegularExpressions;

namespace iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Documentation;

/// <summary>
/// Builds the Document Explorer tree from the members of an XML documentation file. The file lists members by their documentation
/// ID (<c>T:Ns.Type</c>, <c>M:Ns.Type.Method(System.String)</c>, <c>P:</c>, <c>F:</c>, <c>E:</c>); the tree is the project, then the
/// namespaces, the types nested in them, and the members of each type. A type is known from its own entry or from a member under it.
/// </summary>
/// <remarks>
/// The file does not say whether a type is a class, an interface or an enum, so types are shown by name alone. A type that is only
/// known through a nested type's ID, with no entry of its own, is shown with no summary.
/// </remarks>
public static partial class XmlDocumentationTree
{
    /// <summary>Builds the tree of one project. <paramref name="entries"/> are the documentation IDs with their summaries.</summary>
    public static DocumentationNode Build(string projectKey, string projectName, IEnumerable<(string Id, string Summary)> entries)
    {
        Dictionary<string, string> typeSummaries = new(StringComparer.Ordinal);
        List<(string Owner, string Id, string Name, string Summary)> members = [];
        foreach ((string id, string summary) in entries)
        {
            if (id.Length < 3 || id[1] != ':') continue;
            string body = id[2..];
            switch (id[0])
            {
                case 'T':
                    typeSummaries.TryAdd(body, summary);
                    break;

                case 'M' or 'P' or 'F' or 'E':
                    if (MemberOwner(id[0], body) is not { } member) continue;
                    members.Add((member.Owner, id, member.Name, summary));
                    break;
            }
        }

        var builder = new Builder(projectKey, projectName, typeSummaries, members.Select(member => member.Owner));
        foreach (string type in typeSummaries.Keys.OrderBy(name => name, StringComparer.Ordinal)) builder.EnsureType(type);
        foreach ((string owner, string id, string name, string summary) in members) builder.AddMember(owner, id, name, summary);
        return builder.ToRecord();
    }

    /// <summary>The owning type and the shown signature of a member ID body, or null when the ID names no owner.</summary>
    private static (string Owner, string Name)? MemberOwner(char prefix, string body)
    {
        int paren = body.IndexOf('(');
        string head = paren < 0 ? body : body[..paren];
        string? parameters = paren < 0 ? null : body[(paren + 1)..].TrimEnd(')');
        int dot = head.LastIndexOf('.');
        if (dot < 1 || dot == head.Length - 1) return null;

        string owner = head[..dot];
        string name = MemberName(head[(dot + 1)..]);
        return (owner, prefix switch
        {
            'M' => name + "(" + (parameters is null ? string.Empty : SimplifyParameters(parameters)) + ")",
            'P' when parameters is not null => name + "[" + SimplifyParameters(parameters) + "]",
            _ => name,
        });
    }

    /// <summary>A member's name as shown: a constructor is <c>.ctor</c>, an explicit implementation is <c>Interface.Member</c>, and a generic method's arity is spelled out.</summary>
    private static string MemberName(string raw)
    {
        if (raw.StartsWith('#')) return "." + raw[1..];
        if (raw.Contains('#'))
        {
            string[] parts = raw.Split('#');
            return parts[^2] + "." + parts[^1];
        }

        return DisplayName(raw);
    }

    /// <summary>A type or member name with its generic arity spelled out: <c>Box`1</c> is <c>Box&lt;T1&gt;</c>.</summary>
    private static string DisplayName(string raw)
    {
        Match match = GenericArity().Match(raw);
        if (!match.Success) return raw;

        int arity = int.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
        return match.Groups[1].Value + "<" + string.Join(", ", Enumerable.Range(1, arity).Select(index => "T" + index)) + ">";
    }

    /// <summary>The parameter list as shown: the namespaces are dropped, and <c>{}</c> is <c>&lt;&gt;</c>, arrays are <c>[]</c>.</summary>
    private static string SimplifyParameters(string inner)
    {
        var parameters = new List<string>();
        var current = new StringBuilder();
        int depth = 0;
        foreach (char character in inner)
        {
            switch (character)
            {
                case ',' when depth == 0:
                    parameters.Add(SimplifyType(current.ToString()));
                    current.Clear();
                    continue;
                case '{' or '[' or '(':
                    depth++;
                    break;
                case '}' or ']' or ')':
                    depth--;
                    break;
            }

            current.Append(character);
        }

        if (current.Length > 0) parameters.Add(SimplifyType(current.ToString()));
        return string.Join(", ", parameters);
    }

    private static string SimplifyType(string type)
    {
        string shown = type.Replace("@", string.Empty).Replace('{', '<').Replace('}', '>').Trim();
        shown = ArrayDimensions().Replace(shown, "[]");
        shown = QualifiedPrefix().Replace(shown, string.Empty);
        return GenericParameterReference().Replace(shown, "T$1");
    }

    /// <summary>The last segment of a dotted name.</summary>
    private static string ShortName(string name) => name[(name.LastIndexOf('.') + 1)..];

    [GeneratedRegex(@"^(.+?)`+(\d+)$")]
    private static partial Regex GenericArity();

    [GeneratedRegex(@"\[[^\]]*\]")]
    private static partial Regex ArrayDimensions();

    [GeneratedRegex(@"(?:[A-Za-z_]\w*\.)+")]
    private static partial Regex QualifiedPrefix();

    [GeneratedRegex(@"`{1,2}(\d+)")]
    private static partial Regex GenericParameterReference();

    /// <summary>Assembles the nodes. Namespaces and types are created on first use, so a member can name a type that has no entry.</summary>
    private sealed class Builder
    {
        private readonly Dictionary<string, string> _typeSummaries;
        private readonly HashSet<string> _knownTypes;
        private readonly Dictionary<string, MutableNode> _namespaces = new(StringComparer.Ordinal);
        private readonly Dictionary<string, MutableNode> _types = new(StringComparer.Ordinal);
        private readonly MutableNode _root;

        public Builder(string projectKey, string projectName, Dictionary<string, string> typeSummaries, IEnumerable<string> memberOwners)
        {
            _typeSummaries = typeSummaries;
            _knownTypes = new HashSet<string>(typeSummaries.Keys, StringComparer.Ordinal);
            _knownTypes.UnionWith(memberOwners);
            _root = new MutableNode(projectKey, projectName, DocumentationNodeKind.Project, string.Empty);
        }

        public MutableNode EnsureType(string name)
        {
            if (_types.TryGetValue(name, out MutableNode? existing)) return existing;

            string? outer = LongestKnownTypePrefix(name);
            if (outer is null)
            {
                int dot = name.LastIndexOf('.');
                MutableNode parent = dot < 0 ? _root : EnsureNamespace(name[..dot]);
                return AddType(parent, name);
            }

            // A namespace cannot sit inside a type, so the segments between a type and a nested type are nested types too.
            MutableNode current = EnsureType(outer);
            int start = outer.Length + 1;
            while (true)
            {
                int dot = name.IndexOf('.', start);
                if (dot < 0) return AddType(current, name);

                string intermediate = name[..dot];
                current = _types.TryGetValue(intermediate, out MutableNode? nested) ? nested : AddType(current, intermediate);
                start = dot + 1;
            }
        }

        public void AddMember(string owner, string id, string name, string summary) =>
            EnsureType(owner).Children.Add(new MutableNode(id, name, DocumentationNodeKind.Member, summary));

        public DocumentationNode ToRecord() => _root.ToRecord();

        private MutableNode EnsureNamespace(string name)
        {
            if (_namespaces.TryGetValue(name, out MutableNode? existing)) return existing;

            int dot = name.LastIndexOf('.');
            MutableNode parent = dot < 0 ? _root : EnsureNamespace(name[..dot]);
            var node = new MutableNode("N:" + name, ShortName(name), DocumentationNodeKind.Namespace, string.Empty);
            parent.Children.Add(node);
            _namespaces[name] = node;
            return node;
        }

        private MutableNode AddType(MutableNode parent, string fullName)
        {
            string summary = _typeSummaries.GetValueOrDefault(fullName, string.Empty);
            var node = new MutableNode("T:" + fullName, DisplayName(ShortName(fullName)), DocumentationNodeKind.Type, summary);
            parent.Children.Add(node);
            _types[fullName] = node;
            return node;
        }

        /// <summary>The longest dotted prefix of <paramref name="name"/> that is a known type, which is then the type's outer type.</summary>
        private string? LongestKnownTypePrefix(string name)
        {
            for (int dot = name.LastIndexOf('.'); dot > 0; dot = name.LastIndexOf('.', dot - 1))
            {
                string prefix = name[..dot];
                if (_knownTypes.Contains(prefix)) return prefix;
            }

            return null;
        }
    }

    /// <summary>A node while the tree is assembled. Its children are sorted when it becomes a record.</summary>
    private sealed class MutableNode(string key, string name, DocumentationNodeKind kind, string summary)
    {
        public string Name { get; } = name;

        public DocumentationNodeKind Kind { get; } = kind;

        public List<MutableNode> Children { get; } = [];

        private string Key { get; } = key;

        private string Summary { get; } = summary;

        public DocumentationNode ToRecord() => new(
            Key,
            Name,
            Kind,
            Summary,
            Children.OrderBy(child => child.Kind).ThenBy(child => child.Name, StringComparer.Ordinal).Select(child => child.ToRecord()).ToList());
    }
}
