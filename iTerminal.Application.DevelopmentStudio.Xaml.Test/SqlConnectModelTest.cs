using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;
using iTerminal.Application.DevelopmentStudio.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Test;

[TestClass]
public class SqlConnectModelTest
{
    [TestMethod]
    public void AServerNeedsAServer_AndALoginAUser()
    {
        var model = new SqlConnectModel();

        Assert.IsNull(model.Profile());
        StringAssert.Contains(model.Status, "server");

        model.Server = "localhost";
        model.Authentication = SqlConnectModel.LoginAuthentication;
        Assert.IsNull(model.Profile());
        StringAssert.Contains(model.Status, "user name");

        model.UserName = "ann";
        var profile = model.Profile();
        Assert.IsNotNull(profile);
        Assert.IsFalse(profile.IntegratedSecurity);
        Assert.AreEqual("ann", profile.UserName);
    }

    [TestMethod]
    public void ASqliteFileIsItsDatabase()
    {
        var model = new SqlConnectModel { Provider = SqlProvider.Sqlite, Database = " /data/shop.db " };

        var profile = model.Profile();

        Assert.AreEqual(SqlProvider.Sqlite, profile!.Provider);
        Assert.AreEqual("/data/shop.db", profile.Database);
    }

    [TestMethod]
    public void AnExistingProfileFillsTheForm()
    {
        var model = new SqlConnectModel(new SqlConnectionProfile("Shop", SqlProvider.SqlServer, "srv", "db", "ann", false, true));

        Assert.AreEqual("Login", model.Authentication);
        Assert.AreEqual("yes", model.Trust);
        Assert.AreEqual("srv", model.Server);
    }
}
