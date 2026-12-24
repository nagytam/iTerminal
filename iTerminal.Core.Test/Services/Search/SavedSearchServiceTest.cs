using iTerminal.Application.Services;
using iTerminal.Application.Services.Search;
using iTerminal.Infrastructure.Services;
using iTerminal.Domain.Data;

namespace iTerminal.Core.Test.Services.Search;

/// <summary>The searches saved from Find Files.</summary>
[TestClass]
public class SavedSearchServiceTest
{
    private readonly SettingsService _settings = new();

    [TestMethod]
    public void ASavedSearchIsReadBackByAnotherInstance()
    {
        var saved = new SavedSearch("Logs", "\\.log$", NameIsRegex: true, Containing: "error", Folder: "/var", OlderDays: "7");

        Assert.IsTrue(new SavedSearchService(_settings).Save(saved));

        Assert.AreEqual(saved, new SavedSearchService(_settings).All.Single());
    }

    [TestMethod]
    public void TheSameNameReplacesAndRemoveForgets()
    {
        var service = new SavedSearchService(_settings);
        var changes = 0;
        service.Changed += (_, _) => changes++;

        service.Save(new SavedSearch("Logs", "*.log"));
        service.Save(new SavedSearch(" logs ", "*.txt"));
        Assert.AreEqual("*.txt", service.All.Single().Patterns);

        service.Remove("LOGS");

        Assert.AreEqual(0, service.All.Count);
        Assert.AreEqual(3, changes);
    }

    [TestMethod]
    [DataRow("  ")]
    [DataRow("-")]
    [DataRow("a\tb")]
    public void ANameAMenuCannotShowIsRefused(string name)
    {
        var service = new SavedSearchService(_settings);

        Assert.IsFalse(service.Save(new SavedSearch(name)));
        Assert.AreEqual(0, service.All.Count);
    }

    [TestMethod]
    public void SettingsThatCannotBeReadAreNoSearches()
    {
        _settings.Set(Settings.SavedSearches, "not json");

        Assert.AreEqual(0, new SavedSearchService(_settings).All.Count);
    }
}
