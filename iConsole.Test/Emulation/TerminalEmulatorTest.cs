using iConsole.Emulation;
using iConsole.Display;
using iConsole.Helper;

namespace iConsole.Test.Emulation;

[TestClass]
public class TerminalEmulatorTest
{
    private static string Line(TerminalEmulator emulator, int row) =>
        new(emulator.Screen[row].Select(c => c.Character).ToArray());

    private static string Text(TerminalEmulator emulator, int row) => Line(emulator, row).TrimEnd();

    [TestMethod]
    public void Print_WritesCharactersAndMovesTheCursor()
    {
        var emulator = new TerminalEmulator(10, 3);
        emulator.Feed("hi");
        Assert.AreEqual("hi", Text(emulator, 0));
        Assert.AreEqual((0, 2), (emulator.CursorRow, emulator.CursorColumn));
    }

    [TestMethod]
    public void PendingWrap_SetsInTheLastColumn_AndWrapsOnTheNextCharacter()
    {
        var emulator = new TerminalEmulator(3, 3);
        emulator.Feed("abc");
        Assert.AreEqual((0, 2), (emulator.CursorRow, emulator.CursorColumn), "the cursor stays in the last column");
        Assert.IsTrue(emulator.Snapshot().PendingWrap);

        emulator.Feed("d");
        Assert.AreEqual("abc", Text(emulator, 0));
        Assert.AreEqual("d", Text(emulator, 1));
        Assert.AreEqual((1, 1), (emulator.CursorRow, emulator.CursorColumn));
    }

    [TestMethod]
    public void PendingWrap_IsClearedByCursorMovement()
    {
        var emulator = new TerminalEmulator(3, 3);
        emulator.Feed("abc\u001b[1G");
        emulator.Feed("X");
        Assert.AreEqual("Xbc", Text(emulator, 0));
        Assert.AreEqual(0, emulator.CursorRow);
    }

    [TestMethod]
    public void Autowrap_Off_OverwritesTheLastColumn()
    {
        var emulator = new TerminalEmulator(3, 2);
        emulator.Feed("\u001b[?7labcd");
        Assert.AreEqual("abd", Text(emulator, 0));
        Assert.AreEqual("", Text(emulator, 1));
    }

    [TestMethod]
    public void WideCharacter_OccupiesTwoCells_AndWrapsAtTheLastColumn()
    {
        var emulator = new TerminalEmulator(4, 2);
        emulator.Feed("a中");
        Assert.AreEqual('a', emulator.Screen[0][0].Character);
        Assert.AreEqual('中', emulator.Screen[0][1].Character);
        Assert.AreEqual(TextWidth.Continuation, emulator.Screen[0][2].Character);

        emulator.Feed("bc中");
        Assert.AreEqual('c', emulator.Screen[1][0].Character, "b fills the last column, so c wraps");
        Assert.AreEqual('中', emulator.Screen[1][1].Character, "the wide character fits after c");
        Assert.AreEqual(TextWidth.Continuation, emulator.Screen[1][2].Character);
    }

    [TestMethod]
    public void WideCharacter_WithAutowrapOff_IsNotWrittenAtTheLastColumn()
    {
        var emulator = new TerminalEmulator(3, 2);
        emulator.Feed("\u001b[?7lab中");
        Assert.AreEqual('b', emulator.Screen[0][1].Character);
        Assert.AreEqual(' ', emulator.Screen[0][2].Character, "the wide character does not fit and is not written");
        Assert.AreEqual((0, 2), (emulator.CursorRow, emulator.CursorColumn));
    }

    [TestMethod]
    public void WidePairInvariant_OverwritingHalfOfAPairBlanksThePartner()
    {
        var emulator = new TerminalEmulator(6, 2);
        emulator.Feed("中文");
        emulator.Feed("\u001b[1G" + "x");
        Assert.AreEqual('x', emulator.Screen[0][0].Character);
        Assert.AreEqual(' ', emulator.Screen[0][1].Character, "the orphaned continuation becomes a space");
        Assert.AreEqual('文', emulator.Screen[0][2].Character, "the untouched pair stays whole");
    }

    [TestMethod]
    public void EraseCharacter_BlanksWithoutMovingTheCursor()
    {
        var emulator = new TerminalEmulator(6, 2);
        emulator.Feed("abcdef\u001b[1G\u001b[3X");
        Assert.AreEqual("   def", Text(emulator, 0));
        Assert.AreEqual(0, emulator.CursorColumn);
    }

