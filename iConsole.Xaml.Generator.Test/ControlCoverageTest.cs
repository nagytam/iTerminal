using System.Collections.Immutable;
using iConsole.Controls;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace iConsole.Xaml.Generator.Test;

/// <summary>
/// Every public control of iConsole can be named in markup: the generator writes code for an element of each one, with no
/// diagnostic. A control with a constructor the markup cannot fill, or a generic one without its type arguments, fails here.
/// </summary>
[TestClass]
public class ControlCoverageTest
{
    private const string Classes = """
        namespace Demo;

        public sealed partial class Page : iConsole.Xaml.XamlScreen
        {
            public Page(iConsole.Drivers.IConsoleDriver driver, iConsole.Services.IThemeService theme, System.IServiceProvider services)
                : base(driver, theme, services)
            {
            }
        }

        public class Model
        {
            public iConsole.Commands.ICommand Go { get; } = null!;
        }

        // The item of the generic controls: a notifying type, so it meets every constraint an iConsole control puts on T.
        public class Item : System.ComponentModel.INotifyPropertyChanged
        {
            public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        }
        """;

    private sealed class MarkupFile(string path, string text) : AdditionalText
    {
        public override string Path { get; } = path;
        public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(text);
    }

    private static IEnumerable<MetadataReference> References()
    {
        var trusted = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? string.Empty;
        return trusted.Split(Path.PathSeparator)
            .Where(path => path.Length > 0)
            .Select(path => MetadataReference.CreateFromFile(path))
            .Append(MetadataReference.CreateFromFile(typeof(iConsole.Xaml.XamlScreen).Assembly.Location));
    }

    /// <summary>The public, concrete controls of iConsole, with the element and attributes that name each one.</summary>
    private static IEnumerable<(Type Type, string Element)> Controls()
    {
        var types = typeof(Control).Assembly.GetTypes()
            .Where(t => t.IsPublic && t.IsClass && !t.IsAbstract && t.IsSubclassOf(typeof(Control)) && t.Namespace?.StartsWith("iConsole", StringComparison.Ordinal) == true)
            .OrderBy(t => t.FullName, StringComparer.Ordinal);
        foreach (var type in types)
        {
            var name = type.Name;
            var extra = string.Empty;
            if (type.IsGenericType)
            {
                // A generic control names its type argument, as WPF does.
                name = name[..name.IndexOf('`')];
                extra = " x:TypeArguments=\"Demo.Item\"";
            }
            // A constructor flag or number is given by the attribute of the same name, as the generator reads it.
            extra += ValueArguments(type);
            if (typeof(iConsole.Controls.Buttons.Button).IsAssignableFrom(type))
            {
                // A button needs a command: the model's Go, as a binding.
                extra += " Command=\"{Binding Go}\"";
            }
            yield return (type, $"<p:{name} x:Name=\"Probe\"{extra} />");
        }
    }

    /// <summary>The attributes for the value-type parameters of the control's widest public constructor, each with a default value.</summary>
    private static string ValueArguments(Type type)
    {
        var constructor = type.GetConstructors()
            .OrderByDescending(c => c.GetParameters().Length)
            .FirstOrDefault();
        if (constructor is null)
        {
            return string.Empty;
        }
        var attributes = new System.Text.StringBuilder();
        foreach (var parameter in constructor.GetParameters())
        {
            var parameterType = parameter.ParameterType;
            if (parameterType == typeof(bool))
            {
                attributes.Append($" {Capitalize(parameter.Name!)}=\"False\"");
            }
            else if (parameterType.IsEnum)
            {
                attributes.Append($" {Capitalize(parameter.Name!)}=\"{Enum.GetNames(parameterType)[0]}\"");
            }
            else if (parameterType.IsValueType && parameterType.IsPrimitive)
            {
                attributes.Append($" {Capitalize(parameter.Name!)}=\"0\"");
            }
        }
        return attributes.ToString();
    }

    private static string Capitalize(string name) => char.ToUpperInvariant(name[0]) + name.Substring(1);

