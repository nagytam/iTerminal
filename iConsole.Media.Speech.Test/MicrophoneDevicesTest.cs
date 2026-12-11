using iConsole.Media.Speech;

namespace iConsole.Media.Speech.Test;

/// <summary>The microphone list and the name lookup that picks the chosen one.</summary>
[TestClass]
public class MicrophoneDevicesTest
{
    private static readonly MicrophoneDevice[] Devices =
    [
        new MicrophoneDevice(0, "Built-in array"),
        new MicrophoneDevice(1, "USB Headset"),
    ];

    [Timeout(60_000)]
    [TestMethod]
    public void IndexOf_FindsTheChosenNameWhateverItsCase()
    {
        Assert.AreEqual(1, MicrophoneDevices.IndexOf("usb headset", Devices));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void IndexOf_IsNullWhenNoNameIsChosenOrTheDeviceIsGone()
    {
        Assert.IsNull(MicrophoneDevices.IndexOf(null, Devices));
        Assert.IsNull(MicrophoneDevices.IndexOf("  ", Devices));
        Assert.IsNull(MicrophoneDevices.IndexOf("Unplugged", Devices), "a device that is no longer there records from the default");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void List_ReadsTheSystemWithoutOpeningAnyDevice()
    {
        // Enumeration only queries the driver; on systems that list no devices the result is empty, never an exception.
        var devices = MicrophoneDevices.List();

        Assert.IsNotNull(devices);
        CollectionAssert.AllItemsAreNotNull(devices.ToList());
    }
}
