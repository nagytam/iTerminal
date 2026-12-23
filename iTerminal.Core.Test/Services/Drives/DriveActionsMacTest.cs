using iTerminal.Application.Services.Drives;

namespace iTerminal.Core.Test.Services.Drives;

[TestClass]
public class DriveActionsMacTest
{
    private const string AttachReport = """
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
        <plist version="1.0">
        <dict>
            <key>system-entities</key>
            <array>
                <dict>
                    <key>dev-entry</key>
                    <string>/dev/disk4</string>
                    <key>mount-point</key>
                    <string>/Volumes/Ubuntu</string>
                </dict>
            </array>
        </dict>
        </plist>
        """;

    private const string InfoReport = """
        <?xml version="1.0" encoding="UTF-8"?>
        <plist version="1.0">
        <dict>
            <key>images</key>
            <array>
                <dict>
                    <key>image-path</key>
                    <string>/Users/test/Downloads/ubuntu.iso</string>
                    <key>system-entities</key>
                    <array>
                        <dict>
                            <key>dev-entry</key>
                            <string>/dev/disk4</string>
                            <key>mount-point</key>
                            <string>/Volumes/Ubuntu</string>
                        </dict>
                    </array>
                </dict>
            </array>
        </dict>
        </plist>
        """;

    [TestMethod]
    public void MacImageEntities_ReadsTheDeviceAndMountPointOfEachEntity()
    {
        var entities = DriveActionsService.MacImageEntities(AttachReport);

        Assert.AreEqual(1, entities.Count);
        Assert.AreEqual("/dev/disk4", entities[0].Device);
        Assert.AreEqual("/Volumes/Ubuntu", entities[0].MountPoint);
    }

    [TestMethod]
    public void MacAttachedDevices_FindsTheDeviceOfAnAttachedImage()
    {
        var images = DriveActionsService.MacAttachedDevices(InfoReport);

        Assert.AreEqual(1, images.Count);
        Assert.AreEqual("/Users/test/Downloads/ubuntu.iso", images[0].ImagePath);
        Assert.AreEqual("/dev/disk4", images[0].Device);
    }

    [TestMethod]
    public void MacImageEntities_IsEmptyForAGarbledReport()
    {
        Assert.AreEqual(0, DriveActionsService.MacImageEntities("not a plist").Count);
    }
}
