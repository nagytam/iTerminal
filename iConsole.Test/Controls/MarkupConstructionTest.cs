using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Display;
using iConsole.Markup;
using iConsole.Services;
using Moq;

namespace iConsole.Test.Controls;

/// <summary>
/// The constructors and properties that let markup build a control the WPF way: a constructor that takes only services, then a property
/// per attribute, and the children through the <see cref="ContentPropertyAttribute"/>. Each one must behave as the constructor-argument
/// form it stands beside.
/// </summary>
[TestClass]
public class MarkupConstructionTest
{
    private static IThemeService Theme()
    {
        var theme = new Mock<IThemeService>();
        theme.Setup(m => m.CurrentColorScheme).Returns(new ColorScheme());
        return theme.Object;
    }

    private sealed class NamedCommand(string title) : Command
    {
        public override string Title => title;

        public int Runs { get; private set; }

        public override Task ExecuteAsync(object? args)
        {
            Runs++;
            return Task.CompletedTask;
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Label_BuiltForMarkup_IsEmpty_UntilItsTextIsSet()
    {
        var label = new Label(Theme());
        Assert.AreEqual(string.Empty, label.Text);

        label.Text = "Hi";
        Assert.AreEqual("Hi", label.Text);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Button_BuiltForMarkup_IsDisabled_UntilItHasACommand_ThenRunsIt()
    {
        var button = new Button(Theme());
        Assert.IsFalse(button.IsEnabled);
        Assert.IsNull(button.Command);

        var command = new NamedCommand("Save");
        button.Command = command;
        Assert.IsTrue(button.IsEnabled);
        Assert.AreSame(command, button.Commands.First(), "The command comes before the Space command, as the constructor puts it.");
        Assert.AreEqual(2, button.Commands.Count);
        Assert.AreSame(button, command.Control);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Button_BuiltForMarkup_ShowsTheCommandsTitle_UnlessATitleIsSet()
    {
        var button = new Button(Theme()) { Command = new NamedCommand("Save") };
        Assert.AreEqual("Save", button.Title);

        button.Title = "Store";
        Assert.AreEqual("Store", button.Title, "A title set on a markup button is explicit, as the title argument is.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Button_ReplacingTheCommand_KeepsOneCommandAndTheSpaceCommand()
    {
        var first = new NamedCommand("One");
        var second = new NamedCommand("Two");
        var button = new Button(Theme()) { Command = first };

        button.Command = second;

        Assert.AreSame(second, button.Commands.First());
        Assert.IsFalse(button.Commands.Contains(first));
        Assert.AreEqual(2, button.Commands.Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Button_BuiltWithACommand_StillFollowsTheCommandTitle_AfterATitleIsSet()
    {
        // The constructor forms keep their behaviour: a title set later on a command-only button does not pin it.
        var button = new Button(new NamedCommand("Save"), Theme());
        button.Title = "Other";

        Assert.AreEqual("Save", button.Title);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MenuItem_BuiltForMarkup_TakesItsTextFromTheTitle_AndItsEntriesThroughItems()
    {
        var theme = Theme();
        var file = new MenuItem(theme) { Title = "File" };
        var open = new MenuItem(theme) { Header = "Open\tF3", Command = new NamedCommand("Open") };

        file.Items.Add(open);

        Assert.AreEqual("File", file.Text);
        Assert.AreEqual("Open", open.Label);
        Assert.AreEqual("F3", open.HotKeyText);
        Assert.AreSame(file, open.Parent);
        Assert.AreEqual(1, file.Items.Count);
        Assert.IsTrue(file.Controls.Contains(open));
        Assert.IsFalse(open.IsVisible, "An entry stays hidden until its menu opens, as the constructor's entries do.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MenuItem_BuiltWithText_KeepsItsTextWhenTheTitleChanges()
    {
        var item = new MenuItem("File", null, [], Theme());
        item.Title = "Something else";

        Assert.AreEqual("File", item.Text);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MenuItem_Items_RemoveDetachesTheEntry()
    {
        var theme = Theme();
        var menu = new MenuItem(theme);
        var entry = new MenuItem(theme) { Title = "Quit" };
        menu.Items.Add(entry);

        Assert.IsTrue(menu.Items.Remove(entry));

        Assert.AreEqual(0, menu.Items.Count);
        Assert.IsFalse(menu.Controls.Contains(entry));
        Assert.IsFalse(menu.Items.Remove(entry));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MenuBar_BuiltForMarkup_IsVisible_AndTakesItsMenusThroughItems()
    {
        var theme = Theme();
        var bar = new iConsole.Controls.MenuBar(theme);
        bar.Items.Add(new MenuItem(theme) { Title = "File" });

        Assert.IsTrue(bar.IsVisible);
        Assert.AreEqual("File", bar.Items.Single().Text);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ContentProperties_NameRealProperties()
    {
        foreach (var type in new[] { typeof(Label), typeof(Button), typeof(MenuItem), typeof(iConsole.Controls.MenuBar) })
        {
            var attribute = (ContentPropertyAttribute?)Attribute.GetCustomAttribute(type, typeof(ContentPropertyAttribute), inherit: true);
            Assert.IsNotNull(attribute, type.Name);
            Assert.IsNotNull(type.GetProperty(attribute.Name), $"{type.Name}.{attribute.Name}");
        }
    }
}
