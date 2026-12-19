using System.ComponentModel;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Display;
using iConsole.Layouts;
using iConsole.Services;
using iConsole.Test.Core;
using iConsole.Xaml.Test.Samples;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace iConsole.Xaml.Test;

/// <summary>The loader on its own: what it builds from a document, and the errors it reports. No application runs here.</summary>
[TestClass]
public class XamlLoaderTest
{
    private static ServiceProvider Services()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IThemeService>(new TestThemeService());
        services.AddSingleton(new Mock<IBeepService>().Object);
        services.AddSingleton(new Mock<IDateTimeProviderService>().Object);
        return services.BuildServiceProvider();
    }

    private static XamlView Load(string markup, object? dataContext = null, Dictionary<string, ICommand>? commands = null)
    {
        using var services = Services();
        return new XamlLoader(services).Load(markup, dataContext, commands ?? new Dictionary<string, ICommand>());
    }

    private static void Contains(string actual, string expected) =>
        Assert.IsTrue(actual.Contains(expected, StringComparison.Ordinal), $"Expected '{actual}' to contain '{expected}'.");

    private sealed class Ok : Command
    {
        public override Task ExecuteAsync(object? args) => Task.CompletedTask;
    }

    [TestMethod]
    public void Load_BuildsTheTree_WithEachChildSizedByItsRule()
    {
        var view = Load("""
            <StackPanel Orientation="Vertical">
              <Label Name="Title" Text="Hello" Size="Fixed 2" />
              <TextBox Name="Field" Size="Fill 3" />
              <Label Name="Foot" Size="Percent 25" />
            </StackPanel>
            """);

        var panel = (StackPanel)view.Root;
        Assert.AreEqual(Orientation.Vertical, panel.Orientation);
        Assert.AreEqual(3, panel.Items.Count);
        Assert.AreEqual("Hello", view.Get<Label>("Title").Text);
        Assert.IsInstanceOfType<TextBox>(view.Get<TextBox>("Field"));
        Assert.AreEqual(3, view.Names.Count);
    }

    [TestMethod]
    public void Load_ReportsTheLineOfAnUnknownElement()
    {
        var error = Assert.ThrowsExactly<XamlException>(() => Load("<StackPanel>\n  <Slider />\n</StackPanel>"));

        Assert.AreEqual(2, error.Line);
        Contains(error.Message, "Unknown element 'Slider'");
    }

    [TestMethod]
    public void Load_ReportsAnUnknownProperty_WithItsLine()
    {
        var error = Assert.ThrowsExactly<XamlException>(() => Load("<Label Colour=\"Red\" />"));

        Assert.AreEqual(1, error.Line);
        Contains(error.Message, "no settable property 'Colour'");
    }

    [TestMethod]
    public void Load_RejectsAValueThatIsNotOfThePropertyType()
    {
        var error = Assert.ThrowsExactly<XamlException>(() => Load("<Label IsBold=\"sometimes\" />"));

        Contains(error.Message, "'sometimes' is not a valid Boolean for 'IsBold'");
    }

    [TestMethod]
    public void Load_RejectsADuplicateName()
    {
        var error = Assert.ThrowsExactly<XamlException>(() => Load("<StackPanel><Label Name=\"A\" /><Label Name=\"A\" /></StackPanel>"));

        Contains(error.Message, "The name 'A' is used twice");
    }

    [TestMethod]
    public void Load_RejectsAButtonWhoseCommandWasNotSupplied()
    {
        var error = Assert.ThrowsExactly<XamlException>(() => Load("<Button Title=\"Go\" Command=\"{Command Missing}\" />"));

        Contains(error.Message, "No command named 'Missing'");
    }

    [TestMethod]
    public void Load_BuildsAButtonFromItsTitleAndNamedCommand()
    {
        var go = new Ok();
        var view = Load("<Button Name=\"Go\" Title=\"Go\" Command=\"{Command Run}\" />", commands: new Dictionary<string, ICommand> { ["Run"] = go });

        Assert.IsInstanceOfType<Button>(view.Get<Button>("Go"));
        Assert.AreEqual("Go", view.Get<Button>("Go").Title);
    }

    [TestMethod]
    public void Load_RejectsAChildInAControlThatTakesNone()
    {
        var error = Assert.ThrowsExactly<XamlException>(() => Load("<Label><Label /></Label>"));

        Contains(error.Message, "'Label' takes no child elements");
    }

    [TestMethod]
    public void OneWayBinding_ShowsTheValueAndFollowsPropertyChanged()
    {
        var model = new GreeterViewModel();
        var view = Load("<Label Name=\"Out\" Text=\"{Binding Greeting}\" />", model);
        var label = view.Get<Label>("Out");
        Assert.AreEqual(string.Empty, label.Text, "The greeting is empty until something sets it.");

        model.Greet();
        Assert.AreEqual("Type a name first.", label.Text, "A change raised by the model reaches the label.");

        model.Name = "Ada";
        model.Greet();
        Assert.AreEqual("Hello, Ada!", label.Text);
    }

    [TestMethod]
    public void TwoWayBinding_WritesATypedNameBackToTheModel()
    {
        var model = new GreeterViewModel();
        var view = Load("<TextBox Name=\"Field\" Text=\"{Binding Name, Mode=TwoWay}\" />", model);

        view.Get<TextBox>("Field").Text = "Ada";

        Assert.AreEqual("Ada", model.Name);
    }

    [TestMethod]
    public void Binding_NamesAPropertyTheDataContextDoesNotHave_AndReportsTheLine()
    {
        var error = Assert.ThrowsExactly<XamlException>(() => Load("<Label Text=\"{Binding Nope}\" />", new GreeterViewModel()));

        Assert.AreEqual(1, error.Line);
        Contains(error.Message, "no property 'Nope'");
    }

    [TestMethod]
    public void Binding_NeedsADataContext()
    {
        var error = Assert.ThrowsExactly<XamlException>(() => Load("<Label Text=\"{Binding Name}\" />"));

        Contains(error.Message, "needs a data context");
    }

    [TestMethod]
    public void TwoWayBinding_IsOnlyForTextBoxText()
    {
        var error = Assert.ThrowsExactly<XamlException>(() => Load("<Label Text=\"{Binding Name, Mode=TwoWay}\" />", new GreeterViewModel()));

        Contains(error.Message, "TextBox.Text only");
    }

    [TestMethod]
    public void MalformedXml_ThrowsAXamlExceptionWithTheLine()
    {
        var error = Assert.ThrowsExactly<XamlException>(() => Load("<StackPanel>\n<Label></StackPanel>"));

        Assert.IsGreaterThan(0, error.Line);
    }

    [TestMethod]
    public void Load_RejectsAKeyName_ThatIsNotAKey()
    {
        var error = Assert.ThrowsExactly<XamlException>(() => Load("<Button Title=\"Go\" Key=\"F99\" Command=\"{Command Run}\" />", commands: new Dictionary<string, ICommand> { ["Run"] = new Ok() }));

        Contains(error.Message, "'F99' is not a valid Key");
    }

    [TestMethod]
    public void Load_RejectsAnUnknownKeyModifier()
    {
        var error = Assert.ThrowsExactly<XamlException>(() => Load("<Button Title=\"Go\" Key=\"Win+S\" Command=\"{Command Run}\" />", commands: new Dictionary<string, ICommand> { ["Run"] = new Ok() }));

        Contains(error.Message, "'Win' is not a key modifier");
    }

    [TestMethod]
    public void ValuesConvert_EachSupportedType()
    {
        Assert.AreEqual(SizeRule.Fixed(3), XamlValues.Convert("Fixed 3", typeof(SizeRule)));
        Assert.AreEqual(SizeRule.Fill(2), XamlValues.Convert("fill 2", typeof(SizeRule)));
        Assert.AreEqual(SizeRule.Percent(50), XamlValues.Convert("Percent 50", typeof(SizeRule)));
        Assert.AreEqual(new Size(40, 7), XamlValues.Convert("40, 7", typeof(Size)));
        Assert.AreEqual(new Position(2, 3), XamlValues.Convert("2,3", typeof(Position)));
        Assert.AreEqual(Color.Yellow, XamlValues.Convert("yellow", typeof(Color)));
        Assert.AreEqual(ConsoleKey.F2, XamlValues.Convert("F2", typeof(ConsoleKey?)));
        Assert.AreEqual(new Key(ConsoleKey.S, false, false, true), XamlValues.Convert("Ctrl+S", typeof(Key)));
        Assert.AreEqual(new Key(ConsoleKey.F4, true, false, true), XamlValues.Convert("ctrl+shift+F4", typeof(Key)));
        Assert.AreEqual("", XamlValues.Convert("", typeof(string)));
    }
}
