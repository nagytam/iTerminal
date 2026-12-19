using System.ComponentModel;
using System.Reflection;
using System.Xml;
using System.Xml.Linq;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Layouts;
using iConsole.Services;
using Microsoft.Extensions.DependencyInjection;

namespace iConsole.Xaml;

/// <summary>
/// Builds an iConsole control tree from XAML-style markup.
///
/// <para>An element is a control: <c>&lt;Label&gt;</c>, <c>&lt;Button&gt;</c>, <c>&lt;TextBox&gt;</c>, <c>&lt;StackPanel&gt;</c>. An
/// attribute is a property of it, converted from text by <see cref="XamlValues"/>. Three markup extensions take the place of
/// a value: <c>{Binding Name}</c> (one-way from the data context, or <c>Mode=TwoWay</c> on a <c>TextBox.Text</c>) and
/// <c>{Command Name}</c> (a <c>Button</c>'s command, looked up by name). A <c>StackPanel</c>'s child element carries its
/// own <c>Size</c>, a <see cref="SizeRule"/>, which is how the panel lays it out. A <c>Name</c> makes the element reachable
/// through <see cref="XamlView.Get{T}"/>.</para>
///
/// <para>This is a runtime reader: it uses reflection and checks as it builds, so a misspelt element or property throws a
/// <see cref="XamlException"/> with its line. A compile-time generator would move those checks to the build; that is the
/// next step, not part of this spike.</para>
/// </summary>
public sealed class XamlLoader
{
    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;

    private readonly Dictionary<string, Func<XElement, LoadState, IControl>> _elements;

    public XamlLoader(IServiceProvider services)
    {
        _services = services;
        _theme = services.GetRequiredService<IThemeService>();
        _elements = new(StringComparer.Ordinal)
        {
            ["StackPanel"] = (_, _) => new StackPanel(_theme),
            ["Label"] = (_, _) => new Label(string.Empty, _theme),
            ["Button"] = (element, state) => new Button(element.Attribute("Title")?.Value ?? string.Empty, WithKey(element, CommandOf(element, state)), _theme),
            ["TextBox"] = (_, _) => new TextBox(
                _services.GetRequiredService<IBeepService>(),
                _services.GetRequiredService<IDateTimeProviderService>(),
                _theme),
        };
    }

    /// <summary>Builds the markup. <paramref name="dataContext"/> is the object the bindings read; <paramref name="commands"/> are the commands the markup names.</summary>
    public XamlView Load(string markup, object? dataContext, IReadOnlyDictionary<string, ICommand> commands)
    {
        XDocument document;
        try
        {
            document = XDocument.Parse(markup, LoadOptions.SetLineInfo);
        }
        catch (XmlException ex)
        {
            throw new XamlException(ex.Message, ex.LineNumber);
        }

        var state = new LoadState(dataContext, commands, new Dictionary<string, IControl>(StringComparer.Ordinal));
        var root = Build(document.Root ?? throw new XamlException("The markup is empty.", 1), state);
        return new XamlView(root, state.Names);
    }

    private sealed record LoadState(object? DataContext, IReadOnlyDictionary<string, ICommand> Commands, Dictionary<string, IControl> Names);

    private IControl Build(XElement element, LoadState state)
    {
        var typeName = element.Name.LocalName;
        if (!_elements.TryGetValue(typeName, out var create))
        {
            throw Error(element, $"Unknown element '{typeName}'.");
        }

        var control = create(element, state);
        ApplyAttributes(element, control, state);

        if (element.Attribute("Name") is { } name && !state.Names.TryAdd(name.Value, control))
        {
            throw Error(element, $"The name '{name.Value}' is used twice.");
        }

        if (control is StackPanel panel)
        {
            foreach (var child in element.Elements())
            {
                panel.Add(Build(child, state), SizeOf(child));
            }
        }
        else if (element.HasElements)
        {
            throw Error(element, $"'{typeName}' takes no child elements.");
        }

        return control;
    }

    private static SizeRule? SizeOf(XElement child)
    {
        if (child.Attribute("Size") is not { } size)
        {
            return null;
        }
        try
        {
            return (SizeRule)XamlValues.Convert(size.Value, typeof(SizeRule))!;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or NotSupportedException)
        {
            throw Error(child, $"'{size.Value}' is not a valid Size: {ex.Message}");
        }
    }

