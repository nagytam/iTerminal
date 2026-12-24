using System.Net.NetworkInformation;
using iTerminal.Presentation.Model;
using iTerminal.Presentation.Xaml.Dialogs;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class SystemInfoSecretsTest
{
    [TestMethod]
    public void SecretNames_AreHiddenWhateverTheCase()
    {
        Assert.IsTrue(SystemInfoDialog.IsSecretName("GITHUB_TOKEN"));
        Assert.IsTrue(SystemInfoDialog.IsSecretName("aws_secret_access_key"));
        Assert.IsTrue(SystemInfoDialog.IsSecretName("DB_PASSWORD"));
        Assert.IsTrue(SystemInfoDialog.IsSecretName("API_KEY"));
    }

    [TestMethod]
    public void OrdinaryNames_ShowTheirValues()
    {
        Assert.IsFalse(SystemInfoDialog.IsSecretName("PATH"));
        Assert.IsFalse(SystemInfoDialog.IsSecretName("HOME"));
        Assert.IsFalse(SystemInfoDialog.IsSecretName("SHELL"));
    }
}

[TestClass]
public class NetworkCopyableFieldTest
{
    private static NetworkInterfaceDetails Interface(string[] ipv4, string[] ipv6, string[] gateways, string? mac) =>
        new("eth0", "Ethernet", OperationalStatus.Up, NetworkInterfaceType.Ethernet, ipv4, ipv6, gateways, [], mac, null, null, null, null);

    [TestMethod]
    public void AnIPv4Address_IsCopiedFirst()
    {
        var field = NetworkDialog.CopyableField(Interface(["192.168.1.20"], ["fe80::1"], ["192.168.1.1"], "AA:BB"));

        Assert.AreEqual(("IPv4", "192.168.1.20"), field);
    }

    [TestMethod]
    public void AnIPv6OnlyInterface_CopiesItsIPv6Address()
    {
        var field = NetworkDialog.CopyableField(Interface([], ["fd00::7"], [], null));

        Assert.AreEqual("fd00::7", field?.Value);
    }

    [TestMethod]
    public void AnInterfaceWithoutAddresses_FallsBackToTheGatewayThenTheMac()
    {
        Assert.AreEqual("10.0.0.1", NetworkDialog.CopyableField(Interface([], [], ["10.0.0.1"], "AA:BB"))?.Value);
        Assert.AreEqual("AA:BB", NetworkDialog.CopyableField(Interface([], [], [], "AA:BB"))?.Value);
    }

    [TestMethod]
    public void AnInterfaceWithNothingToCopy_HasNoField()
    {
        Assert.IsNull(NetworkDialog.CopyableField(Interface([], [], [], " ")));
    }
}

[TestClass]
public class SettingsFooterTest
{
    [TestMethod]
    public void Footer_NamesEveryPageKeyBeforeTheOthers()
    {
        StringAssert.StartsWith(SettingsModel.Footer, "Ctrl+1..9:page");
        StringAssert.Contains(SettingsModel.Footer, "Ctrl+Up/Down:page");
    }
}
