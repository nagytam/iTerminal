using iTerminal.Application.Services.Links;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Test.Models;

[TestClass]
public class CreateLinkModelKindTest
{
    private string _folder = string.Empty;

    [TestInitialize]
    public void CreateFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), "itk-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
    }

    [TestCleanup]
    public void RemoveFolder()
    {
        Directory.Delete(_folder, recursive: true);
    }

    [TestMethod]
    public void ACreateLinkChoiceIsAHardLinkOnlyForAFile()
    {
        var file = Path.Combine(_folder, "data.txt");
        File.WriteAllText(file, "x");
        var model = new CreateLinkModel(file, targetIsFolder: false, otherFolder: null);

        model.IsHardLink = true;

        Assert.AreEqual(LinkKind.Hard, model.Kind);
        Assert.IsFalse(model.IsJunction);
    }

    [TestMethod]
    public void ACreateLinkChoiceIsNeverAHardLinkForAFolderAndNeverAJunctionOffWindows()
    {
        var model = new CreateLinkModel(_folder, targetIsFolder: true, otherFolder: null);

        model.IsHardLink = true;
        model.IsJunction = true;

        Assert.IsFalse(model.CanHardLink);
        Assert.AreEqual(OperatingSystem.IsWindows() ? LinkKind.Junction : LinkKind.Symbolic, model.Kind);
    }
}
