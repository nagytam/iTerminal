using iConsole.Controls;
using iConsole.Data;
using iConsole.Services;
using iConsole.Test.Core;

namespace iConsole.Test.Controls;

[TestClass]
public class HoverPanelHostTest
{
    private readonly TestThemeService _theme = new();
    private readonly VirtualTimeProvider _time = new();
    private readonly ToolTipService _pointer = new();

    /// <summary>A 60×20 root with a 10-wide source that opens a 12×3 panel, and the host, as a screen has them.</summary>
    private sealed class Source(IThemeService theme) : Control(theme), IHoverPanelSource
    {
        public int Created { get; private set; }

        public Control CreateHoverPanel()
        {
            Created++;
            return new Control(ThemeService) { ViewSize = new Size(10, 1) };
        }
    }

    private (Control Root, Source Source, HoverPanelHost Host) CreateRoot()
    {
        var root = new Control(_theme) { ViewSize = new Size(60, 20) };
        var source = new Source(_theme) { Position = new Position(2, 0), ViewSize = new Size(10, 1) };
        root.AddControl(source);
        var host = new HoverPanelHost(_pointer, _time, _theme);
        root.AddControl(host);
        host.OnInitializeLayout();
        return (root, source, host);
    }

    [TestMethod]
    public void FindSource_FindsASourceDrawnOutsideItsParentsRectangle()
    {
        // The menu bar is 5 wide, but its right-hand indicator sits at columns 10 to 19, past the bar's own edge.
        var root = new Control(_theme) { ViewSize = new Size(60, 20) };
        var bar = new Control(_theme) { ViewSize = new Size(5, 1) };
        var indicator = new Source(_theme) { Position = new Position(10, 0), ViewSize = new Size(10, 1) };
        bar.AddControl(indicator);
        root.AddControl(bar);

        Assert.AreSame(indicator, HoverPanelHost.FindSource(root, new Position(12, 0)));
        Assert.IsNull(HoverPanelHost.FindSource(root, new Position(30, 0)));
    }

    [TestMethod]
    public void EnteringAndLeavingASource_RaisesOnHoverStartAndOnHoverStop()
    {
        var (_, source, host) = CreateRoot();
        int starts = 0;
        int stops = 0;
        source.OnHoverStart += (_, _) => starts++;
        source.OnHoverStop += (_, _) => stops++;

        _pointer.NoteLastPosition(new Position(4, 0));
        host.Synchronize();
        Assert.AreEqual(1, starts, "the pointer came to the source");
        Assert.AreEqual(0, stops);

        _time.Advance(host.Delay);
        host.Synchronize();
        Assert.IsTrue(host.IsShowing);
        Assert.AreEqual(1, starts, "the panel opening is not a second start");

        _pointer.NoteLastPosition(new Position(40, 15));
        host.Synchronize();
        Assert.IsFalse(host.IsShowing);
        Assert.AreEqual(1, stops, "the pointer left the source and its panel");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void RestingOnASource_OpensThePanelOnlyAfterTheDelay()
    {
        var (_, source, host) = CreateRoot();

        _pointer.NoteLastPosition(new Position(4, 0));
        host.Synchronize();
        Assert.IsFalse(host.IsShowing);

        _time.Advance(host.Delay - TimeSpan.FromMilliseconds(1));
        host.Synchronize();
        Assert.IsFalse(host.IsShowing, "one millisecond before the delay the panel is still waiting");

        _time.Advance(TimeSpan.FromMilliseconds(1));
        host.Synchronize();
        Assert.IsTrue(host.IsShowing);
        Assert.AreSame(source, host.Owner);
        Assert.AreEqual(1, source.Created);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AClickInsideThePanel_KeepsItOpen()
    {
        var (_, _, host) = CreateRoot();
        _pointer.NoteLastPosition(new Position(4, 0));
        host.Synchronize();
        _time.Advance(host.Delay);
        host.Synchronize();
        Assert.IsTrue(host.IsShowing);

        // The panel sits just below the source, on row 1. A click there does not clear the position the host reads.
        _pointer.Dismiss();
        _pointer.NoteLastPosition(new Position(4, 1));
        host.Synchronize();

        Assert.IsTrue(host.IsShowing);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MovingAwayFromTheSourceAndPanel_ClosesIt()
    {
        var (_, _, host) = CreateRoot();
        _pointer.NoteLastPosition(new Position(4, 0));
        host.Synchronize();
        _time.Advance(host.Delay);
        host.Synchronize();

        _pointer.NoteLastPosition(new Position(40, 15));
        host.Synchronize();

        Assert.IsFalse(host.IsShowing);
        Assert.IsNull(host.Owner);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MovingOffAndBackOnTheSource_WaitsForTheDelayAgain()
    {
        var (_, source, host) = CreateRoot();
        _pointer.NoteLastPosition(new Position(4, 0));
        host.Synchronize();
        _time.Advance(host.Delay);
        host.Synchronize();
        _pointer.NoteLastPosition(new Position(40, 15));
        host.Synchronize();

        _pointer.NoteLastPosition(new Position(4, 0));
        host.Synchronize();
        Assert.IsFalse(host.IsShowing, "the rest starts again when the pointer comes back");

        _time.Advance(host.Delay);
        host.Synchronize();
        Assert.IsTrue(host.IsShowing);
        Assert.AreEqual(2, source.Created);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AHiddenSource_IsNotOpened()
    {
        var (_, source, host) = CreateRoot();
        source.IsVisible = false;

        _pointer.NoteLastPosition(new Position(4, 0));
        host.Synchronize();
        _time.Advance(host.Delay);
        host.Synchronize();

        Assert.IsFalse(host.IsShowing);
    }
}
