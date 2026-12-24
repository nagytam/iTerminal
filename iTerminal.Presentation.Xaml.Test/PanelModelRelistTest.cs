using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class PanelModelRelistTest
{
    [TestMethod]
    public void TheCursorStaysOnItsOwnRowOfTwoWithOneName()
    {
        FileEntry first = new("x.log", false, Url: new iConsole.Data.Url(Path.Combine(Path.GetTempPath(), "a", "x.log")));
        FileEntry second = new("x.log", false, Url: new iConsole.Data.Url(Path.Combine(Path.GetTempPath(), "b", "x.log")));
        PanelModel panel = new() { Entries = [first, second] };
        panel.Current = second;

        panel.Relist([first, second with { }]);

        Assert.AreEqual(second.Url!.FullUrl, panel.Current!.Url!.FullUrl);
    }
}
