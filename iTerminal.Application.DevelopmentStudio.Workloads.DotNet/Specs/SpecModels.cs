namespace iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Specs;

/// <summary>What a row of a feature file is: its background, a rule that groups scenarios, a scenario, or a step.</summary>
public enum SpecItemKind { Background, Rule, Scenario, Step }

/// <summary>
/// One feature file of the Spec Explorer: the <c>Feature:</c> line and the items under it. <see cref="Path"/> is the file;
/// <see cref="RelativePath"/> is the file as the folder names it, for the row. <see cref="Line"/> is the 1-based line of the
/// <c>Feature:</c> keyword.
/// </summary>
public sealed record SpecFeature(string Path, string RelativePath, string Name, int Line, IReadOnlyList<SpecItem> Items);

/// <summary>
/// A background, rule, scenario or step of a feature. A background, rule or scenario lists its children (the steps of a
/// scenario, the scenarios of a rule); a step has none. <see cref="Keyword"/> is the word as the file writes it (<c>Scenario
/// Outline</c>, <c>And</c>), and <see cref="Text"/> the rest of the line. <see cref="Binding"/> is set on a step that a step
/// definition matches, and is null for an undefined step.
/// </summary>
public sealed record SpecItem(SpecItemKind Kind, string Keyword, string Text, int Line, IReadOnlyList<SpecItem> Children)
{
    /// <summary>The step definition a step runs with, or null when no step definition matches it.</summary>
    public SpecBinding? Binding { get; init; }
}

/// <summary>
/// A step definition found in a C# file: the <c>[Given]</c>, <c>[When]</c>, <c>[Then]</c> or <c>[StepDefinition]</c> attribute
/// (<see cref="Keyword"/>), the expression it matches (<see cref="Pattern"/>), and the file, line and method it sits on.
/// </summary>
public sealed record SpecBinding(string Path, int Line, string Keyword, string Pattern, string Method);
