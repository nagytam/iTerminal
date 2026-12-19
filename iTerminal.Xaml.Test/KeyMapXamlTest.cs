using iConsole.Data;
using iTerminal.Application.Services.KeyBindings;
using iTerminal.Presentation.Xaml.Commands;

namespace iTerminal.Xaml.Test;

[TestClass]
public class KeyMapXamlTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void AXamlCommandBindsItsKeyByShortName()
    {
        string json = "{ \"bindings\": { \"DateTimeCommand\": \"Ctrl+F6\" } }";

        KeyMapParseResult result = KeyMapFile.Parse(json, [typeof(DateTimeCommand)]);

        Assert.AreEqual(0, result.Problems.Count);
        Key? key = result.Bindings[typeof(DateTimeCommand).FullName!];
        Assert.IsNotNull(key);
        Assert.AreEqual(ConsoleKey.F6, key.ConsoleKey);
        Assert.IsTrue(key.Control);
    }
}
