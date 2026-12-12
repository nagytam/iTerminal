using iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Documentation;

namespace iTerminal.Application.DevelopmentStudio.Test.Workloads.DotNet.Documentation;

[TestClass]
public class XmlDocumentationTreeTest
{
    private static DocumentationNode Build(params (string Id, string Summary)[] entries) =>
        XmlDocumentationTree.Build("project-key", "Shop", entries);

    private static DocumentationNode Child(DocumentationNode node, string name) =>
        node.Children.Single(child => child.Name == name);

    private static IReadOnlyList<DocumentationNode> Shop() => Build(
        ("T:Shop.Orders.Order", "An order with Line lines."),
        ("M:Shop.Orders.Order.Add(System.String,System.Collections.Generic.List{System.Int32})", "Adds a line."),
        ("P:Shop.Orders.Order.Total", "The total."),
        ("T:Shop.Orders.Order.Status", "The states."),
        ("T:Shop.Repo`1", "A repository."),
        ("M:Shop.Repo`1.Find(`0)", "Finds an item."),
        ("T:Shop.Util", "Helpers."),
        ("M:Shop.Util.#ctor", "Creates the helper."),
        ("M:Shop.Util.System#IDisposable#Dispose", "Releases the helper."),
        ("P:Shop.Util.Item(System.Int32)", "The item at an index."),
        ("M:Shop.Ghost.Run", "Runs without a type entry."),
        ("N:Shop", "Namespaces have no entry of their own and are skipped."),
        ("X:Ignored", "An unknown kind."))
        .Children.Single().Children;

    [TestMethod]
    public void TheRootIsTheProjectAndTheNamespacesAreNestedInIt()
    {
        DocumentationNode root = Build(("T:Shop.Util", "Helpers."));

        Assert.AreEqual(DocumentationNodeKind.Project, root.Kind);
        Assert.AreEqual("Shop", root.Name);
        Assert.AreEqual("project-key", root.Key);
        DocumentationNode shop = root.Children.Single();
        Assert.AreEqual(DocumentationNodeKind.Namespace, shop.Kind);
        Assert.AreEqual("N:Shop", shop.Key);
        Assert.AreEqual("Util", shop.Children.Single().Name);
    }

    [TestMethod]
    public void ANamespaceHoldsItsNamespacesThenItsTypesThenTheirOrderedByName()
    {
        IReadOnlyList<DocumentationNode> children = Shop();

        Assert.AreSequenceEqual(
            new[] { "Orders", "Ghost", "Repo<T1>", "Util" },
            children.Select(child => child.Name).ToArray());
        Assert.AreEqual(DocumentationNodeKind.Namespace, children[0].Kind);
        Assert.AreEqual(DocumentationNodeKind.Type, children[1].Kind);
    }

    [TestMethod]
    public void NestedTypesAndMembersSitUnderTheirOwnerAndKeepTheirSummaries()
    {
        DocumentationNode order = Child(Shop().Single(node => node.Name == "Orders"), "Order");
        Assert.AreEqual("An order with Line lines.", order.Summary);

        Assert.AreSequenceEqual(
            new[] { "Status", "Add(String, List<Int32>)", "Total" },
            order.Children.Select(child => child.Name).ToArray());
        Assert.AreEqual(DocumentationNodeKind.Type, order.Children[0].Kind);
        Assert.AreEqual("The states.", order.Children[0].Summary);
        Assert.AreEqual(DocumentationNodeKind.Member, order.Children[1].Kind);
        Assert.AreEqual("Adds a line.", order.Children[1].Summary);
        Assert.AreEqual("M:Shop.Orders.Order.Add(System.String,System.Collections.Generic.List{System.Int32})", order.Children[1].Key);
    }

    [TestMethod]
    public void ConstructorsExplicitImplementationsAndIndexersAreNamedAsCodeWritesThem()
    {
        DocumentationNode helper = Shop().Single(node => node.Name == "Util");

        Assert.AreSequenceEqual(
            new[] { ".ctor()", "IDisposable.Dispose()", "Item[Int32]" },
            helper.Children.Select(child => child.Name).ToArray());
    }

    [TestMethod]
    public void AGenericTypeShowsItsArityAndAGenericParameterShowsItsPosition()
    {
        DocumentationNode repo = Shop().Single(node => node.Name == "Repo<T1>");

        Assert.AreEqual("A repository.", repo.Summary);
        Assert.AreEqual("Find(T0)", repo.Children.Single().Name);
    }

    [TestMethod]
    public void ATypeWithOnlyMembersIsStillShownWithAnEmptySummary()
    {
        DocumentationNode ghost = Shop().Single(node => node.Name == "Ghost");

        Assert.AreEqual(DocumentationNodeKind.Type, ghost.Kind);
        Assert.AreEqual(string.Empty, ghost.Summary);
        Assert.AreEqual("Run()", ghost.Children.Single().Name);
    }

    [TestMethod]
    public void AProjectWithNoEntriesHasNoChildren()
    {
        DocumentationNode root = Build();

        Assert.AreEqual(0, root.Children.Count);
    }
}
