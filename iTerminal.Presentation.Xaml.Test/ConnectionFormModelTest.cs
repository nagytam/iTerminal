using iTerminal.Domain.Model.Remote;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class ConnectionFormModelTest
{
    [TestMethod]
    public void TheShortAddServerFormDoesNotOfferWhatItCannotFillIn() =>
        CollectionAssert.AreEqual(
            new[] { RemoteProtocol.Ssh, RemoteProtocol.PowerShell, RemoteProtocol.Ftp, RemoteProtocol.WebDav },
            ConnectionFormModel.Protocols.ToArray());
}