    [TestMethod]
    public void InsertAndDeleteCharacters_ShiftTheLine()
    {
        var emulator = new TerminalEmulator(6, 2);
        emulator.Feed("abcdef\u001b[1G\u001b[2@");
        Assert.AreEqual("  abcd", Text(emulator, 0));

        emulator.Feed("\u001b[1G\u001b[2P");
        Assert.AreEqual("abcd", Text(emulator, 0));
    }

    [TestMethod]
    public void EraseLineAndDisplay_ModesZeroOneTwo()
    {
        var emulator = new TerminalEmulator(4, 3);
        emulator.Feed("aaaa\r\nbbbb\r\ncccc");
        emulator.Feed("\u001b[2;2H\u001b[0K");
        Assert.AreEqual("b", Text(emulator, 1));

        emulator.Feed("\u001b[2;3H\u001b[1J");
        Assert.AreEqual("", Text(emulator, 0));

        emulator.Feed("\u001b[2J");
        Assert.AreEqual("", Text(emulator, 2));
    }

    [TestMethod]
    public void Scrolling_AddsRowsToTheScrollbackOnlyFromTheFullPrimaryScreen()
    {
        var emulator = new TerminalEmulator(4, 2);
        emulator.Feed("one\r\ntwo\r\nth");
        Assert.AreEqual(1, emulator.Scrollback.Count);
        Assert.AreEqual("one", new string(emulator.Scrollback[0].Cells.Take(3).Select(c => c.Character).ToArray()));

        var region = new TerminalEmulator(4, 3);
        region.Feed("\u001b[1;2r");
        region.Feed("a\r\nb\r\nc\r\nd");
        Assert.AreEqual(0, region.Scrollback.Count, "a region that is not the full screen does not feed the scrollback");

        var alternate = new TerminalEmulator(4, 2);
        alternate.Feed("\u001b[?1049h");
        alternate.Feed("x\r\ny\r\nz");
        alternate.Feed("\u001b[?1049l");
        Assert.AreEqual(0, alternate.Scrollback.Count, "the alternate buffer never feeds the scrollback");
    }

    [TestMethod]
    public void Scrollback_HoldsAtMost5000Rows()
    {
        var emulator = new TerminalEmulator(4, 2);
        for (var i = 0; i < 5100; i++)
        {
            emulator.Feed("line\r\n");
        }
        Assert.AreEqual(5000, emulator.Scrollback.Count);
    }

    [TestMethod]
    public void EraseDisplay3_ClearsTheScrollback()
    {
        var emulator = new TerminalEmulator(4, 2);
        emulator.Feed("a\r\nb\r\nc");
        Assert.IsTrue(emulator.Scrollback.Count > 0);
        emulator.Feed("\u001b[3J");
        Assert.AreEqual(0, emulator.Scrollback.Count);
    }

    [TestMethod]
    public void EraseColour_BlankCellsTakeTheCurrentBackground()
    {
        var emulator = new TerminalEmulator(4, 2);
        emulator.Feed("\u001b[41m\u001b[2K");
        Assert.AreEqual(EmulatorColor.Palette(1), emulator.Screen[0][0].Background);
        Assert.AreEqual(EmulatorColor.Default, emulator.Screen[0][0].Foreground);
    }

    [TestMethod]
    public void Sgr_SetsAttributesAndColoursOnPrintedCells()
    {
        var emulator = new TerminalEmulator(10, 2);
        emulator.Feed("\u001b[1;4;31;48;5;200mA\u001b[0mB");
        var a = emulator.Screen[0][0];
        Assert.AreEqual(SgrAttribute.Bold | SgrAttribute.Underline, a.Attributes);
        Assert.AreEqual(EmulatorColor.Palette(1), a.Foreground);
        Assert.AreEqual(EmulatorColor.Palette(200), a.Background);

        var b = emulator.Screen[0][1];
        Assert.AreEqual(SgrAttribute.None, b.Attributes);
        Assert.AreEqual(EmulatorColor.Default, b.Background);
    }

    [TestMethod]
    public void Sgr_TrueColourAndColonForms()
    {
        var emulator = new TerminalEmulator(10, 2);
        emulator.Feed("\u001b[38:2::10:20:30mA\u001b[38;2;1;2;3mB");
        Assert.AreEqual(EmulatorColor.FromRgb(10, 20, 30), emulator.Screen[0][0].Foreground);
        Assert.AreEqual(EmulatorColor.FromRgb(1, 2, 3), emulator.Screen[0][1].Foreground);
    }