    private static void ApplyAttributes(XElement element, IControl control, LoadState state)
    {
        foreach (var attribute in element.Attributes().Where(a => !a.IsNamespaceDeclaration))
        {
            var name = attribute.Name.LocalName;
            // Size is read by the parent panel; a Button's Command and Key are read by its factory.
            if (name == "Size" || (control is Button && name is "Command" or "Key"))
            {
                continue;
            }

            var extension = XamlExtension.Parse(attribute.Value);
            if (extension is null)
            {
                SetLiteral(element, control, name, attribute.Value);
            }
            else if (extension.Kind == "Binding")
            {
                ApplyBinding(element, control, name, extension, state);
            }
            else
            {
                throw Error(element, $"'{{{extension.Kind}}}' cannot be used for '{name}'.");
            }
        }
    }

    private static void SetLiteral(XElement element, IControl control, string name, string text)
    {
        var property = SettableProperty(element, control, name);
        object? value;
        try
        {
            value = XamlValues.Convert(text, property.PropertyType);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or NotSupportedException)
        {
            throw Error(element, $"'{text}' is not a valid {property.PropertyType.Name} for '{name}': {ex.Message}");
        }
        property.SetValue(control, value);
    }

    private static PropertyInfo SettableProperty(XElement element, object target, string name)
    {
        var property = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        if (property is null || !property.CanWrite)
        {
            throw Error(element, $"'{target.GetType().Name}' has no settable property '{name}'.");
        }
        return property;
    }

    private static void ApplyBinding(XElement element, IControl control, string property, XamlExtension binding, LoadState state)
    {
        var source = state.DataContext ?? throw Error(element, $"'{{Binding {binding.Argument}}}' needs a data context.");
        var sourceProperty = source.GetType().GetProperty(binding.Argument, BindingFlags.Public | BindingFlags.Instance)
            ?? throw Error(element, $"The data context has no property '{binding.Argument}'.");
        var targetProperty = SettableProperty(element, control, property);

        void Pull()
        {
            var value = sourceProperty.GetValue(source);
            targetProperty.SetValue(control, value is null || targetProperty.PropertyType.IsInstanceOfType(value)
                ? value
                : XamlValues.Convert(value.ToString() ?? string.Empty, targetProperty.PropertyType));
        }

        Pull();
        if (source is INotifyPropertyChanged notifying)
        {
            notifying.PropertyChanged += (_, e) =>
            {
                if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == binding.Argument)
                {
                    Pull();
                }
            };
        }

        if (binding.IsTwoWay)
        {
            if (control is not TextBox textBox || property != nameof(TextBox.Text))
            {
                throw Error(element, "Mode=TwoWay is supported on TextBox.Text only.");
            }
            // Writing back to the source raises PropertyChanged, which pulls the same text again: the Text setter ignores an
            // equal value, so the loop ends after one step.
            textBox.ValueChanged += (_, _) => sourceProperty.SetValue(source, textBox.Text);
        }
    }

    private static ICommand CommandOf(XElement element, LoadState state)
    {
        var attribute = element.Attribute("Command")
            ?? throw Error(element, "A Button needs a Command, such as Command=\"{Command Save}\".");
        var extension = XamlExtension.Parse(attribute.Value);
        if (extension is not { Kind: "Command" })
        {
            throw Error(element, $"'{attribute.Value}' is not a {{Command Name}} extension.");
        }
        return state.Commands.TryGetValue(extension.Argument, out var command)
            ? command
            : throw Error(element, $"No command named '{extension.Argument}' was supplied.");
    }

    /// <summary>The button's command, answering to the key of its <c>Key</c> attribute when there is one.</summary>
    private static ICommand WithKey(XElement element, ICommand command)
    {
        if (element.Attribute("Key") is not { } key)
        {
            return command;
        }
        try
        {
            return new KeyedCommand(command, XamlValues.ParseKey(key.Value));
        }
        catch (FormatException ex)
        {
            throw Error(element, $"'{key.Value}' is not a valid Key: {ex.Message}");
        }
    }

    private static XamlException Error(XElement element, string message) =>
        new(message, ((IXmlLineInfo)element).LineNumber);

    /// <summary>A markup extension such as <c>{Binding Name, Mode=TwoWay}</c>: the kind, its argument and its options.</summary>
    private sealed record XamlExtension(string Kind, string Argument, bool IsTwoWay)
    {
        public static XamlExtension? Parse(string value)
        {
            var text = value.Trim();
            if (!text.StartsWith('{') || !text.EndsWith('}'))
            {
                return null;
            }

            var parts = text[1..^1].Split(',', StringSplitOptions.TrimEntries);
            var head = parts[0].Split(' ', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var kind = head.Length > 0 ? head[0] : string.Empty;
            var argument = head.Length > 1 ? head[1] : string.Empty;
            var isTwoWay = parts.Skip(1).Any(part => part.Equals("Mode=TwoWay", StringComparison.OrdinalIgnoreCase));
            return new XamlExtension(kind, argument, isTwoWay);
        }
    }
}
