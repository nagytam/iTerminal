using iConsole.Screens;
using iConsole.Test.Core.Automation;
using iConsole.Xaml.Test.Samples;

namespace iConsole.Xaml.Test;

/// <summary>
/// The sample application running on the virtual terminal: what the markup draws, and what the bindings and commands
/// do when the user types and presses keys. Only the terminal is virtual; the host, the desktop and the renderer are real.
/// </summary>
[TestClass]
[DoNotParallelize] // A whole application per test, with render threads at the highest thread priority.
public class GreeterScreenTest
{
    private ConsoleAppDriver _app = null!;

    [TestInitialize]
    public async Task StartAsync()
    {
        _app = await ConsoleAppDriver.StartAsync<GreeterScreen>(options: new ConsoleAppDriverOptions { Width = 60, Height = 12 });
    }

    [TestCleanup]
    public async Task StopAsync()
    {
        await _app.DisposeAsync();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheMarkupIsLaidOutTopToBottom_AndTheFillRowTakesTheSpareSpace()
    {
        var screen = await _app.WaitForTextAsync("Demo: a screen laid out in markup");

        Assert.AreEqual(0, screen.RowOf("Demo: a screen laid out in markup"));
        Assert.AreEqual(1, screen.RowOf("Name"));
        Assert.AreEqual(2, screen.RowOf("Greet"));
        // Fixed rows above and below the Fill row: the hint is the last row of the window.
        Assert.AreEqual(11, screen.RowOf("F2 hello"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TypingAndPressingF2_ShowsTheGreeting_ThroughTheTwoWayBinding()
    {
        await _app.WaitForTextAsync("Name");
        await _app.TypeAsync("Ada");
        await _app.WaitForTextAsync("Ada");

        Assert.IsTrue(await _app.PressAsync("F2"));

        var screen = await _app.WaitForTextAsync("Hello, Ada!");
        Assert.AreEqual(3, screen.RowOf("Hello, Ada!"));
        Assert.AreEqual("Ada", ((GreeterScreen)_app.GetRequiredService<IScreen>()).ViewModel.Name);
        Assert.AreEqual(1, _app.CommandLogger.Records.Count(r => r.CommandName == "Greet" && r.Executed), "The markup key runs the command once, and logs it once.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ClickingGreetWithoutAName_SaysSo()
    {
        await _app.WaitForTextAsync("Name");

        Assert.IsTrue(await _app.ClickAsync("Greet"));

        await _app.WaitForTextAsync("Type a name first.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F4_ClearsTheNameAndTheGreeting()
    {
        await _app.WaitForTextAsync("Name");
        await _app.TypeAsync("Ada");
        await _app.PressAsync("F2");
        await _app.WaitForTextAsync("Hello, Ada!");

        Assert.IsTrue(await _app.PressAsync("F4"));

        await _app.WaitForTextGoneAsync("Hello, Ada!");
        Assert.AreEqual(string.Empty, ((GreeterScreen)_app.GetRequiredService<IScreen>()).ViewModel.Name);
        Assert.IsTrue(_app.CommandLogger.Records.Any(r => r.CommandName == "Clear" && r.Executed));
    }
}
