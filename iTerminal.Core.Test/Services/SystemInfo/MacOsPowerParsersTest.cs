using iTerminal.Application.Services.SystemInfo;

namespace iTerminal.Core.Test.Services.SystemInfo;

[TestClass]
public class MacOsPowerParsersTest
{
    [TestMethod]
    public void ParseBatteries_ReadsADischargingBatteryWithItsRemainingTime()
    {
        const string report = "Now drawing from 'Battery Power'\n -InternalBattery-0 (id=1234567)\t76%; discharging; 3:22 remaining present: true\n";

        var batteries = MacOsPowerParsers.ParseBatteries(report);

        var battery = batteries["InternalBattery-0"];
        Assert.AreEqual(BatteryStatus.Discharging, battery.Status);
        Assert.AreEqual(76d, battery.Percent);
        Assert.AreEqual(TimeSpan.FromMinutes(202), battery.TimeRemaining);
        Assert.IsNull(battery.TimeToFull);
    }

    [TestMethod]
    public void ParseBatteries_ReadsTheTimeToFullWhileCharging()
    {
        const string report = "Now drawing from 'AC Power'\n -InternalBattery-0 (id=1234567)\t40%; charging; 1:05 remaining present: true\n";

        var battery = MacOsPowerParsers.ParseBatteries(report)["InternalBattery-0"];

        Assert.AreEqual(BatteryStatus.Charging, battery.Status);
        Assert.AreEqual(TimeSpan.FromMinutes(65), battery.TimeToFull);
        Assert.IsNull(battery.TimeRemaining);
    }

    [TestMethod]
    public void ParseBatteries_TreatsNotChargingAndFullAsTheirOwnStates()
    {
        const string report = " -InternalBattery-0 (id=1)\t100%; charged; 0:00 remaining present: true\n"
            + " -InternalBattery-1 (id=2)\t80%; AC attached; not charging present: true\n";

        var batteries = MacOsPowerParsers.ParseBatteries(report);

        Assert.AreEqual(BatteryStatus.Full, batteries["InternalBattery-0"].Status);
        Assert.IsNull(batteries["InternalBattery-0"].TimeRemaining);
        Assert.AreEqual(BatteryStatus.NotCharging, batteries["InternalBattery-1"].Status);
    }

    [TestMethod]
    public void ParseBatteries_IsEmptyForAMacWithoutABattery()
    {
        const string report = "Now drawing from 'AC Power'\n";

        Assert.AreEqual(0, MacOsPowerParsers.ParseBatteries(report).Count);
    }

    [TestMethod]
    public void StatusOf_ReportsAnUnknownStateAsUnknown()
    {
        Assert.AreEqual(BatteryStatus.Unknown, MacOsPowerParsers.StatusOf("something new"));
        Assert.AreEqual(BatteryStatus.Charging, MacOsPowerParsers.StatusOf("finishing charge"));
    }
}