    [TestMethod]
    public void DefaultParameters_CursorMovementsDefaultToOne()
    {
        var emulator = new TerminalEmulator(10, 5);
        emulator.Feed("\u001b[3;3H");
        emulator.Feed("\u001b[A");
        Assert.AreEqual((1, 2), (emulator.CursorRow, emulator.CursorColumn));
        emulator.Feed("\u001b[0C");
        Assert.AreEqual(3, emulator.CursorColumn);
        emulator.Feed("\u001b[H");
        Assert.AreEqual((0, 0), (emulator.CursorRow, emulator.CursorColumn));
        emulator.Feed("\u001b[;5H");
        Assert.AreEqual((0, 4), (emulator.CursorRow, emulator.CursorColumn));
    }

    [TestMethod]
    public void OriginMode_ClampsRowsToTheScrollRegion()
    {
        var emulator = new TerminalEmulator(10, 10);
        emulator.Feed("\u001b[3;6r\u001b[?6h");
        Assert.AreEqual(2, emulator.CursorRow, "setting origin mode homes to the region's top");
        emulator.Feed("\u001b[99A");
        Assert.AreEqual(2, emulator.CursorRow);
        emulator.Feed("\u001b[99B");
        Assert.AreEqual(5, emulator.CursorRow);
        emulator.Feed("\u001b[1;1H");
        Assert.AreEqual(2, emulator.CursorRow, "CUP row 1 is the region's top");
    }

    [TestMethod]
    public void OriginMode_Off_ClampsRowsToTheScreen()
    {
        var emulator = new TerminalEmulator(10, 10);
        emulator.Feed("\u001b[3;6r");
        emulator.Feed("\u001b[99B");
        Assert.AreEqual(9, emulator.CursorRow);
    }

    [TestMethod]
    public void Decstbm_IgnoredWhenTopIsNotAboveBottom()
    {
        var emulator = new TerminalEmulator(10, 10);
        emulator.Feed("\u001b[5;2r");
        Assert.AreEqual(0, emulator.Snapshot().ScrollTop);
        Assert.AreEqual(9, emulator.Snapshot().ScrollBottom);
    }

    [TestMethod]
    public void LineFeedAtRegionBottom_ScrollsTheRegion()
    {
        var emulator = new TerminalEmulator(4, 4);
        emulator.Feed("\u001b[1;3r");
        emulator.Feed("a\r\nb\r\nc\u001b[3;1H\n");
        Assert.AreEqual("b", Text(emulator, 0));
        Assert.AreEqual("c", Text(emulator, 1));
        Assert.AreEqual("", Text(emulator, 2));
        Assert.AreEqual(0, emulator.Scrollback.Count);
    }

    [TestMethod]
    public void ReverseIndexAtRegionTop_ScrollsTheRegionDown()
    {
        var emulator = new TerminalEmulator(4, 3);
        emulator.Feed("a\r\nb\r\nc\u001b[1;1H\u001bM");
        Assert.AreEqual("", Text(emulator, 0));
        Assert.AreEqual("a", Text(emulator, 1));
        Assert.AreEqual("b", Text(emulator, 2));
    }

    [TestMethod]
    public void InsertAndDeleteLines_OnlyWithinTheRegion()
    {
        var emulator = new TerminalEmulator(3, 4);
        emulator.Feed("a\r\nb\r\nc\r\nd");
        emulator.Feed("\u001b[2;1H\u001b[L");
        Assert.AreEqual("a", Text(emulator, 0));
        Assert.AreEqual("", Text(emulator, 1));
        Assert.AreEqual("b", Text(emulator, 2));

        emulator.Feed("\u001b[2;1H\u001b[M");
        Assert.AreEqual("b", Text(emulator, 1));
    }

    [TestMethod]
    public void SaveAndRestoreCursor_RestoreTheColumnAndPen()
    {
        var emulator = new TerminalEmulator(10, 4);
        emulator.Feed("\u001b[2;3H\u001b[1m\u001b7\u001b[0m\u001b[4;9H\u001b8X");
        var cell = emulator.Screen[1][2];
        Assert.AreEqual('X', cell.Character);
        Assert.AreEqual(SgrAttribute.Bold, cell.Attributes);
    }

    [TestMethod]
    public void SaveCursor_KeepsThePendingWrapFlag()
    {
        var emulator = new TerminalEmulator(3, 3);
        emulator.Feed("abc\u001b7\u001b[1;1H\u001b8");
        Assert.IsTrue(emulator.Snapshot().PendingWrap);
    }

