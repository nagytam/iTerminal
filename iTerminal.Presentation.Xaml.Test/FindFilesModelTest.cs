using iTerminal.Application.Services.Search;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class FindFilesModelTest
{
    [TestMethod]
    public void EveryFieldOfASavedSearchComesBack()
    {
        string folder = Path.GetFullPath(Path.GetTempPath());
        SavedSearch search = new("Old logs", " log$", true, "error \\d+", true, folder, false, "12", "30");
        Store store = new();
        FindFilesModel source = new(new FileSearchService(), folder);
        source.Load(search);

        Assert.IsTrue(source.Save(store, search.Name), source.Status);

        Assert.AreEqual(search, store.All.Single());
    }

    private sealed class Store : ISavedSearchService
    {
        private readonly List<SavedSearch> _all = [];

        public IReadOnlyList<SavedSearch> All => _all;

        public event EventHandler? Changed;

        public bool Save(SavedSearch search)
        {
            _all.Add(search);
            Changed?.Invoke(this, EventArgs.Empty);
            return true;
        }

        public void Remove(string name) => _all.RemoveAll(search => search.Name == name);
    }
}
