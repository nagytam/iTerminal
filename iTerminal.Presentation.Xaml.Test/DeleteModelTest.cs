using iConsole.Localization;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class DeleteModelTest
{
    private static readonly string ForGoodCaption = UiText.Get("Dialog.DeleteForGood", "Delete for good");
    private static readonly string BinCaption = UiText.Get("Menu.Delete", "Delete");
    private static readonly string Warning = UiText.Get("Field.CannotBeUndone", "This cannot be undone.");

    [TestMethod]
    public void WithABin_TheDeleteIsRecoverable_AndTheButtonSaysDelete()
    {
        var model = new DeleteModel("/tmp", [("report.txt", false)], canRecycle: true);

        Assert.IsTrue(model.MoveToRecycleBin);
        Assert.IsFalse(model.IsPermanent);
        Assert.AreEqual(BinCaption, model.ActionText);
        Assert.AreEqual(string.Empty, model.PermanentLine, "no warning while the delete can be undone");
    }

    [TestMethod]
    public void WithoutABin_TheDeleteIsForGood_AndSaysSo()
    {
        var model = new DeleteModel("/tmp", [("report.txt", false)], canRecycle: false);

        Assert.IsTrue(model.IsPermanent);
        Assert.AreEqual(ForGoodCaption, model.ActionText);
        Assert.AreEqual(Warning, model.PermanentLine);
    }

    [TestMethod]
    public void UntickingTheBinBox_MakesTheDeletePermanent_AndTellsTheButtonAndTheWarning()
    {
        var model = new DeleteModel("/tmp", [("report.txt", false)], canRecycle: true);
        var changed = new List<string>();
        model.PropertyChanged += (_, e) => changed.Add(e.PropertyName ?? string.Empty);

        model.MoveToRecycleBin = false;

        Assert.IsTrue(model.IsPermanent);
        Assert.AreEqual(ForGoodCaption, model.ActionText);
        Assert.AreEqual(Warning, model.PermanentLine);
        CollectionAssert.Contains(changed, nameof(DeleteModel.IsPermanent));
        CollectionAssert.Contains(changed, nameof(DeleteModel.ActionText));
        CollectionAssert.Contains(changed, nameof(DeleteModel.PermanentLine));
    }

    [TestMethod]
    public void TickingTheBinBoxAgain_MakesTheDeleteRecoverable()
    {
        var model = new DeleteModel("/tmp", [("report.txt", false)], canRecycle: true);
        model.MoveToRecycleBin = false;

        model.MoveToRecycleBin = true;

        Assert.IsFalse(model.IsPermanent);
        Assert.AreEqual(BinCaption, model.ActionText);
        Assert.AreEqual(string.Empty, model.PermanentLine);
    }
}
