using System.Collections.Concurrent;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using iConsole.Controls;

namespace iConsole.Markup;

/// <summary>A change of a dependency property's effective value on one object.</summary>
public sealed class DependencyPropertyChangedEventArgs(DependencyProperty property, object? oldValue, object? newValue) : EventArgs
{
    public DependencyProperty Property { get; } = property;

    public object? OldValue { get; } = oldValue;

    public object? NewValue { get; } = newValue;
}

/// <summary>
/// What a dependency property is when nothing set it, and what happens when it changes: <paramref name="propertyChanged"/> runs after the
/// effective value on an object changed; <paramref name="coerceValue"/> turns a value being set into the one stored, such as a number
/// clamped into its range.
/// </summary>
public sealed class PropertyMetadata(
    object? defaultValue = null,
    Action<object, DependencyPropertyChangedEventArgs>? propertyChanged = null,
    Func<object, object?, object?>? coerceValue = null)
{
    /// <summary>The value of an object that has none set, and that inherits none.</summary>
    public object? DefaultValue { get; } = defaultValue;

    public Action<object, DependencyPropertyChangedEventArgs>? PropertyChanged { get; } = propertyChanged;

    public Func<object, object?, object?>? CoerceValue { get; } = coerceValue;

    /// <summary>
    /// A control with no value of its own takes its parent's (and so on up the tree), as WPF's <c>FrameworkPropertyMetadataOptions.Inherits</c>:
    /// set once on a dialog, the value reaches every control in it.
    /// </summary>
    public bool Inherits { get; init; }

    /// <summary>A change repaints the control the value is on.</summary>
    public bool AffectsRender { get; init; }
}

/// <summary>
/// A property whose value lives outside the object it is on, the way WPF's dependency properties do: it has a default, a change callback,
/// coercion and validation, it can be inherited down the control tree, and it can be attached to any object (<c>DockPanel.Dock</c> on a
/// child). A control declares one as a static field and wraps it in an ordinary property, which markup sets and binds as any other:
/// <code>
/// public static readonly DependencyProperty HeaderProperty =
///     DependencyProperty.Register(nameof(Header), typeof(string), typeof(Card), new PropertyMetadata(string.Empty));
///
/// public string Header
/// {
///     get => (string)HeaderProperty.GetValue(this)!;
///     set => HeaderProperty.SetValue(this, value);
/// }
/// </code>
/// An attached property is registered with <see cref="RegisterAttached"/> and exposed through static <c>SetName</c> and <c>GetName</c>
/// methods on its owner, which markup calls for <c>Owner.Name="value"</c>. The values are kept per object in a weak table, so any object
/// can carry them, an iConsole <see cref="Control"/> included, without deriving from a base class; <see cref="DependencyObject"/> is a
/// base for the models that want <c>GetValue</c>/<c>SetValue</c> as members and a <c>PropertyChanged</c> event that reports them.
/// </summary>
public sealed class DependencyProperty
{
    private static readonly ConcurrentDictionary<(Type Owner, string Name), DependencyProperty> Registry = new();
    private static readonly ConditionalWeakTable<object, ValueStore> Stores = new();

    private DependencyProperty(string name, Type propertyType, Type ownerType, PropertyMetadata metadata, Func<object?, bool>? validate, bool isAttached)
    {
        Name = name;
        PropertyType = propertyType;
        OwnerType = ownerType;
        Metadata = metadata;
        ValidateValue = validate;
        IsAttached = isAttached;
        DefaultValue = metadata.DefaultValue ?? (propertyType.IsValueType && Nullable.GetUnderlyingType(propertyType) is null
            ? Activator.CreateInstance(propertyType)
            : null);
        if (!IsValidType(DefaultValue) || (validate is not null && !validate(DefaultValue)))
        {
            throw new ArgumentException($"The default value of {ownerType.Name}.{name} is not a valid {propertyType.Name}.", nameof(metadata));
        }
    }

    public string Name { get; }

    public Type PropertyType { get; }

    public Type OwnerType { get; }

    public PropertyMetadata Metadata { get; }

    /// <summary>False for a value the property never takes; <see cref="SetValue"/> then throws.</summary>
    public Func<object?, bool>? ValidateValue { get; }

    /// <summary>Registered with <see cref="RegisterAttached"/>: set on objects other than its owner's.</summary>
    public bool IsAttached { get; }

    /// <summary>The metadata's default, or the type's default (0, false) for a value type with none.</summary>
    public object? DefaultValue { get; }

