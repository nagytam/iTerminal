using System.Collections.Immutable;
using iConsole.Xaml.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace iConsole.Xaml.Generator.Test;

/// <summary>
/// The generator on its own: the code it writes for a page, and the diagnostics it reports for a broken one. Each test runs the
/// generator over one page in a small compilation that has iConsole and the view model the page binds to.
/// </summary>
[TestClass]
public class XamlSourceGeneratorTest
{
    private const string Classes = """
        namespace Demo;

        public partial class Page : iConsole.Xaml.XamlScreen
        {
            public Page(iConsole.Drivers.IConsoleDriver driver, iConsole.Services.IThemeService theme, System.IServiceProvider services)
                : base(driver, theme, services)
            {
            }

            public iConsole.Commands.ICommand Save { get; } = null!;

            private void OnChanged(object? sender, System.EventArgs e)
            {
            }
        }

        // A control with a dependency property: markup sets and binds it as any property, and TwoWay listens to its changes.
        public class Card : iConsole.Controls.Control
        {
            public static readonly iConsole.Markup.DependencyProperty HeaderProperty =
                iConsole.Markup.DependencyProperty.Register(nameof(Header), typeof(string), typeof(Card), new iConsole.Markup.PropertyMetadata(""));

            public Card(iConsole.Services.IThemeService themeService)
                : base(themeService)
            {
            }

            public string Header
            {
                get => (string)HeaderProperty.GetValue(this)!;
                set => HeaderProperty.SetValue(this, value);
            }
        }

        // The owner of attached properties: Side is a dependency property with Get and Set; Note has only a setter.
        public static class Dock
        {
            public static readonly iConsole.Markup.DependencyProperty SideProperty =
                iConsole.Markup.DependencyProperty.RegisterAttached("Side", typeof(int), typeof(Dock));

            public static void SetSide(iConsole.Controls.IControl target, int value) => SideProperty.SetValue(target, value);

            public static int GetSide(iConsole.Controls.IControl target) => (int)SideProperty.GetValue(target)!;

            public static void SetNote(iConsole.Controls.IControl target, string value)
            {
            }
        }

        public partial class Popup : iConsole.Xaml.XamlDialog
        {
            public Popup(iConsole.Services.IThemeService theme)
                : base("Popup", theme)
            {
            }
        }

        // A page class that cannot host markup: it has no SetMarkupRoot.
        public partial class Plain
        {
        }

        public static class Shared
        {
            public const string Greeting = "Hello";
            public static iConsole.Display.Color Accent { get; } = iConsole.Display.Color.Yellow;
            public static iConsole.Xaml.IValueConverter Upper { get; } = null!;
            public static iConsole.Commands.ICommand Quit { get; } = null!;
            public static int Answer = 42;
        }

        // A control the markup can only build through its constructor: the children and the caption are constructor arguments.
        public class Strip : iConsole.Controls.Control
        {
            public Strip(string title, System.Collections.Generic.IEnumerable<iConsole.Controls.Label> labels, iConsole.Services.IThemeService themeService)
                : base(themeService)
            {
            }
        }

        public class Model : System.ComponentModel.INotifyPropertyChanged
        {
            public string Name { get; set; } = "";
            public bool Enabled { get; set; }
            public System.Collections.Generic.List<string> Lines { get; } = new();
            public string Greeting { get; private set; } = "";
            public int Count { get; set; }
            public iConsole.Commands.ICommand Go { get; } = null!;
            public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        }
        """;

    private const string Header = """
        <StackPanel xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Demo.Page" DataType="Demo.Model" Orientation="Vertical">
        """;

    private sealed class MarkupFile(string path, string text) : AdditionalText
    {
        public override string Path { get; } = path;

        public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(text);
    }

    /// <summary>The generator's output: the page's source, the diagnostics, and the C# errors of the compilation with the source added.</summary>
    private sealed record Result(string? Source, ImmutableArray<Diagnostic> Diagnostics, IReadOnlyList<string> CompileErrors);

    /// <summary>The MSBuild metadata of the additional files, as the targets pass it: build_metadata.AdditionalFiles.ConsoleXamlPage.</summary>
    private sealed class Options(IReadOnlyDictionary<string, string> values) : AnalyzerConfigOptions
    {
        public override bool TryGetValue(string key, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? value) =>
            values.TryGetValue(key, out value);
    }