    [TestMethod]
    public void CsiSAndU_SaveAndRestore()
    {
        var emulator = new TerminalEmulator(10, 4);
        emulator.Feed("\u001b[2;2H\u001b[s\u001b[4;4H\u001b[uZ");
        Assert.AreEqual('Z', emulator.Screen[1][1].Character);
    }

    [TestMethod]
    public void Charset_DecSpecialGraphics_MapsTheLineCharacters()
    {
        var emulator = new TerminalEmulator(20, 2);
        emulator.Feed("\u001b(0lqk\u001b(Bx");
        Assert.AreEqual("┌─┐x", Text(emulator, 0));
    }

    [TestMethod]
    public void Charset_ShiftOutAndShiftIn_UseG1()
    {
        var emulator = new TerminalEmulator(20, 2);
        emulator.Feed("\u001b)0\u000eq\u000fq");
        Assert.AreEqual("─q", Text(emulator, 0));
    }

    [TestMethod]
    public void Charset_OtherSetsAreIgnored()
    {
        var emulator = new TerminalEmulator(10, 2);
        emulator.Feed("\u001b(Aq");
        Assert.AreEqual("q", Text(emulator, 0));
    }

    [TestMethod]
    public void Surrogates_SplitAcrossFeedCallsPrintAsOneWideCharacter()
    {
        var emulator = new TerminalEmulator(6, 2);
        emulator.Feed("\ud83d");
        Assert.AreEqual('\ud83d', emulator.Snapshot().HeldHighSurrogate);
        emulator.Feed("\ude00x");
        Assert.AreEqual('\ud83d', emulator.Screen[0][0].Character);
        Assert.AreEqual('\ude00', emulator.Screen[0][1].Character);
        Assert.AreEqual('x', emulator.Screen[0][2].Character);
    }

    [TestMethod]
    public void Surrogates_UnpairedHighPrintsAsReplacement()
    {
        var emulator = new TerminalEmulator(6, 2);
        emulator.Feed("\ud83dx");
        Assert.AreEqual(TextWidth.Replacement, emulator.Screen[0][0].Character);
        Assert.AreEqual('x', emulator.Screen[0][1].Character);
    }

    [TestMethod]
    public void DeviceControlString_IsSkippedAndNotPrinted()
    {
        var emulator = new TerminalEmulator(10, 2);
        emulator.Feed("a\u001bPsecret payload\u001b\\b");
        Assert.AreEqual("ab", Text(emulator, 0));
    }

    [TestMethod]
    public void Osc_RunsToBelOrToStringTerminator_AndIsNotPrinted()
    {
        var emulator = new TerminalEmulator(10, 2);
        emulator.Feed("\u001b]0;title\u0007a\u001b]2;t\u001b\\b");
        Assert.AreEqual("ab", Text(emulator, 0));
    }

    [TestMethod]
    public void Osc_LongerThan4096CharactersIsDiscardedToItsTerminator()
    {
        var emulator = new TerminalEmulator(10, 2);
        emulator.Feed("\u001b]0;" + new string('x', 5000) + "\u0007ok");
        Assert.AreEqual("ok", Text(emulator, 0));
    }

    [TestMethod]
    public void Csi_WithMoreThan32Parameters_IsDiscarded()
    {
        var emulator = new TerminalEmulator(10, 2);
        var parameters = string.Join(";", Enumerable.Repeat("1", 40));
        emulator.Feed($"\u001b[{parameters}Cz");
        Assert.AreEqual("z", Text(emulator, 0), "the sequence is dropped; the z after it is ordinary text");
        Assert.AreEqual(1, emulator.CursorColumn, "the discarded CUF did not move the cursor");
    }

    [TestMethod]
    public void Csi_ParameterAbove65535_IsDiscarded()
    {
        var emulator = new TerminalEmulator(10, 2);
        emulator.Feed("\u001b[99999Cz");
        Assert.AreEqual("z", Text(emulator, 0), "the discarded CUF did not move the cursor, so z lands at column 0");
    }

    [TestMethod]
    public void Escape_InsideCsi_AbortsItAndStartsANewSequence()
    {
        var emulator = new TerminalEmulator(10, 3);
        emulator.Feed("\u001b[3\u001b[2;2Hx");
        Assert.AreEqual('x', emulator.Screen[1][1].Character);
    }

    [TestMethod]
    public void CanAndSub_AbortASequenceAndPrintNothing()
    {
        var emulator = new TerminalEmulator(10, 2);
        emulator.Feed("\u001b[3\u0018a\u001b[3\u001ab");
        Assert.AreEqual("ab", Text(emulator, 0));
    }