    /// <summary>Registers a property of <paramref name="ownerType"/>; a name registers once per owner.</summary>
    public static DependencyProperty Register(string name, Type propertyType, Type ownerType, PropertyMetadata? metadata = null, Func<object?, bool>? validate = null) =>
        Add(new DependencyProperty(name, propertyType, ownerType, metadata ?? new PropertyMetadata(), validate, isAttached: false));

    /// <summary>Registers a property that <paramref name="ownerType"/> attaches to other objects, such as a layout rule on a panel's child.</summary>
    public static DependencyProperty RegisterAttached(string name, Type propertyType, Type ownerType, PropertyMetadata? metadata = null, Func<object?, bool>? validate = null) =>
        Add(new DependencyProperty(name, propertyType, ownerType, metadata ?? new PropertyMetadata(), validate, isAttached: true));

    /// <summary>The property of <paramref name="ownerType"/> or one of its bases named <paramref name="name"/>, or null.</summary>
    public static DependencyProperty? FromName(Type ownerType, string name)
    {
        for (var type = ownerType; type is not null; type = type.BaseType)
        {
            // A registration runs in the owner's static constructor: make sure it ran before looking.
            RuntimeHelpers.RunClassConstructor(type.TypeHandle);
            if (Registry.TryGetValue((type, name), out var property))
            {
                return property;
            }
        }
        return null;
    }

    /// <summary>
    /// The effective value on <paramref name="target"/>: its own value, else (for an inheriting property) the nearest parent's, else the
    /// default.
    /// </summary>
    public object? GetValue(object target)
    {
        ArgumentNullException.ThrowIfNull(target);
        for (object? current = target; current is not null; current = Metadata.Inherits ? (current as IControl)?.Parent : null)
        {
            if (Stores.TryGetValue(current, out var store) && store.TryGet(this, out var value))
            {
                return value;
            }
        }
        return DefaultValue;
    }

    /// <summary>Whether <paramref name="target"/> has a value of its own, as opposed to an inherited or default one.</summary>
    public bool IsSet(object target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return Stores.TryGetValue(target, out var store) && store.TryGet(this, out _);
    }

