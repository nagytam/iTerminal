using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Test;

[TestClass]
public class SqlCompletionTest
{
    private static readonly SqlCompletionSchema Schema = new(
        ["Customers", "Orders"],
        new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Customers"] = ["Id", "Name"],
            ["Orders"] = ["Id", "Customer", "Total"],
        });

    /// <summary>Completes the text as if the cursor were at its end, the way the editor asks for it.</summary>
    private static SqlCompletionResult Complete(string text) => SqlCompletion.Suggest(text, text.Length, Schema);

    private static IEnumerable<string> Texts(SqlCompletionResult result) => result.Items.Select(item => item.Text);

    [TestMethod]
    public void AfterFrom_OffersTablesAndViewsOnly()
    {
        SqlCompletionResult result = Complete("SELECT * FROM ");

        CollectionAssert.AreEquivalent(new[] { "Customers", "Orders" }, Texts(result).ToList());
        Assert.IsTrue(result.Items.All(item => item.Kind == SqlCompletionKind.Table));
    }

    [TestMethod]
    public void PrefixFiltersTheTablesCaseInsensitively()
    {
        SqlCompletionResult result = Complete("SELECT * FROM cu");

        Assert.AreEqual("cu", result.Prefix);
        CollectionAssert.AreEqual(new[] { "Customers" }, Texts(result).ToList());
    }

    [TestMethod]
    public void AfterAliasDot_OffersTheColumnsOfThatTable()
    {
        SqlCompletionResult result = SqlCompletion.Suggest("SELECT o. FROM Orders AS o", "SELECT o.".Length, Schema);

        Assert.AreEqual(string.Empty, result.Prefix);
        CollectionAssert.AreEquivalent(new[] { "Id", "Customer", "Total" }, Texts(result).ToList());
        Assert.IsTrue(result.Items.All(item => item.Kind == SqlCompletionKind.Column));
    }

    [TestMethod]
    public void AfterTableDot_ResolvesTheTableByItsName()
    {
        string text = "SELECT Customers.Na FROM Customers";
        SqlCompletionResult result = SqlCompletion.Suggest(text, "SELECT Customers.Na".Length, Schema);

        Assert.AreEqual("Na", result.Prefix);
        CollectionAssert.AreEqual(new[] { "Name" }, Texts(result).ToList());
    }

    [TestMethod]
    public void AliasIsResolvedAcrossJoins()
    {
        string text = "SELECT c.Name FROM Customers c JOIN Orders o ON o.Customer = c.Id WHERE o.T";

        SqlCompletionResult result = SqlCompletion.Suggest(text, text.Length, Schema);

        Assert.AreEqual("T", result.Prefix);
        CollectionAssert.AreEqual(new[] { "Total" }, Texts(result).ToList());
    }

    [TestMethod]
    public void UnqualifiedColumns_AreOfferedForTheTablesInScope()
    {
        string text = "SELECT Tot FROM Orders";
        SqlCompletionResult result = SqlCompletion.Suggest(text, "SELECT Tot".Length, Schema);

        Assert.IsTrue(result.Items.Any(item => item.Kind == SqlCompletionKind.Column && item.Text == "Total"));
    }

    [TestMethod]
    public void UnqualifiedColumns_DoNotIncludeTablesOutOfScope()
    {
        SqlCompletionResult result = Complete("SELECT Na FROM Orders");

        Assert.IsFalse(result.Items.Any(item => item.Text == "Name"));
    }

    [TestMethod]
    public void Keywords_AreCompletedInLowerCaseWhenTypedLowerCase()
    {
        SqlCompletionResult result = Complete("sel");

        Assert.AreEqual("sel", result.Prefix);
        Assert.IsTrue(result.Items.Any(item => item.Text == "select" && item.Kind == SqlCompletionKind.Keyword));
    }

    [TestMethod]
    public void Keywords_AreUpperCaseWhenTypedUpperCase()
    {
        SqlCompletionResult result = Complete("SEL");

        Assert.IsTrue(result.Items.Any(item => item.Text == "SELECT"));
    }

    [TestMethod]
    public void Functions_AreOffered()
    {
        SqlCompletionResult result = Complete("SELECT COU");

        Assert.IsTrue(result.Items.Any(item => item.Text == "COUNT" && item.Kind == SqlCompletionKind.Function));
    }

    [TestMethod]
    public void NothingIsOfferedInsideAStringLiteral()
    {
        SqlCompletionResult result = Complete("SELECT * FROM Orders WHERE Name = 'Cu");

        Assert.AreEqual(0, result.Items.Count);
    }

    [TestMethod]
    public void NothingIsOfferedInsideALineComment()
    {
        SqlCompletionResult result = Complete("SELECT 1 -- FROM ");

        Assert.AreEqual(0, result.Items.Count);
    }

    [TestMethod]
    public void NothingIsOfferedInsideABlockComment()
    {
        SqlCompletionResult result = Complete("SELECT /* FROM ");

        Assert.AreEqual(0, result.Items.Count);
    }

    [TestMethod]
    public void CompletionResumesAfterACommentEnds()
    {
        SqlCompletionResult result = Complete("SELECT /* note */ * FROM Cu");

        CollectionAssert.AreEqual(new[] { "Customers" }, Texts(result).ToList());
    }

    [TestMethod]
    public void UnknownQualifier_OffersNothing()
    {
        SqlCompletionResult result = Complete("SELECT zz.");

        Assert.AreEqual(0, result.Items.Count);
    }

    [TestMethod]
    public void TheCursorOffset_IsUsedNotTheEndOfTheText()
    {
        string text = "SELECT * FROM Orders";
        int offsetAfterSelect = "SELECT ".Length;

        SqlCompletionResult result = SqlCompletion.Suggest(text, offsetAfterSelect, Schema);

        Assert.AreEqual(string.Empty, result.Prefix);
        Assert.IsTrue(result.Items.Any(item => item.Kind == SqlCompletionKind.Keyword));
    }

    [TestMethod]
    public void AnOffsetBeyondTheText_IsClamped()
    {
        SqlCompletionResult result = SqlCompletion.Suggest("SELECT * FROM cu", 999, Schema);

        CollectionAssert.AreEqual(new[] { "Customers" }, Texts(result).ToList());
    }

    [TestMethod]
    public void BracketedNames_AreUnbracketed()
    {
        var schema = new SqlCompletionSchema(
            ["Order Lines"],
            new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase) { ["Order Lines"] = ["Qty"] });

        SqlCompletionResult result = SqlCompletion.Suggest("SELECT ol. FROM [dbo].[Order Lines] ol", "SELECT ol.".Length, schema);

        CollectionAssert.AreEqual(new[] { "Qty" }, Texts(result).ToList());
    }

    [TestMethod]
    public void TheResultIsCappedAtMaxItems()
    {
        var tables = Enumerable.Range(0, 500).Select(i => "T" + i).ToList();
        var schema = new SqlCompletionSchema(tables, new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase));

        SqlCompletionResult result = SqlCompletion.Suggest("SELECT * FROM ", "SELECT * FROM ".Length, schema);

        Assert.AreEqual(SqlCompletion.MaxItems, result.Items.Count);
    }

    [TestMethod]
    public void NoDuplicates_AreOffered()
    {
        SqlCompletionResult result = Complete("SELECT Name FROM Customers Name");

        var names = Texts(result).Where(text => text.Equals("Name", StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.AreEqual(1, names.Count);
    }

    [TestMethod]
    public void EmptyScript_OffersTheKeywordsAndFunctions()
    {
        SqlCompletionResult result = SqlCompletion.Suggest(string.Empty, 0, SqlCompletionSchema.Empty);

        Assert.IsTrue(result.Items.Any(item => item.Kind == SqlCompletionKind.Keyword));
        Assert.IsTrue(result.Items.Any(item => item.Kind == SqlCompletionKind.Function));
    }
}