    [TestMethod]
    public void EveryPublicControl_CanBeNamedInMarkup()
    {
        var failures = new List<string>();
        var count = 0;
        foreach (var (type, element) in Controls())
        {
            count++;
            var page = $"""
                <StackPanel xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:p="clr-namespace:{type.Namespace}" x:Class="Demo.Page" DataType="Demo.Model" Orientation="Vertical">
                  {element}
                </StackPanel>
                """;
            var result = Generate(page);
            var errors = result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.Id + " " + d.GetMessage()).ToList();
            if (errors.Count == 0 && result.Source is null)
            {
                errors.Add("no source");
            }
            // The generated code itself must compile against iConsole, not only the markup be accepted.
            errors.AddRange(result.CompileErrors.Select(e => "compile " + e));
            if (errors.Count > 0)
            {
                failures.Add($"{type.FullName}: {string.Join("; ", errors)}");
            }
        }
        Assert.IsGreaterThan(100, count, "The controls of iConsole were not found.");
        Assert.AreEqual(0, failures.Count, "Controls the markup cannot name:\n" + string.Join("\n", failures));
    }

    /// <summary>
    /// A menu's items are its child elements: they go to <c>MenuItem.Items</c>, its content property, after the menu is created with services
    /// only, as WPF builds a menu. The constructor that takes them as an array is not used.
    /// </summary>
    [TestMethod]
    public void MenuItemChildren_GoToTheContentProperty()
    {
        var page = """
            <StackPanel xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:p="clr-namespace:iConsole.Controls" x:Class="Demo.Page" DataType="Demo.Model" Orientation="Vertical">
              <p:MenuItem x:Name="File" Title="File">
                <p:MenuItem x:Name="Open" Title="Open" />
                <p:MenuItem x:Name="Quit" Title="Quit" Command="{Binding Go}" />
              </p:MenuItem>
            </StackPanel>
            """;
        var result = Generate(page);
        Assert.AreEqual(0, result.Diagnostics.Count(d => d.Severity == DiagnosticSeverity.Error), string.Join("; ", result.Diagnostics.Select(d => d.GetMessage())));
        Assert.AreEqual(0, result.CompileErrors.Count, string.Join("; ", result.CompileErrors));
        Assert.IsFalse(result.Source!.Contains("MenuItem[]", StringComparison.Ordinal), result.Source);
        Assert.IsTrue(result.Source.Contains("c2.Items.Add(c3);", StringComparison.Ordinal), result.Source);
        Assert.IsTrue(result.Source.Contains("c2.Items.Add(c4);", StringComparison.Ordinal), result.Source);
        Assert.IsTrue(result.Source.Contains("c4.Command = model.Go;", StringComparison.Ordinal), result.Source);
        // The root adds File once; the two items are added to File's Items, nowhere else.
        Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(result.Source, @"c1\.Add\(").Count, result.Source);
    }

    /// <summary>The controls of iConsole.Xaml (the bindable lists) can be named in markup as well.</summary>
    [TestMethod]
    public void EveryPublicXamlControl_CanBeNamedInMarkup()
    {
        var types = typeof(XamlScreen).Assembly.GetTypes()
            .Where(t => t.IsPublic && t.IsClass && !t.IsAbstract && t.IsSubclassOf(typeof(Control)))
            .ToList();
        Assert.IsNotEmpty(types);
        foreach (var type in types)
        {
            var name = type.IsGenericType ? type.Name[..type.Name.IndexOf('`')] : type.Name;
            var extra = type.IsGenericType ? " x:TypeArguments=\"Demo.Item\"" : string.Empty;
            var page = $"""
                <StackPanel xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:p="clr-namespace:{type.Namespace}" x:Class="Demo.Page" DataType="Demo.Model">
                  <p:{name} x:Name="Probe"{extra} />
                </StackPanel>
                """;
            var result = Generate(page);
            var errors = result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.GetMessage()).Concat(result.CompileErrors).ToList();
            Assert.AreEqual(0, errors.Count, type.FullName + ": " + string.Join("; ", errors));
        }
    }

    private sealed record Result(string? Source, ImmutableArray<Diagnostic> Diagnostics, IReadOnlyList<string> CompileErrors);

    private static Result Generate(string page)
    {
        var compilation = CSharpCompilation.Create("Demo",
            [CSharpSyntaxTree.ParseText(Classes)],
            References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var driver = CSharpGeneratorDriver.Create(
            [new XamlSourceGenerator().AsSourceGenerator()],
            [new MarkupFile("Views/Page.xaml", page)]);
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation);
        var run = driver.GetRunResult();
        var source = run.GeneratedTrees.Length == 0 ? null : run.GeneratedTrees[0].GetText().ToString();
        var updated = compilation.AddSyntaxTrees(run.GeneratedTrees);
        var compileErrors = updated.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => d.GetMessage())
            .Distinct()
            .ToList();
        return new Result(source, run.Results.SelectMany(r => r.Diagnostics).ToImmutableArray(), compileErrors);
    }
}