    /// <summary>
    /// Sets <paramref name="target"/>'s own value: checked against the type and the validation callback (an invalid value throws), then
    /// coerced. When the effective value changed, the change callback, the value-changed handlers and, on a <see cref="DependencyObject"/>,
    /// <c>PropertyChanged</c> run; for an inheriting property, so do those of the controls below that take the value from it.
    /// </summary>
    public void SetValue(object target, object? value)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!IsValidType(value))
        {
            throw new ArgumentException($"{OwnerType.Name}.{Name} takes a {PropertyType.Name}, not {(value is null ? "null" : "a " + value.GetType().Name)}.", nameof(value));
        }
        if (ValidateValue is not null && !ValidateValue(value))
        {
            throw new ArgumentException($"'{value}' is not a valid value of {OwnerType.Name}.{Name}.", nameof(value));
        }
        var coerced = Metadata.CoerceValue is { } coerce ? coerce(target, value) : value;
        Change(target, () => Stores.GetOrCreateValue(target).Set(this, coerced));
    }

    /// <summary>Removes <paramref name="target"/>'s own value: it inherits or takes the default again.</summary>
    public void ClearValue(object target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (Stores.TryGetValue(target, out var store))
        {
            Change(target, () => store.Remove(this));
        }
    }

    /// <summary>Runs the coercion again on <paramref name="target"/>'s own value, after what it depends on changed (a maximum, say).</summary>
    public void CoerceValue(object target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (Metadata.CoerceValue is { } coerce && Stores.TryGetValue(target, out var store) && store.TryGet(this, out var value))
        {
            Change(target, () => store.Set(this, coerce(target, value)));
        }
    }

    /// <summary>Calls <paramref name="handler"/> whenever the effective value on <paramref name="target"/> changes; what a TwoWay binding listens to.</summary>
    public void AddValueChanged(object target, EventHandler<DependencyPropertyChangedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(handler);
        Stores.GetOrCreateValue(target).AddHandler(this, handler);
    }

    public void RemoveValueChanged(object target, EventHandler<DependencyPropertyChangedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (Stores.TryGetValue(target, out var store))
        {
            store.RemoveHandler(this, handler);
        }
    }

    public override string ToString() => $"{OwnerType.Name}.{Name}";

    private static DependencyProperty Add(DependencyProperty property)
    {
        if (!Registry.TryAdd((property.OwnerType, property.Name), property))
        {
            throw new ArgumentException($"{property.OwnerType.Name} already has a dependency property named {property.Name}.", nameof(property));
        }
        return property;
    }

    private bool IsValidType(object? value) =>
        value is null
            ? !PropertyType.IsValueType || Nullable.GetUnderlyingType(PropertyType) is not null
            : PropertyType.IsInstanceOfType(value);

    /// <summary>Applies a change of <paramref name="target"/>'s own value and reports what it changed, there and below it.</summary>
    private void Change(object target, Action apply)
    {
        var before = Metadata.Inherits ? Snapshot(target) : [(target, GetValue(target))];
        apply();
        foreach (var (affected, old) in before)
        {
            var now = GetValue(affected);
            if (!Equals(old, now))
            {
                Raise(affected, new DependencyPropertyChangedEventArgs(this, old, now));
            }
        }
    }

    /// <summary>The target and every control below it that takes this inherited value from it, with the value each has now.</summary>
    private List<(object Target, object? Value)> Snapshot(object target)
    {
        var result = new List<(object, object?)> { (target, GetValue(target)) };
        if (target is IControl control)
        {
            Collect(control, result);
        }
        return result;
    }

    private void Collect(IControl control, List<(object, object?)> result)
    {
        // A child with a value of its own stops the inheritance, for it and for everything below it.
        foreach (var child in control.Controls.ToList().Where(child => !IsSet(child)))
        {
            result.Add((child, GetValue(child)));
            Collect(child, result);
        }
    }

    private void Raise(object target, DependencyPropertyChangedEventArgs e)
    {
        Metadata.PropertyChanged?.Invoke(target, e);
        if (Stores.TryGetValue(target, out var store))
        {
            store.Notify(target, e);
        }
        if (target is DependencyObject dependencyObject)
        {
            dependencyObject.RaisePropertyChanged(Name);
        }
        if (Metadata.AffectsRender && target is Control control)
        {
            control.Refresh();
        }
    }

    /// <summary>The values set on one object, and the handlers listening to them.</summary>
    private sealed class ValueStore
    {
        private readonly Lock _lock = new();
        private readonly Dictionary<DependencyProperty, object?> _values = [];
        private readonly Dictionary<DependencyProperty, EventHandler<DependencyPropertyChangedEventArgs>> _handlers = [];

        public bool TryGet(DependencyProperty property, out object? value)
        {
            lock (_lock)
            {
                return _values.TryGetValue(property, out value);
            }
        }

        public void Set(DependencyProperty property, object? value)
        {
            lock (_lock)
            {
                _values[property] = value;
            }
        }

        public void Remove(DependencyProperty property)
        {
            lock (_lock)
            {
                _values.Remove(property);
            }
        }

        public void AddHandler(DependencyProperty property, EventHandler<DependencyPropertyChangedEventArgs> handler)
        {
            lock (_lock)
            {
                _handlers[property] = _handlers.TryGetValue(property, out var existing) ? existing + handler : handler;
            }
        }

        public void RemoveHandler(DependencyProperty property, EventHandler<DependencyPropertyChangedEventArgs> handler)
        {
            lock (_lock)
            {
                if (_handlers.TryGetValue(property, out var existing))
                {
                    var remaining = existing - handler;
                    if (remaining is null)
                    {
                        _handlers.Remove(property);
                    }
                    else
                    {
                        _handlers[property] = remaining;
                    }
                }
            }
        }

        public void Notify(object target, DependencyPropertyChangedEventArgs e)
        {
            EventHandler<DependencyPropertyChangedEventArgs>? handler;
            lock (_lock)
            {
                _handlers.TryGetValue(e.Property, out handler);
            }
            handler?.Invoke(target, e);
        }
    }
}

/// <summary>
/// A base for an object whose properties are dependency properties: <see cref="GetValue"/> and <see cref="SetValue"/> as members, and
/// <see cref="PropertyChanged"/> raised for every change of one, so a page binds to it as to any notifying model.
/// </summary>
public abstract class DependencyObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public object? GetValue(DependencyProperty property) => property.GetValue(this);

    public void SetValue(DependencyProperty property, object? value) => property.SetValue(this, value);

    public void ClearValue(DependencyProperty property) => property.ClearValue(this);

    internal void RaisePropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
