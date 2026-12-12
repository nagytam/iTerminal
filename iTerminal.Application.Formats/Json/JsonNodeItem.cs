using iConsole.Model;

namespace iTerminal.Application.Formats.Json;

/// <summary>
/// A node of a JSON document shown in a <see cref="iConsole.Controls.TreeView"/>: an object, an array, or a value. An
/// object or an array with contents has children; a value, or an empty object or array, is a leaf.
/// </summary>
public class JsonNodeItem(JsonNodeItem? parent, string name) : HierarchicalItemModel(parent, name);
