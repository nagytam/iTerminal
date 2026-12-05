using iTerminal.Domain.Data;
using iTerminal.Presentation.Model;
using iTerminal.Presentation.Dialogs;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Net.NetworkInformation;
using iConsole.Data;
using iConsole.Services;
using iTerminal.Core.Data;
using iTerminal.Core.Dialogs;
using iTerminal.Core.Model;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Dialogs.Test;

[TestClass]
public class NetworkManagerDialogTest
{
    private const int StatusColumn = 1;

    /// <summary>The periodic read is off: each test publishes the interfaces it shows, and a read of this machine would overwrite them.</summary>
    private static NetworkManagerDialog Create(NetworkInfoModel? model = null) =>
        new(model ?? new NetworkInfoModel(), TestTheme(), Mock.Of<IBeepService>(), new DateTimeProviderService(), null, new SystemTimeProvider())
        {
            SamplesInBackground = false,
        };

    private static NetworkInterfaceDetails Interface(string name, string? ipv4 = null, OperationalStatus status = OperationalStatus.Up, string description = "") =>
        new(name, description, status, NetworkInterfaceType.Ethernet, ipv4 is null ? [] : [ipv4], [], [], [], null, null, null, null, null);

    [Timeout(60_000)]
    [TestMethod]
    public async Task NoInterfacesIsSaidRatherThanLeftBlank()
    {
        var model = new NetworkInfoModel();
        var dialog = Create(model);
        await ShowAsync(dialog);

        Assert.AreEqual("Network manager", dialog.Title);
        dialog.OnIdle();
        AssertScreenContains(Render(dialog), "Reading the network interfaces");

        model.IsLoaded = true;
        dialog.SampleNowForTest();
        dialog.OnIdle();
        AssertScreenContains(Render(dialog), "No network interfaces found.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheTableFillsTheDialogAboveTheDetailsAndTheButtons()
    {
        var dialog = Create();
        await ShowAsync(dialog);

        var table = dialog.TableForTest;

        Assert.AreEqual(dialog.ViewSize.Width - 2, table.ViewSize.Width);
        Assert.AreEqual(dialog.ViewSize.Height - NetworkManagerDialog.ChromeRows, table.ViewSize.Height);
    }

    /// <summary>The table is bound to the model's list: an interface that arrives after the dialog opened is drawn on the next repaint.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task AnInterfaceThatArrivesWhileOpenIsDrawnWithoutReopening()
    {
        var model = new NetworkInfoModel { IsLoaded = true };
        var dialog = Create(model);
        await ShowAsync(dialog);
        dialog.SampleNowForTest();
        dialog.OnIdle();
        AssertScreenContains(Render(dialog), "No network interfaces found.");

        model.Networks.Add(new NetworkInfo { Name = "Loopback-Pseudo" });
        dialog.SampleNowForTest();
        dialog.OnIdle();

        AssertScreenContains(Render(dialog), "Loopback-Pseudo");
        AssertScreenDoesNotContain(Render(dialog), "No network interfaces found.");
    }

    /// <summary>The name and the description share the width that is left, so the columns always fit the dialog.</summary>
    [Timeout(60_000)]
    [TestMethod]
    [DataRow(60)]
    [DataRow(120)]
    public async Task TheColumnsFitTheDialogWidth(int width)
    {
        var dialog = Create();
        await ShowAsync(dialog, new Size(width, 30));

        var columns = dialog.TableForTest.Columns;
        int used = columns.Sum(c => c.Width) + (columns.Count - 1) * 1;

        Assert.AreEqual(4, columns.Count);
        Assert.AreEqual(NetworkManagerDialog.StatusColumnWidth, columns[StatusColumn].Width);
        Assert.AreEqual(NetworkManagerDialog.AddressColumnWidth, columns[2].Width);
        Assert.AreEqual((int)dialog.TableForTest.ViewSize.Width, used);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EscapeClosesIt()
    {
        var dialog = Create();
        var root = await ShowAsync(dialog);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Escape));

        Assert.IsFalse(root.Controls.AsSnapshot().Contains(dialog));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TypingInTheFilterNarrowsTheInterfacesByName()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        dialog.PublishForTest(Interface("Ethernet0"), Interface("Loopback-Pseudo"));
        dialog.OnIdle();
        Assert.AreEqual(2, dialog.RowsForTest.Count);

        await TypeAsync(dialog.FilterBoxForTest, "loop");
        dialog.OnIdle();

        Assert.AreEqual("Loopback-Pseudo", dialog.RowsForTest.Single().Name);
        AssertScreenContains(Render(dialog), "1 of 2 interfaces, 2 up");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFilterCanMatchAnAddressAndAStatus()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        dialog.PublishForTest(Interface("Ethernet0", "192.168.1.20"), Interface("Wi-Fi", "10.0.0.5", OperationalStatus.Down));
        dialog.OnIdle();

        await TypeAsync(dialog.FilterBoxForTest, "192.168");
        dialog.OnIdle();
        Assert.AreEqual("Ethernet0", dialog.RowsForTest.Single().Name);

        dialog.FilterBoxForTest.Text = "down";
        dialog.OnIdle();
        Assert.AreEqual("Wi-Fi", dialog.RowsForTest.Single().Name);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFilterThatMatchesNothingSaysSo()
    {
        var model = new NetworkInfoModel { IsLoaded = true };
        var dialog = Create(model);
        await ShowAsync(dialog);
        dialog.PublishForTest(Interface("Ethernet0"));
        dialog.OnIdle();

        dialog.FilterBoxForTest.Text = "no-interface-is-called-this";
        dialog.OnIdle();

        AssertScreenContains(Render(dialog), "No interface matches the filter.");
        AssertScreenDoesNotContain(Render(dialog), "No network interfaces found.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlRightChangesTheSortColumnWhileTheTableHasFocus()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        dialog.TableForTest.SetFocus();

        Assert.IsTrue(await dialog.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.RightArrow, false, false, true)));

        Assert.AreEqual(StatusColumn, dialog.SortColumnForTest);
        Assert.IsFalse(dialog.SortDescendingForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlCCopiesTheSelectedAddressAndSaysSo()
    {
        var clipboard = new InProcessTextClipboardService();
        using var scope = TextClipboard.Scope(clipboard);
        var dialog = Create();
        await ShowAsync(dialog);
        dialog.PublishForTest(Interface("Ethernet0", "192.168.1.20"));
        dialog.OnIdle();
        dialog.TableForTest.SetFocus();

        Assert.IsTrue(await dialog.HandleKeyEventAsync(new KeyEvent('\u0003', ConsoleKey.C, false, false, true)));
        dialog.OnIdle();

        Assert.AreEqual("192.168.1.20", await clipboard.GetTextAsync());
        Assert.IsTrue(dialog.SummaryForTest.Contains("192.168.1.20", StringComparison.Ordinal), dialog.SummaryForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CopyWithoutAnIpv4AddressSaysWhy()
    {
        using var scope = TextClipboard.Scope(new InProcessTextClipboardService());
        var dialog = Create();
        await ShowAsync(dialog);
        dialog.PublishForTest(Interface("Bluetooth"));
        dialog.OnIdle();
        dialog.TableForTest.SetFocus();

        await dialog.HandleKeyEventAsync(new KeyEvent('\u0003', ConsoleKey.C, false, false, true));
        dialog.OnIdle();

        Assert.AreEqual("This interface has no IPv4 address.", dialog.SummaryForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheDetailsPaneDescribesTheSelectedInterface()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        var network = new NetworkInterfaceDetails("Ethernet0", "Intel Ethernet", OperationalStatus.Up, NetworkInterfaceType.Ethernet,
            ["192.168.1.20"], ["fe80::1"], ["192.168.1.1"], ["192.168.1.1", "8.8.8.8"], "AA-BB-CC-DD-EE-FF", 1_000_000_000, 1500, 2048, 1024);
        dialog.PublishForTest(network);
        dialog.OnIdle();

        IReadOnlyList<string> lines = dialog.DetailLinesForTest();

        Assert.AreEqual(NetworkManagerDialog.DetailLineCount, lines.Count);
        Assert.AreEqual("Intel Ethernet", lines[0]);
        Assert.AreEqual("IPv4 192.168.1.20   IPv6 fe80::1", lines[1]);
        Assert.AreEqual("Gateway 192.168.1.1   DNS 192.168.1.1, 8.8.8.8", lines[2]);
        Assert.AreEqual("MAC AA-BB-CC-DD-EE-FF   Speed 1 Gbit/s   MTU 1500", lines[3]);
        Assert.IsTrue(lines[4].StartsWith("Received ", StringComparison.Ordinal) && lines[4].Contains("Sent", StringComparison.Ordinal), lines[4]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheDetailsPaneIsEmptyWithoutASelection()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        dialog.OnIdle();

        IReadOnlyList<string> lines = dialog.DetailLinesForTest();

        Assert.IsTrue(lines.All(string.IsNullOrEmpty));
    }
}