    private sealed class OptionsProvider(IReadOnlyDictionary<string, string> fileValues) : AnalyzerConfigOptionsProvider
    {
        private static readonly Options Empty = new(new Dictionary<string, string>());

        public override AnalyzerConfigOptions GlobalOptions => Empty;

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => Empty;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => new Options(fileValues);
    }

    /// <summary>Runs the generator over a whole page.</summary>
    private static Result Document(string page, IReadOnlyDictionary<string, string>? metadata = null)
    {
        var compilation = CSharpCompilation.Create(
            "Demo",
            [CSharpSyntaxTree.ParseText(Classes)],
            References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var driver = CSharpGeneratorDriver.Create(
            [new XamlSourceGenerator().AsSourceGenerator()],
            [new MarkupFile("Views/Page.xaml", page)],
            optionsProvider: metadata is null ? null : new OptionsProvider(metadata));
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation);
        var run = driver.GetRunResult();

        var source = run.GeneratedTrees.Length == 0 ? null : run.GeneratedTrees[0].GetText().ToString();
        var compileErrors = compilation.AddSyntaxTrees(run.GeneratedTrees).GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => d.ToString())
            .ToList();
        return new Result(source, run.Results.SelectMany(r => r.Diagnostics).ToImmutableArray(), compileErrors);
    }

    /// <summary>Every assembly of the test run, so iConsole's own dependencies resolve the way they do in the application.</summary>
    private static IEnumerable<MetadataReference> References()
    {
        var trusted = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? string.Empty;
        return trusted.Split(Path.PathSeparator)
            .Where(path => path.Length > 0)
            .Select(path => MetadataReference.CreateFromFile(path))
            .Append(MetadataReference.CreateFromFile(typeof(iConsole.Xaml.XamlScreen).Assembly.Location));
    }

    /// <summary>Runs the generator over a page with the standard header, around the elements of <paramref name="body"/>.</summary>
    private static Result Generate(string body, string header = Header) => Document(header + "\n" + body + "\n</StackPanel>");

    private static void Contains(string actual, string expected) =>
        Assert.IsTrue(actual.Contains(expected, StringComparison.Ordinal), $"Expected the output to contain:\n{expected}\n\nOutput:\n{actual}");

    private static Diagnostic Single(Result result, string id)
    {
        var errors = result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.AreEqual(1, errors.Length, "Expected exactly one error, got: " + string.Join("; ", errors.Select(e => e.GetMessage())));
        Assert.AreEqual(id, errors[0].Id);
        Assert.IsNull(result.Source, "No source is written for a page with an error.");
        return errors[0];
    }

    [TestMethod]
    public void ValidPage_GeneratesTheNamedMembersAndTheRoot()
    {
        var result = Generate("""
            <Label x:Name="Heading" Text="Hi" ForegroundColor="Yellow" IsBold="true" Size="Fixed 1" />
            """);

        Assert.AreEqual(0, result.Diagnostics.Count(d => d.Severity == DiagnosticSeverity.Error));
        Contains(result.Source!, "public global::iConsole.Controls.Label Heading { get; private set; } = null!;");
        Contains(result.Source!, "c2.ForegroundColor = global::iConsole.Display.Color.Yellow;");
        Contains(result.Source!, "c2.IsBold = true;");
        Contains(result.Source!, "SetMarkupRoot(c1);");
    }

    [TestMethod]
    public void OneWayBinding_PushesTheSourceAndFollowsPropertyChanged()
    {
        var result = Generate("""<Label Text="{Binding Greeting}" />""");

        Contains(result.Source!, "c2.Text = model.Greeting;");
        Contains(result.Source!, "model.PropertyChanged += (sender, args)");
        Assert.IsFalse(result.Source!.Contains("ValueChanged", StringComparison.Ordinal), "A one-way binding writes nothing back.");
    }

    [TestMethod]
    public void OneTimeBinding_PushesOnce_AndSubscribesToNothing()
    {
        var result = Generate("""<Label Text="{Binding Greeting, Mode=OneTime}" />""");

        Contains(result.Source!, "c2.Text = model.Greeting;");
        Assert.IsFalse(result.Source!.Contains("PropertyChanged +=", StringComparison.Ordinal));
    }

    [TestMethod]
    public void TwoWayBinding_OnATextBox_IsTheDefault_AndWritesBack()
    {
        var result = Generate("""<TextBox Text="{Binding Name}" />""");

        Contains(result.Source!, "c2.ValueChanged += (sender, args) => model.Name = c2.Text;");
        Contains(result.Source!, "model.PropertyChanged += (sender, args)");
    }

    [TestMethod]
    public void TwoWayBinding_OnACheckBox_IsTheDefault_AndWritesBack()
    {
        var result = Generate("""<CheckBox IsChecked="{Binding Enabled}" />""");

        Contains(result.Source!, "c2.ValueChanged += (sender, args) => model.Enabled = c2.IsChecked;");
        Contains(result.Source!, "c2.IsChecked = model.Enabled;");
    }

    [TestMethod]
    public void ItemsListBox_TakesItsItemsAndCurrentItemFromBindings_AndACommandProperty()
    {
        var result = Generate("""
            <xx:ItemsListBox xmlns:xx="clr-namespace:iConsole.Xaml" x:TypeArguments="x:String" ItemsSource="{Binding Lines}" CurrentItem="{Binding Name}" ItemCommand="{Command Save}" />
            """);

        Contains(result.Source!, "c2.ItemsSource = model.Lines;");
        Contains(result.Source!, "c2.CurrentItemChanged += (sender, args) => model.Name = c2.CurrentItem;");
        Contains(result.Source!, "c2.ItemCommand = this.Save;");
    }

    [TestMethod]
    public void VisibilityBindings_OfADialog_AreHandedOver_ToBeRunAgainAfterShowing()
    {
        // Showing a dialog makes every child visible and enabled: the dialog runs these pushes again once it is shown.
        var result = Generate(
            """<Label IsVisible="{Binding Enabled}" Text="{Binding Name}" />""",
            Header.Replace("x:Class=\"Demo.Page\"", "x:Class=\"Demo.Popup\"", StringComparison.Ordinal));

        Assert.AreEqual(0, result.CompileErrors.Count, string.Join("\n", result.CompileErrors));
        var refresh = result.Source![result.Source.IndexOf("SetStateRefresh(", StringComparison.Ordinal)..];
        Contains(refresh, "c2.IsVisible = model.Enabled;");
        Assert.IsFalse(refresh.Contains("c2.Text = ", StringComparison.Ordinal), "Only the visibility and the enabled state are pushed again.");
    }

    [TestMethod]
    public void VisibilityBindings_OfAScreen_HaveNoRefresh()
    {
        var result = Generate("""<Label IsVisible="{Binding Enabled}" />""");

        Assert.IsFalse(result.Source!.Contains("SetStateRefresh(", StringComparison.Ordinal), "A screen is not shown the way a dialog is.");
    }

    [TestMethod]
    public void OneWayToSourceBinding_WritesBackAndDoesNotPush()
    {
        var result = Generate("""<TextBox Text="{Binding Name, Mode=OneWayToSource}" />""");

        Contains(result.Source!, "c2.ValueChanged += (sender, args) => model.Name = c2.Text;");
        Assert.IsFalse(result.Source!.Contains("c2.Text = model.Name;", StringComparison.Ordinal));
    }

    [TestMethod]
    public void CommandBinding_HandsTheCommandObjectToTheButton()
    {
        var result = Generate("""<Button Command="{Binding Go}" />""");

        // WPF's way: the button is created with services only, and the command is a property.
        Contains(result.Source!, "new global::iConsole.Controls.Buttons.Button(@themeService: theme);");
        Contains(result.Source!, "c2.Command = model.Go;");
    }

    [TestMethod]
    public void CommandBinding_WithAKey_WrapsTheCommandWithThatKey()
    {
        var result = Generate("""<Button Command="{Binding Go}" Key="Ctrl+S" />""");

        Contains(result.Source!, "new global::iConsole.Xaml.KeyedCommand(model.Go, new global::iConsole.Data.Key(global::System.ConsoleKey.S, false, false, true))");
    }

    [TestMethod]
    public void UnknownElement_IsReportedAtItsLine()
    {
        var result = Generate("""<Gizmo Name="X" />""");

        var error = Single(result, "XAMLG001");
        Assert.IsTrue(error.GetMessage().Contains("Gizmo", StringComparison.Ordinal));
        // The header is line 1, so the element is on line 2 (zero-based: 1).
        Assert.AreEqual(1, error.Location.GetLineSpan().StartLinePosition.Line);
    }

    [TestMethod]
    public void UnknownProperty_IsReported()
    {
        var result = Generate("""<Label Colour="Red" />""");

        Single(result, "XAMLG002");
    }

    [TestMethod]
    public void BadValue_IsReported_WithTheReason()
    {
        var result = Generate("""<Label IsBold="sometimes" />""");

        var error = Single(result, "XAMLG003");
        Assert.IsTrue(error.GetMessage().Contains("expected true or false", StringComparison.Ordinal));
    }

    [TestMethod]
    public void BadKeyName_IsReported()
    {
        var result = Generate("""<Button Command="{Binding Go}" Key="F99" />""");

        var error = Single(result, "XAMLG003");
        Assert.IsTrue(error.GetMessage().Contains("'F99' is not a valid Key", StringComparison.Ordinal));
    }

    [TestMethod]
    public void BindingToAMissingProperty_IsReported()
    {
        var result = Generate("""<Label Text="{Binding Nope}" />""");

        var error = Single(result, "XAMLG004");
        Assert.IsTrue(error.GetMessage().Contains("no property 'Nope'", StringComparison.Ordinal));
    }

    [TestMethod]
    public void CommandBindingToAMissingCommand_IsReported()
    {
        var result = Generate("""<Button Command="{Binding Missing}" />""");

        Single(result, "XAMLG005");
    }

    [TestMethod]
    public void UnknownBindingMode_IsReported()
    {
        var result = Generate("""<Label Text="{Binding Greeting, Mode=Sometimes}" />""");

        Single(result, "XAMLG003");
    }

    [TestMethod]
    public void TwoWayOnAControlWithoutAChangeEvent_IsReported()
    {
        var result = Generate("""<Label Text="{Binding Name, Mode=TwoWay}" />""");

        Single(result, "XAMLG003");
    }

    [TestMethod]
    public void MissingClass_IsReported()
    {
        var result = Document("""<StackPanel xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"><Label /></StackPanel>""");

        Single(result, "XAMLG007");
    }

    [TestMethod]
    public void DuplicateName_IsReported()
    {
        var result = Generate("""<Label x:Name="A" /><Label x:Name="A" />""");

        Single(result, "XAMLG006");
    }

    /// <summary>A page that generated without an error must also compile; most tests check both.</summary>
    private static string Compiles(Result result)
    {
        var errors = result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()).ToList();
        Assert.AreEqual(0, errors.Count, string.Join("\n", errors));
        Assert.AreEqual(0, result.CompileErrors.Count, string.Join("\n", result.CompileErrors) + "\n\n" + result.Source);
        return result.Source!;
    }

    [TestMethod]
    public void Elements_AreCreatedWithServicesOnly_ThenPropertiesAreSet()
    {
        var source = Compiles(Generate("""<Label Text="Hi" />"""));

        // The WPF model: a constructor that takes no markup, then one setter per attribute.
        Contains(source, "global::iConsole.Controls.Label c2 = new global::iConsole.Controls.Label(@themeService: theme);");
        Contains(source, "c2.Text = \"Hi\";");
    }

    [TestMethod]
    public void ContentProperty_TakesTheChildElements_InOrder()
    {
        var source = Compiles(Generate("""
            <MenuBar x:Name="Menu">
              <MenuItem Title="File">
                <MenuItem Title="Open" Command="{Binding Go}" />
              </MenuItem>
            </MenuBar>
            """));

        Contains(source, "new global::iConsole.Controls.MenuBar(@themeService: theme);");
        Contains(source, "c3.Title = \"File\";");
        Contains(source, "c4.Command = model.Go;");
        Contains(source, "c3.Items.Add(c4);");
        Contains(source, "c2.Items.Add(c3);");
        Assert.IsFalse(source.Contains("MenuItem[]", StringComparison.Ordinal), "The constructor-argument path is not used when a content property exists.");
    }

    [TestMethod]
    public void ContentProperty_OfAString_TakesTheText_WithItsWhiteSpaceCollapsed()
    {
        var source = Compiles(Generate("""
            <Label>
                Hello,
                world
            </Label>
            """));

        Contains(source, "c2.Text = \"Hello, world\";");
    }

    [TestMethod]
    public void PropertyElement_FillsTheNamedProperty()
    {
        var source = Compiles(Generate("""
            <MenuItem Header="File">
              <MenuItem.Items>
                <MenuItem Header="Quit" />
              </MenuItem.Items>
            </MenuItem>
            """));

        Contains(source, "c2.Header = \"File\";");
        Contains(source, "c2.Items.Add(c3);");
    }

    [TestMethod]
    public void ChildrenOfAControlWithoutContent_AreReported()
    {
        var result = Generate("""<CheckBox><Label /></CheckBox>""");

        Single(result, "XAMLG009");
    }

    [TestMethod]
    public void ConstructorArguments_AreTheFallback_ForAControlThatOnlyTakesThem()
    {
        var source = Compiles(Generate("""
            <d:Strip xmlns:d="clr-namespace:Demo" Title="Tools">
              <Label Text="One" />
              <Label Text="Two" />
            </d:Strip>
            """));

        Contains(source, "new global::Demo.Strip(\"Tools\", new global::iConsole.Controls.Label[] { c2, c3 }, theme);");
    }

    [TestMethod]
    public void ConstructorArguments_AreTheFallback_ForAValueOnlyAConstructorTakes()
    {
        var source = Compiles(Generate("""<v:TextViewerControl xmlns:v="clr-namespace:iConsole.Controls.Viewers" IsCursorEnabled="False" />"""));

        Contains(source, "new global::iConsole.Controls.Viewers.TextViewerControl(false, theme);");
    }

    [TestMethod]
    public void XStatic_SetsAConstant_AStaticProperty_AndAField()
    {
        var source = Compiles(Generate("""
            <Label xmlns:d="clr-namespace:Demo" Text="{x:Static d:Shared.Greeting}" ForegroundColor="{x:Static d:Shared.Accent}" />
            <Label xmlns:c="clr-namespace:iConsole.Display" Text="{x:Static Demo.Shared.Greeting}" BackgroundColor="{x:Static c:Color.Blue}" />
            """));

        Contains(source, "c2.Text = global::Demo.Shared.Greeting;");
        Contains(source, "c2.ForegroundColor = global::Demo.Shared.Accent;");
        Contains(source, "c3.Text = global::Demo.Shared.Greeting;");
        Contains(source, "c3.BackgroundColor = global::iConsole.Display.Color.Blue;");
    }

    [TestMethod]
    public void XStatic_ToAMissingMember_IsReported()
    {
        var result = Generate("""<Label xmlns:d="clr-namespace:Demo" Text="{x:Static d:Shared.Nope}" />""");

        var error = Single(result, "XAMLG011");
        Assert.IsTrue(error.GetMessage().Contains("'Nope'", StringComparison.Ordinal), error.GetMessage());
    }

    [TestMethod]
    public void XStatic_OfTheWrongType_IsReported()
    {
        var result = Generate("""<Label xmlns:d="clr-namespace:Demo" Text="{x:Static d:Shared.Answer}" />""");

        Single(result, "XAMLG003");
    }

    [TestMethod]
    public void XNull_SetsNull_AndIsAnErrorOnAValueType()
    {
        var source = Compiles(Generate("""<Label Hyperlink="{x:Null}" />"""));
        Contains(source, "c2.Hyperlink = null;");

        Single(Generate("""<Label IsBold="{x:Null}" />"""), "XAMLG003");
    }

    [TestMethod]
    public void XStatic_GivesAButtonItsCommand()
    {
        var source = Compiles(Generate("""<Button xmlns:d="clr-namespace:Demo" Command="{x:Static d:Shared.Quit}" Key="F10" />"""));

        Contains(source, "c2.Command = new global::iConsole.Xaml.KeyedCommand(global::Demo.Shared.Quit, new global::iConsole.Data.Key(global::System.ConsoleKey.F10, false, false, false));");
    }

    [TestMethod]
    public void EscapedBraces_AreLiteralText()
    {
        var source = Compiles(Generate("""<Label Text="{}{not a binding}" />"""));

        Contains(source, "c2.Text = \"{not a binding}\";");
    }

    [TestMethod]
    public void UnsupportedMarkupExtension_IsReported()
    {
        Single(Generate("""<Label Text="{StaticResource Title}" />"""), "XAMLG003");
    }

    [TestMethod]
    public void FieldModifier_SetsTheAccessibilityOfTheNamedMember()
    {
        var source = Compiles(Generate("""
            <Label x:Name="Shown" />
            <Label x:Name="Inside" x:FieldModifier="internal" />
            <Label x:Name="Hidden" x:FieldModifier="private" />
            """));

        Contains(source, "public global::iConsole.Controls.Label Shown { get; private set; } = null!;");
        Contains(source, "internal global::iConsole.Controls.Label Inside { get; private set; } = null!;");
        Contains(source, "private global::iConsole.Controls.Label Hidden { get; set; } = null!;");
    }

    [TestMethod]
    public void FieldModifier_WithoutAName_OrUnknown_IsReported()
    {
        Single(Generate("""<Label x:FieldModifier="internal" />"""), "XAMLG010");
        Single(Generate("""<Label x:Name="A" x:FieldModifier="sealed" />"""), "XAMLG010");
    }

    [TestMethod]
    public void UnknownDirective_IsReported_AtTheAttribute()
    {
        var result = Generate("""<Label x:Shared="False" />""");

        var error = Single(result, "XAMLG010");
        var span = error.Location.GetLineSpan();
        Assert.AreEqual(1, span.StartLinePosition.Line);
        // The attribute starts after "<Label " (column 7, zero-based) and the span covers "x:Shared".
        Assert.AreEqual(7, span.StartLinePosition.Character);
        Assert.AreEqual(7 + "x:Shared".Length, span.EndLinePosition.Character);
    }

    [TestMethod]
    public void ClassModifier_ThatDoesNotMatchTheClass_IsReported()
    {
        var page = Header.Replace("x:Class=", "x:ClassModifier=\"internal\" x:Class=", StringComparison.Ordinal);
        Single(Generate("""<Label />""", page), "XAMLG010");

        var matching = Header.Replace("x:Class=", "x:ClassModifier=\"public\" x:Class=", StringComparison.Ordinal);
        Contains(Compiles(Generate("""<Label />""", matching)), "public partial class Page");
    }

    [TestMethod]
    public void PageWithoutAMarkupHost_IsReported()
    {
        Single(Document("""<StackPanel xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Demo.Plain" />"""), "XAMLG012");
    }

    [TestMethod]
    public void PresentationNamespace_NamesTheControlsWithoutPrefixes()
    {
        var source = Compiles(Document("""
            <StackPanel xmlns="https://github.com/nagytam/iTerminal/xaml" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                        x:Class="Demo.Page" x:DataType="Demo.Model">
              <ItemsListBox x:TypeArguments="x:String" ItemsSource="{Binding Lines}" />
              <TextViewerControl IsCursorEnabled="True" />
            </StackPanel>
            """));

        Contains(source, "new global::iConsole.Xaml.ItemsListBox<string>(@themeService: theme);");
        Contains(source, "new global::iConsole.Controls.Viewers.TextViewerControl(true, theme);");
    }

    [TestMethod]
    public void UnknownXmlNamespace_IsReported()
    {
        Single(Generate("""<q:Label xmlns:q="urn:nothing" />"""), "XAMLG001");
    }

    [TestMethod]
    public void GenericControlWithoutTypeArguments_SaysSo()
    {
        var error = Single(Generate("""<p:ListBox xmlns:p="clr-namespace:iConsole.Controls" />"""), "XAMLG001");

        Assert.IsTrue(error.GetMessage().Contains("x:TypeArguments", StringComparison.Ordinal), error.GetMessage());
    }

    [TestMethod]
    public void TheRootCanBeThePagesBaseClass_AsInWpf()
    {
        var source = Compiles(Document("""
            <XamlScreen xmlns="https://github.com/nagytam/iTerminal/xaml" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                        x:Class="Demo.Page" x:DataType="Demo.Model" Name="Main">
              <StackPanel>
                <Label Text="{Binding Greeting}" />
              </StackPanel>
            </XamlScreen>
            """));

        Contains(source, "this.Name = \"Main\";");
        Contains(source, "SetMarkupRoot(c1);");
    }

    [TestMethod]
    public void IgnorableDesignerContent_IsSkipped()
    {
        var source = Compiles(Generate("""
            <d:Preview xmlns:d="http://schemas.microsoft.com/expression/blend/2008" />
            <Label d:Text="design only" />
            """, Header.Replace("Orientation=", "xmlns:mc=\"http://schemas.openxmlformats.org/markup-compatibility/2006\" xmlns:d=\"http://schemas.microsoft.com/expression/blend/2008\" mc:Ignorable=\"d\" Orientation=", StringComparison.Ordinal)));

        Assert.IsFalse(source.Contains("Preview", StringComparison.Ordinal));
        Assert.IsFalse(source.Contains("design only", StringComparison.Ordinal));
    }

    [TestMethod]
    public void AttachedSize_IsTheSameAsSize()
    {
        var source = Compiles(Generate("""<Label StackPanel.Size="Fill 2" />"""));

        Contains(source, "c1.Add(c2, global::iConsole.Layouts.SizeRule.Fill(2.0));");
    }

    [TestMethod]
    public void GeneratedCode_PointsBackAtTheMarkupLines()
    {
        var source = Compiles(Generate("""<Label Text="Hi" />"""));

        Contains(source, "#line 2 \"Views/Page.xaml\"");
        Contains(source, "#line default");
    }

    [TestMethod]
    public void StringFormat_FormatsTheSource_AndReadsOnly()
    {
        var source = Compiles(Generate("""<TextBox Text="{Binding Count, StringFormat='{0:N0} files'}" />"""));

        Contains(source, "c2.Text = global::iConsole.Xaml.XamlBinding.Format(\"{0:N0} files\", model.Count);");
        Assert.IsFalse(source.Contains("ValueChanged", StringComparison.Ordinal), "A formatted binding writes nothing back.");
    }

    [TestMethod]
    public void StringFormat_WithAnExplicitTwoWayMode_IsReported()
    {
        Single(Generate("""<TextBox Text="{Binding Count, Mode=TwoWay, StringFormat=N0}" />"""), "XAMLG003");
    }

    [TestMethod]
    public void Converter_ConvertsBothWays()
    {
        var source = Compiles(Generate("""<TextBox xmlns:d="clr-namespace:Demo" Text="{Binding Name, Converter={x:Static d:Shared.Upper}, ConverterParameter=en}" />"""));

        Contains(source, "c2.Text = global::iConsole.Xaml.XamlBinding.Convert<string>(global::Demo.Shared.Upper, model.Name, \"en\");");
        Contains(source, "c2.ValueChanged += (sender, args) => model.Name = global::iConsole.Xaml.XamlBinding.ConvertBack<string>(global::Demo.Shared.Upper, c2.Text, \"en\");");
    }

    [TestMethod]
    public void Converter_ThatIsNotAConverter_IsReported()
    {
        Single(Generate("""<Label xmlns:d="clr-namespace:Demo" Text="{Binding Name, Converter={x:Static d:Shared.Greeting}}" />"""), "XAMLG003");
    }

    [TestMethod]
    public void UnsupportedBindingOption_IsReported()
    {
        Single(Generate("""<Label Text="{Binding Name, ElementName=Other}" />"""), "XAMLG003");
    }

    [TestMethod]
    public void BindingWithoutAPath_IsTheDataContext()
    {
        var source = Compiles(Generate("""<Label xmlns:d="clr-namespace:Demo" Text="{Binding StringFormat='Model: {0}'}" />"""));

        Contains(source, "c2.Text = global::iConsole.Xaml.XamlBinding.Format(\"Model: {0}\", model);");
    }

    [TestMethod]
    public void AdditionalFileMarkedAsNoPage_IsLeftAlone()
    {
        var page = Header + "\n<Label />\n</StackPanel>";
        Assert.IsNotNull(Document(page, new Dictionary<string, string> { ["build_metadata.AdditionalFiles.ConsoleXamlPage"] = "true" }).Source);
        Assert.IsNull(Document(page, new Dictionary<string, string> { ["build_metadata.AdditionalFiles.ConsoleXamlPage"] = "false" }).Source);
    }

    private const string DemoHeader = """
        <StackPanel xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:demo="clr-namespace:Demo" x:Class="Demo.Page" DataType="Demo.Model" Orientation="Vertical">
        """;

    [TestMethod]
    public void EventInMarkup_SubscribesAMethodOfThePage()
    {
        var source = Compiles(Generate("""<TextBox ValueChanged="OnChanged" />"""));

        Contains(source, "c2.ValueChanged += this.OnChanged;");
    }

    [TestMethod]
    public void EventInMarkup_RunsACommandOfThePage_WithTheEventArguments()
    {
        var source = Compiles(Generate("""<TextBox Submitted="{Command Save}" />"""));

        Contains(source, "c2.Submitted += (e0, e1) => global::iConsole.Xaml.XamlBinding.RunCommand(this.Save, e1);");
    }

    [TestMethod]
    public void EventInMarkup_RunsACommandOfTheModel()
    {
        var source = Compiles(Generate("""<TextBox ValueChanged="{Binding Go}" />"""));

        Contains(source, "c2.ValueChanged += (e0, e1) => global::iConsole.Xaml.XamlBinding.RunCommand(model.Go, e1);");
    }

    [TestMethod]
    public void EventInMarkup_WithAMissingHandler_IsReported()
    {
        var error = Single(Generate("""<TextBox ValueChanged="OnMissing" />"""), "XAMLG013");

        StringAssert.Contains(error.GetMessage(), "OnMissing");
    }

    [TestMethod]
    public void EventInMarkup_WithAMissingCommand_IsReported()
    {
        Single(Generate("""<TextBox ValueChanged="{Command Missing}" />"""), "XAMLG005");
        Single(Generate("""<TextBox ValueChanged="{Binding Name}" />"""), "XAMLG005");
    }

    [TestMethod]
    public void AttachedProperty_IsSetThroughItsOwner()
    {
        var source = Compiles(Generate("""<Label demo:Dock.Side="3" demo:Dock.Note="left" />""", DemoHeader));

        Contains(source, "global::Demo.Dock.SetSide(c2, 3);");
        Contains(source, "global::Demo.Dock.SetNote(c2, \"left\");");
    }

    [TestMethod]
    public void AttachedProperty_BindsTwoWay_ThroughItsDependencyProperty()
    {
        var source = Compiles(Generate("""<Label demo:Dock.Side="{Binding Count, Mode=TwoWay}" />""", DemoHeader));

        Contains(source, "global::Demo.Dock.SetSide(c2, model.Count);");
        Contains(source, "global::Demo.Dock.SideProperty.AddValueChanged(c2, (sender, args) => model.Count = global::Demo.Dock.GetSide(c2));");
    }

    [TestMethod]
    public void AttachedProperty_WithoutADependencyProperty_CannotBindTwoWay()
    {
        Single(Generate("""<Label demo:Dock.Note="{Binding Name, Mode=TwoWay}" />""", DemoHeader), "XAMLG003");
    }

    [TestMethod]
    public void AttachedProperty_ThatIsNone_IsReported()
    {
        var error = Single(Generate("""<Label demo:Shared.Answer="1" />""", DemoHeader), "XAMLG002");

        StringAssert.Contains(error.GetMessage(), "SetAnswer");
    }

    [TestMethod]
    public void DependencyPropertyOfAControl_IsTwoWayByDefault_AndListensToItsChanges()
    {
        var source = Compiles(Generate("""<demo:Card Header="{Binding Name}" />""", DemoHeader));

        Contains(source, "c2.Header = model.Name;");
        Contains(source, "global::Demo.Card.HeaderProperty.AddValueChanged(c2, (sender, args) => model.Name = c2.Header);");
    }
}
