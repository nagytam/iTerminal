using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

/// <summary>What a row of the SQL Object Explorer stands for.</summary>
public enum SqlNodeKind
{
    /// <summary>A saved connection (connected or not).</summary>
    Connection,

    Database,

    /// <summary>A folder of objects or of an object's parts: Tables, Views, Columns, Indexes, Foreign keys.</summary>
    Group,

    /// <summary>A table, view, stored procedure or function.</summary>
    Object,

    Column,

    Index,

    ForeignKey,

    /// <summary>A line that says something (loading, nothing found, an error).</summary>
    Note,
}

/// <summary>
/// A node of the Object Explorer tree. Its children are loaded from the server when it is first expanded: <see cref="Loaded"/>
/// says whether they are. Nodes are kept while the connection lasts, so a collapse and an expand do not ask the server again.
/// </summary>
public sealed class SqlExplorerNode(SqlNodeKind kind, string text, SqlExplorerNode? parent = null)
{
    public SqlNodeKind Kind { get; } = kind;

    public string Text { get; set; } = text;

    public SqlExplorerNode? Parent { get; } = parent;

    public List<SqlExplorerNode> Children { get; } = [];

    /// <summary>The connection a connection row stands for.</summary>
    public SqlConnectionProfile? Profile { get; init; }

    /// <summary>The database an object, group or column belongs to.</summary>
    public string Database { get; init; } = string.Empty;

    /// <summary>The object of an object row, which its details are loaded for.</summary>
    public SqlObject? Item { get; init; }

    public bool Expandable { get; init; }

    public bool Expanded { get; set; }

    public bool Loaded { get; set; }

    /// <summary>The root of the node's connection, or the node itself when it is a connection row.</summary>
    public SqlExplorerNode Root => Parent is null ? this : Parent.Root;
}

/// <summary>One line of the explorer: the node, its depth, and the text the list shows.</summary>
public sealed record SqlExplorerRow(SqlExplorerNode Node, int Depth, string Display)
{
    public override string ToString() => Display;
}

/// <summary>Flattens the tree into the rows the list shows: an expanded node's children follow it, indented.</summary>
public static class SqlExplorerFlattener
{
    public const string ExpandedGlyph = "▾";

    public const string CollapsedGlyph = "▸";

    public static IReadOnlyList<SqlExplorerRow> Flatten(IEnumerable<SqlExplorerNode> roots)
    {
        var rows = new List<SqlExplorerRow>();
        foreach (SqlExplorerNode root in roots)
        {
            Add(root, 0, rows);
        }

        return rows;
    }

    private static void Add(SqlExplorerNode node, int depth, List<SqlExplorerRow> rows)
    {
        string glyph = node.Expandable ? (node.Expanded ? ExpandedGlyph : CollapsedGlyph) : " ";
        rows.Add(new SqlExplorerRow(node, depth, new string(' ', depth * 2) + glyph + " " + node.Text));
        if (!node.Expanded) return;
        foreach (SqlExplorerNode child in node.Children)
        {
            Add(child, depth + 1, rows);
        }
    }
}
