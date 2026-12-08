using iConsole.Data;
using iConsole.Display;
using iConsole.Interfaces;
using iTerminal.Application.Services.Docker;
using iTerminal.Presentation.Controls.Lenses;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Test.Controls.Lenses;

[TestClass]
public class DockerStateLensTest
{
    private static ConxelString Row(string text) => new(text, Color.White, Color.Black);

    private static DockerContainerEntry Container(string state) => new("web", state, "Up 2 hours", "nginx:latest", null);

    private static void Paint(IEntry? entry, ConxelString row, bool cursor = false) =>
        new DockerStateLens().DecorateRow(Mock.Of<IContentModel>(), entry, row, cursor, TestTheme().CurrentColorScheme, VisualState.Normal);

    [Timeout(60_000)]
    [TestMethod]
    public void ARunningContainer_IsGreen()
    {
        var row = Row("web Up");

        Paint(Container("running"), row);

        Assert.IsTrue(row.String.All(cell => cell.ForegroundColor == Color.Green));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AStoppedContainer_IsGrey()
    {
        var row = Row("web Exited");

        Paint(Container("exited"), row);

        Assert.IsTrue(row.String.All(cell => cell.ForegroundColor == Color.Gray));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void APausedAndRestartingContainers_AreYellow()
    {
        var paused = Row("web Paused");
        var restarting = Row("web Restrt");

        Paint(Container("paused"), paused);
        Paint(Container("restarting"), restarting);

        Assert.IsTrue(paused.String.All(cell => cell.ForegroundColor == Color.Yellow));
        Assert.IsTrue(restarting.String.All(cell => cell.ForegroundColor == Color.Yellow));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ADeadContainer_IsRed()
    {
        var row = Row("web Dead");

        Paint(Container("dead"), row);

        Assert.IsTrue(row.String.All(cell => cell.ForegroundColor == Color.Red));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheCursorRow_KeepsItsOwnColours()
    {
        var row = Row("web Up");

        Paint(Container("running"), row, cursor: true);

        Assert.IsTrue(row.String.All(cell => cell.ForegroundColor == Color.White));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AFileInsideAContainer_IsLeftAsItWas()
    {
        var entry = new Mock<IEntry>();
        var row = Row("a.txt");

        Paint(entry.Object, row);

        Assert.IsTrue(row.String.All(cell => cell.ForegroundColor == Color.White));
    }
}
