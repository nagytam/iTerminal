using System.Text.RegularExpressions;
using iTerminal.Infrastructure.AI;

namespace iTerminal.Core.Test.AI;

[TestClass]
public class LlamaCppModelCatalogTest
{
    [TestMethod]
    public void EveryModelIsPinnedToACommitWithItsSizeAndDigest()
    {
        var commit = new Regex("^[0-9a-f]{40}$");
        var digest = new Regex("^[0-9a-f]{64}$");

        Assert.IsTrue(LlamaCppModelCatalog.Models.Count >= 1);
        CollectionAssert.AreEqual(
            LlamaCppModelCatalog.Models.Select(model => model.Id).Distinct().ToArray(),
            LlamaCppModelCatalog.Models.Select(model => model.Id).ToArray(),
            "Model ids are unique.");

        foreach (LlamaCppModel model in LlamaCppModelCatalog.Models)
        {
            Assert.IsTrue(commit.IsMatch(model.Commit), $"{model.Id} is pinned to a commit, not a branch.");
            Assert.IsTrue(digest.IsMatch(model.Sha256), $"{model.Id} has a SHA-256 digest.");
            Assert.IsTrue(model.Size > 0, $"{model.Id} has a size.");
            Assert.IsTrue(model.Address.StartsWith($"https://huggingface.co/{model.Repository}/resolve/{model.Commit}/", StringComparison.Ordinal));
            Assert.AreEqual(model.Id + ".gguf", model.FileName);
        }
    }

    [TestMethod]
    public void FindRefusesANameOutsideTheCatalogue()
    {
        Assert.IsNull(LlamaCppModelCatalog.Find("org/somewhere:Q4_K_M"));
        Assert.IsNull(LlamaCppModelCatalog.Find("QWEN2.5-0.5B-INSTRUCT-Q4_K_M"), "Names are matched exactly.");
        Assert.IsNotNull(LlamaCppModelCatalog.Find(LlamaCppModelCatalog.Models[0].Id));
    }
}
