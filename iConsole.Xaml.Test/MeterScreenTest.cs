using iConsole.Display;
using iConsole.Screens;
using iConsole.Test.Core.Automation;
using iConsole.Xaml.Test.Samples;

namespace iConsole.Xaml.Test;

/// <summary>
/// The second sample running on the virtual terminal: events in markup (a page method, a page command, a model command), a dependency
/// property bound both ways, a model built on DependencyObject, and an attached property inherited from the page's root.
/// </summary>
[TestClass]
[DoNotParallelize]
public class MeterScreenTest
{
    private ConsoleAppDriver _app = null!;

    [TestInitialize]
    public async Task StartAsync()
    {
        _app = await ConsoleAppDriver.StartAsync<MeterScreen>(options: new ConsoleAppDriverOptions { Width = 60, Height = 12 });
    }

    [TestCleanup]
    public async Task StopAsync()
    {
        await _app.DisposeAsync();
    }

    private MeterScreen Screen => (MeterScreen)_app.GetRequiredService<IScreen>();

    [Timeout(60_000)]
    [TestMethod]
    public async Task TypingRunsThePagesHandler_AndEnterRunsTheModelsCommand_WithTheText()
    {
        await _app.WaitForTextAsync("Edits: 0");
        await _app.TypeAsync("Ada");
        await _app.WaitForTextAsync("Edits: 3");

        await _app.PressAsync("Enter");

        await _app.WaitForTextAsync("Submitted: Ada");
        Assert.AreEqual("Ada", Screen.ViewModel.Name);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TickingTheBox_RunsThePagesCommand()
    {
        await _app.WaitForTextAsync("Loud");
        await _app.PressAsync("Tab");
        await _app.PressAsync("Spacebar");

        await _app.WaitForTextAsync("Loud on");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheMetersDependencyProperty_BindsBothWays_AndIsCoerced()
    {
        await _app.WaitForTextAsync("Level 0");

        // F5 sets the control's dependency property; the binding writes it back to the model.
        await _app.PressAsync("F5");
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Meter [##........]");
        await _app.WaitForTextAsync("Level 2");
        Assert.AreEqual(2, Screen.ViewModel.Level);

        // F6 changes the model; the binding pushes it to the control.
        await _app.PressAsync("F6");
        await _app.WaitForTextAsync("Meter [#.........]");
        await _app.WaitForTextAsync("Level 1");

        // The control's coercion keeps it in 0..10, and the model follows the coerced value.
        for (var i = 0; i < 12; i++)
        {
            await _app.PressAsync("F5");
        }
        await _app.WaitForTextAsync("Meter [##########]");
        await _app.WaitForTextAsync("Level 10");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheRootsAttachedAccent_IsInheritedByEveryControl_UntilOneSetsItsOwn()
    {
        await _app.WaitForTextAsync("Level 0");

        Assert.AreEqual(Color.Cyan, Tone.GetAccent(Screen.Gauge), "The meter inherits the root's accent.");
        Assert.AreEqual(Color.Cyan, Tone.GetAccent(Screen.NameBox));

        Tone.SetAccent(Screen.LogLine, Color.Red);

        Assert.AreEqual(Color.Red, Tone.GetAccent(Screen.LogLine));
        Assert.AreEqual(Color.Cyan, Tone.GetAccent(Screen.Gauge));
    }
}
