using iTerminal.Application.DevelopmentStudio.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Test;

[TestClass]
public class OpenSolutionModelTest
{
    [TestMethod]
    public async Task ListsTheFoldersAndTheSolutionFilesOnly()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ixt-open-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(Path.Combine(folder, "src"));
            Directory.CreateDirectory(Path.Combine(folder, ".hidden"));
            File.WriteAllText(Path.Combine(folder, "App.sln"), string.Empty);
            File.WriteAllText(Path.Combine(folder, "Lib.slnx"), string.Empty);
            File.WriteAllText(Path.Combine(folder, "notes.txt"), string.Empty);

            var model = new OpenSolutionModel(folder);
            for (var i = 0; i < 500 && model.Rows.Count == 0; i++)
            {
                await Task.Delay(10);
                model.Tick();
            }

            var names = model.Rows.Select(row => row.Name).ToList();
            CollectionAssert.AreEqual(new[] { "src", "App.sln", "Lib.slnx" }, names);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}

[TestClass]
public class OutlineModelTest
{
    [TestMethod]
    public async Task ShowsTheRowsItsReaderReturns()
    {
        IReadOnlyList<OutlineRow> rows = [new OutlineRow(0, "Spec", "spec.md", 3, "A heading")];
        var model = new OutlineModel("Specs", () => rows);
        for (var i = 0; i < 500 && model.Rows.Count == 0; i++)
        {
            await Task.Delay(10);
            model.Tick();
        }

        Assert.AreEqual("Specs", model.Title);
        Assert.AreEqual("Spec", model.Rows.Single().Name);
    }
}