    [TestMethod]
    public void C1Controls_IndNelAndRi()
    {
        var emulator = new TerminalEmulator(4, 3);
        emulator.Feed("a\u0085b\u0084c");
        Assert.AreEqual("a", Text(emulator, 0));
        Assert.AreEqual("b", Text(emulator, 1), "NEL moves to column 0 of the next row");
        Assert.AreEqual(" c", Text(emulator, 2), "IND keeps the column");
    }

    [TestMethod]
    public void UnknownSequence_OnlyUnknownBytes_LeavesTheSnapshotEqual()
    {
        var emulator = new TerminalEmulator(10, 3);
        emulator.Feed("abc");
        var before = emulator.Snapshot();
        emulator.Feed("\u001b[99z\u001b#8\u001b[?1h\u001b=");
        Assert.AreEqual(before, emulator.Snapshot());
    }

    [TestMethod]
    public void KnownSequence_ChangesTheSnapshot()
    {
        var emulator = new TerminalEmulator(10, 3);
        emulator.Feed("abc");
        var before = emulator.Snapshot();
        emulator.Feed("\u001b[1;1H");
        Assert.AreNotEqual(before, emulator.Snapshot());
    }

    [TestMethod]
    public void Resize_KeepsTheTopLeftAndRepairsAWidePairAtTheEdge()
    {
        var emulator = new TerminalEmulator(6, 3);
        emulator.Feed("abc中d");
        emulator.Resize(4, 2);
        Assert.AreEqual("abc", Text(emulator, 0));
        Assert.AreEqual(2, emulator.Rows);
        Assert.AreEqual(4, emulator.Columns);
        Assert.AreEqual(' ', emulator.Screen[0][3].Character, "a wide pair cut at the edge becomes a space");
    }

    [TestMethod]
    public void Resize_ClampsTheCursorAndResetsTheScrollRegion()
    {
        var emulator = new TerminalEmulator(10, 10);
        emulator.Feed("\u001b[2;9r\u001b[10;10H");
        emulator.Resize(5, 4);
        Assert.AreEqual((3, 4), (emulator.CursorRow, emulator.CursorColumn));
        var snapshot = emulator.Snapshot();
        Assert.AreEqual((0, 3), (snapshot.ScrollTop, snapshot.ScrollBottom));
    }

    [TestMethod]
    public void Resize_LeavesTheScrollbackUnchanged()
    {
        var emulator = new TerminalEmulator(4, 2);
        emulator.Feed("a\r\nb\r\nc");
        var before = emulator.Scrollback.Count;
        emulator.Resize(3, 1);
        Assert.AreEqual(before, emulator.Scrollback.Count);
    }

    [TestMethod]
    public void Snapshot_ComparesByValue()
    {
        var a = new TerminalEmulator(5, 2);
        var b = new TerminalEmulator(5, 2);
        a.Feed("hi");
        b.Feed("hi");
        Assert.AreEqual(a.Snapshot(), b.Snapshot());
        Assert.AreEqual(a.Snapshot().GetHashCode(), b.Snapshot().GetHashCode());
        b.Feed("!");
        Assert.AreNotEqual(a.Snapshot(), b.Snapshot());
    }

    [TestMethod]
    public void ScrollbackRows_CompareByEquals()
    {
        var emulator = new TerminalEmulator(4, 2);
        emulator.Feed("one\r\ntwo\r\n");
        var other = new TerminalEmulator(4, 2);
        other.Feed("one\r\ntwo\r\n");
        Assert.AreEqual(emulator.Scrollback[0], other.Scrollback[0]);
    }

    [TestMethod]
    public void TabStopsAreEvery8Columns_AndStopAtTheLastColumn()
    {
        var emulator = new TerminalEmulator(12, 2);
        emulator.Feed("a\tb");
        Assert.AreEqual('b', emulator.Screen[0][8].Character);
        emulator.Feed("\t\tZ");
        Assert.AreEqual('Z', emulator.Screen[0][11].Character);
    }

    [TestMethod]
    public void TerminalEmulatorSupportsInterleavedFeedAndSnapshot()
    {
        var emulator = new TerminalEmulator(10, 3);
        emulator.Feed("\u001b[?25l");
        Assert.IsFalse(emulator.IsCursorVisible);
        emulator.Feed("\u001b[?25h");
        Assert.IsTrue(emulator.IsCursorVisible);
    }
}
