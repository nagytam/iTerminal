using System.Reflection;
namespace iTerminal.Presentation.Services.DialogCommands;

/// <summary>
/// Names the <see cref="DialogCommandKind"/> a command class is built for. The kinds are how Presentation refers to a
/// command whose class lives in a XAML project above Presentation, so Presentation can still tell the commands apart.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class CommandKindAttribute(DialogCommandKind kind) : Attribute
{
    public DialogCommandKind Kind { get; } = kind;

    /// <summary>The kind of a command, or null for a command that names none.</summary>
    public static DialogCommandKind? KindOf(object? command) =>
        command?.GetType().GetCustomAttribute<CommandKindAttribute>()?.Kind;
}
