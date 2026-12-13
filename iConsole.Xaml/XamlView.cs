using iConsole.Controls;

namespace iConsole.Xaml;

/// <summary>A loaded markup document: its root control and every element that has a <c>Name</c>.</summary>
public sealed class XamlView(IControl root, IReadOnlyDictionary<string, IControl> names)
{
    public IControl Root { get; } = root;

    /// <summary>The named elements, by name. <see cref="Get{T}"/> returns one as its control type.</summary>
    public IReadOnlyDictionary<string, IControl> Names { get; } = names;

    /// <summary>The named element, as its control type. A missing name or a different type throws, so a typo fails the test, not the page.</summary>
    public T Get<T>(string name) where T : class, IControl =>
        Names.TryGetValue(name, out var control) && control is T typed
            ? typed
            : throw new KeyNotFoundException($"No element named '{name}' of type {typeof(T).Name}.");
}
