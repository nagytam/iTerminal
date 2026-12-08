using iTerminal.Presentation.Model;

namespace iTerminal.Core.Model.Test;

/// <summary>The share names an SMB connect form completes from: filtered as typed, prefix matches first, and nothing when the listing has nothing yet.</summary>
[TestClass]
public class ShareCompletionModelTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void UpdateMatchingValues_OffersPrefixMatchesBeforeOtherMatches()
    {
        var model = new ShareCompletionModel(() => ["Backup", "Public", "UsersPublic"]);

        model.UpdateMatchingValues("pub");

        CollectionAssert.AreEqual(new[] { "Public", "UsersPublic" }, model.MatchingValues.ToList());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void UpdateMatchingValues_IsCaseInsensitive()
    {
        var model = new ShareCompletionModel(() => ["Public"]);

        model.UpdateMatchingValues("PUB");

        CollectionAssert.AreEqual(new[] { "Public" }, model.MatchingValues.ToList());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void UpdateMatchingValues_EmptyTextOffersEveryShare()
    {
        var model = new ShareCompletionModel(() => ["Backup", "Public"]);

        model.UpdateMatchingValues(string.Empty);

        CollectionAssert.AreEqual(new[] { "Backup", "Public" }, model.MatchingValues.ToList());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void UpdateMatchingValues_NoListingYetOffersNothing()
    {
        var model = new ShareCompletionModel(() => null);

        model.UpdateMatchingValues("p");

        Assert.AreEqual(0, model.MatchingValues.Count);
        Assert.AreEqual(0, model.Completions.Count());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void InsertCompletion_DoesNotRememberTheTypedText()
    {
        var model = new ShareCompletionModel(() => ["Public"]);

        model.InsertCompletion("typed-by-user");

        Assert.AreEqual(0, model.Completions.Count());
    }
}
