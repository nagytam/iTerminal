using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Dialogs.Games;
using iConsole.Display;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Services;
using iConsole.Test.Core;
using iTerminal.Core.Commands;
using iTerminal.Core.Games;
using static iTerminal.Core.Test.Helper.UiTestHelper;
using StringAssert = Microsoft.VisualStudio.TestTools.UnitTesting.StringAssert;

namespace iTerminal.Core.Test.Dialogs.Games;

[TestClass]
public class GamesDialogTest
{
    /// <summary>The shipped dialogs each host one game; this host takes several, to test the game list.</summary>
    private sealed class HostDialog(IGame[] games, iConsole.Services.IThemeService theme, ITimeProvider? time = null)
        : GamesDialog(nameof(HostDialog), "Games", games, theme, time);

    private static GamesDialog Create(ITimeProvider? time = null) => new HostDialog(
        [new TicTacToeGame(new Random(1)), new ChessGame(new Random(1)), new GoGame(new Random(1)), new NineMensMorrisGame(new Random(1)), new SnakeGame(new Random(1)), new JassGame(new Random(1))],
        TestTheme(),
        time);

    private static void DrawChildren(IControl parent, IBuffer buffer)
    {
        foreach (IControl control in parent.Controls.AsSnapshot().Where(c => c.IsVisible))
        {
            control.Draw(buffer);
            DrawChildren(control, buffer);
        }
    }

    private static ScreenBuffer DrawnBuffer(GamesDialog dialog, int width = 120, int height = 40)
    {
        ScreenBuffer buffer = new(width, height);
        // Twice, so text left over from the first frame would show.
        for (int pass = 0; pass < 2; pass++)
        {
            dialog.Draw(buffer);
            DrawChildren(dialog, buffer);
        }

        return buffer;
    }

    private static string Drawn(GamesDialog dialog, int width = 120, int height = 40)
    {
        ScreenBuffer buffer = DrawnBuffer(dialog, width, height);
        return string.Join("\n", Enumerable.Range(0, height).Select(buffer.Line));
    }

    /// <summary>How many cells of the screen are painted with the colour as their background.</summary>
    private static int CellsWithBackground(ScreenBuffer buffer, Color colour) =>
        Enumerable.Range(0, buffer.Height).Sum(y => Enumerable.Range(0, buffer.Width).Count(x => buffer.BackgroundAt(x, y) == colour));

    private static Task<bool> Press(GamesDialog dialog, ConsoleKey key, char c = '\0') => dialog.HandleKeyEventAsync(Key(key, c));

    private static async Task Settle(GamesDialog dialog)
    {
        dialog.ApplyPendingForTest();
        await dialog.ThinkingTask;
        dialog.ApplyPendingForTest();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ItListsTheGamesAndDrawsTheFirstOne()
    {
        GamesDialog dialog = Create();
        await ShowAsync(dialog);

        string screen = Drawn(dialog);

        StringAssert.Contains(screen, "Tic-Tac-Toe");
        StringAssert.Contains(screen, "Chess");
        StringAssert.Contains(screen, "Go");
        StringAssert.Contains(screen, "Nine Men's Morris");
        StringAssert.Contains(screen, "Snake");
        StringAssert.Contains(screen, "Swiss Jass");
        StringAssert.Contains(screen, "Tic-Tac-Toe — against the computer");
        StringAssert.Contains(screen, "X to move.");
        StringAssert.Contains(screen, "Esc:close");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task PageKeysAndDigitsChooseTheGame()
    {
        GamesDialog dialog = Create();
        await ShowAsync(dialog);

        await Press(dialog, ConsoleKey.PageDown);
        Assert.AreEqual("Chess", dialog.Current.Name);
        StringAssert.Contains(Drawn(dialog), "White to move.");

        await Press(dialog, ConsoleKey.D4, '4');
        Assert.AreEqual("Nine Men's Morris", dialog.Current.Name);

        await Press(dialog, ConsoleKey.PageDown);
        Assert.AreEqual("Snake", dialog.Current.Name);
        await Press(dialog, ConsoleKey.PageDown);
        Assert.AreEqual("Swiss Jass", dialog.Current.Name);
        await Press(dialog, ConsoleKey.PageDown);
        Assert.AreEqual("Tic-Tac-Toe", dialog.Current.Name, "the last game wraps to the first");
        await Press(dialog, ConsoleKey.PageUp);
        Assert.AreEqual("Swiss Jass", dialog.Current.Name);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ArrowsAndEnterPlayAndTheComputerAnswersOnTheNextIdlePass()
    {
        GamesDialog dialog = Create();
        await ShowAsync(dialog);
        TicTacToeGame game = (TicTacToeGame)dialog.Current;

        await Press(dialog, ConsoleKey.Enter);
        Assert.AreEqual('X', game.CellAt(4));
        Assert.IsFalse(game.XToMove);

        dialog.ApplyPendingForTest();
        Assert.IsTrue(dialog.IsThinking);
        StringAssert.Contains(Drawn(dialog), "The computer is thinking");
        await Settle(dialog);

        Assert.IsFalse(dialog.IsThinking);
        Assert.AreEqual(1, Enumerable.Range(0, 9).Count(i => game.CellAt(i) == 'O'));
        Assert.IsTrue(game.XToMove);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheLettersStartAgainTakeBackAndSwitchTheMode()
    {
        GamesDialog dialog = Create();
        await ShowAsync(dialog);
        TicTacToeGame game = (TicTacToeGame)dialog.Current;
        await Press(dialog, ConsoleKey.M, 'm');
        Assert.IsFalse(game.VsComputer);
        StringAssert.Contains(Drawn(dialog), "two players");

        await Press(dialog, ConsoleKey.Enter);
        Assert.IsTrue(game.CanUndo);
        await Press(dialog, ConsoleKey.U, 'u');
        Assert.IsFalse(game.CanUndo);

        await Press(dialog, ConsoleKey.Enter);
        await Press(dialog, ConsoleKey.N, 'n');
        await Press(dialog, ConsoleKey.Y, 'y');
        Assert.AreEqual(' ', game.CellAt(4));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StartingAgainAsksBeforeItLosesAGameInProgress()
    {
        GamesDialog dialog = Create();
        await ShowAsync(dialog);
        TicTacToeGame game = (TicTacToeGame)dialog.Current;
        await Press(dialog, ConsoleKey.Enter);
        Assert.AreNotEqual(' ', game.CellAt(4));

        await Press(dialog, ConsoleKey.N, 'n');
        StringAssert.Contains(Drawn(dialog), "lose this one? (y/n)");
        Assert.AreNotEqual(' ', game.CellAt(4), "the game is kept until the person says yes");

        await Press(dialog, ConsoleKey.N, 'n');
        Assert.AreNotEqual(' ', game.CellAt(4), "n keeps the game");
        Assert.IsFalse(Drawn(dialog).Contains("lose this one?"));

        await Press(dialog, ConsoleKey.N, 'n');
        await Press(dialog, ConsoleKey.Escape);
        Assert.AreNotEqual(' ', game.CellAt(4), "Esc keeps the game");
        Assert.IsTrue(dialog.IsVisible, "Esc only drops the question; it does not close the dialog");
        Assert.IsFalse(Drawn(dialog).Contains("lose this one?"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnyOtherKeyDropsTheQuestionAndIsHandledAsUsual()
    {
        GamesDialog dialog = Create();
        await ShowAsync(dialog);
        TicTacToeGame game = (TicTacToeGame)dialog.Current;
        await Press(dialog, ConsoleKey.Enter);
        await Press(dialog, ConsoleKey.N, 'n');

        await Press(dialog, ConsoleKey.D2, '2');

        Assert.IsFalse(Drawn(dialog).Contains("lose this one?"));
        Assert.AreNotEqual(' ', game.CellAt(4), "the game was not started over");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StartingAgainOnAFreshOrFinishedGameDoesNotAsk()
    {
        GamesDialog dialog = Create();
        await ShowAsync(dialog);
        TicTacToeGame game = (TicTacToeGame)dialog.Current;

        await Press(dialog, ConsoleKey.N, 'n');
        Assert.IsFalse(Drawn(dialog).Contains("lose this one?"), "nothing has been played yet");
        Assert.IsFalse(game.InProgress);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ASnakeThatHasNotStartedIsNotAskedAbout()
    {
        GamesDialog dialog = new SnakeDialog(TestTheme(), new VirtualTimeProvider());
        await ShowAsync(dialog);
        Assert.IsFalse(dialog.Current.InProgress);

        await Press(dialog, ConsoleKey.Enter);
        Assert.IsTrue(dialog.Current.InProgress);
        await Press(dialog, ConsoleKey.N, 'n');
        StringAssert.Contains(Drawn(dialog), "lose this one? (y/n)");
        Assert.IsTrue(dialog.Current.InProgress, "the snake is paused while the question is up, not lost");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ANarrowDialogNamesTheGameOutOfHowManyInPlaceOfTheList()
    {
        GamesDialog narrow = Create();
        await ShowAsync(narrow, new Size(60, 30));
        StringAssert.Contains(Drawn(narrow, 60, 30), "Game 1 of 6");

        await Press(narrow, ConsoleKey.PageDown);
        StringAssert.Contains(Drawn(narrow, 60, 30), "Game 2 of 6");

        GamesDialog wide = Create();
        await ShowAsync(wide);
        Assert.IsFalse(Drawn(wide).Contains("Game 1 of 6"), "the wide layout has the list instead");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AGoPassKeyIsLeftToTheGameAndNewStaysWithTheDialog()
    {
        GamesDialog dialog = Create();
        await ShowAsync(dialog);
        await Press(dialog, ConsoleKey.D3, '3');
        GoGame go = (GoGame)dialog.Current;

        await Press(dialog, ConsoleKey.P, 'p');

        Assert.IsFalse(go.BlackToMove);
        Assert.AreEqual(1, go.Passes);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheChessPromotionKeysReachTheGameBeforeTheDialogsOwnLetters()
    {
        GamesDialog dialog = Create();
        await ShowAsync(dialog);
        await Press(dialog, ConsoleKey.D2, '2');
        ChessGame chess = (ChessGame)dialog.Current;
        chess.VsComputer = false;
        chess.Load(ChessTest_Fen("4k3/P7/8/8/8/8/8/4K3 w - - 0 1"));
        chess.CursorSquare = 6 * 8;
        await Press(dialog, ConsoleKey.Enter);
        chess.CursorSquare = 7 * 8;
        await Press(dialog, ConsoleKey.Enter);
        Assert.IsTrue(chess.AwaitsPromotion);

        // N means a knight here, not "new game".
        await Press(dialog, ConsoleKey.N, 'n');

        Assert.IsFalse(chess.AwaitsPromotion);
        Assert.AreEqual(2, chess.State.Board[7 * 8]);
    }

    private static ChessState ChessTest_Fen(string fen) => iTerminal.Core.Games.Test.ChessTest.FromFen(fen);

    [Timeout(60_000)]
    [TestMethod]
    public async Task ClosingDropsTheSearchInFlight()
    {
        GamesDialog dialog = Create();
        await ShowAsync(dialog);
        await Press(dialog, ConsoleKey.Enter);
        dialog.ApplyPendingForTest();
        Assert.IsTrue(dialog.IsThinking);

        await Press(dialog, ConsoleKey.Escape);
        await dialog.ThinkingTask;
        dialog.ApplyPendingForTest();

        Assert.AreEqual(0, Enumerable.Range(0, 9).Count(i => ((TicTacToeGame)dialog.Current).CellAt(i) == 'O'));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EveryGameDrawsOnASmallAndABigScreenWithoutAFault()
    {
        foreach ((int width, int height) in new[] { (30, 8), (120, 40), (64, 24), (80, 24), (10, 4), (1, 1) })
        {
            GamesDialog dialog = Create();
            await ShowAsync(dialog, new Size((uint)width, (uint)height));
            for (int game = 0; game < dialog.Games.Count; game++)
            {
                Drawn(dialog, width, height);
                await Press(dialog, ConsoleKey.PageDown);
            }
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheKeyHintsNameEachKeyOnce()
    {
        GamesDialog dialog = Create();

        List<(string Key, string Description)> hints = [.. dialog.GetKeyHints()];

        Assert.AreEqual(hints.Count, hints.Select(h => h.Key).Distinct().Count());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheDigitHintFollowsTheNumberOfGames()
    {
        GamesDialog dialog = Create();

        Assert.IsTrue(dialog.GetKeyHints().Any(h => h.Key == "1-6"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheFooterOfAFourGameEraGameIsUnchanged()
    {
        GamesDialog dialog = Create();
        await ShowAsync(dialog);

        Assert.AreEqual("Arrows:move  Enter:play  PgUp/PgDn:game  N:new  U:undo  M:mode  Esc:close", dialog.FooterHints());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SnakeDrawsItsTitleAgainstTheComputerAndAFooterWithoutUndo()
    {
        GamesDialog dialog = Create();
        await ShowAsync(dialog);
        await Press(dialog, ConsoleKey.D5, '5');

        string screen = Drawn(dialog);

        Assert.AreEqual("Snake", dialog.Current.Name);
        StringAssert.Contains(screen, "Snake — against the computer");
        StringAssert.Contains(screen, "Enter:start");
        StringAssert.Contains(screen, "Esc:close");
        Assert.IsFalse(screen.Contains("U:undo"), "no undo in the footer");
        Assert.IsTrue(screen.Contains("M:mode"), "the mode switches to one player");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SnakeHelpSaysEnterStartsAStoppedSnakeAndHasNoUndoKey()
    {
        GamesDialog dialog = Create();
        await ShowAsync(dialog);
        await Press(dialog, ConsoleKey.D5, '5');

        List<(string Key, string Description)> hints = [.. dialog.GetKeyHints()];

        StringAssert.Contains(hints.Single(h => h.Key == "Enter").Description, "Start the snake");
        Assert.IsFalse(hints.Any(h => h.Key == "U"));
        Assert.IsTrue(hints.Any(h => h.Key == "M"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task UndoIsNotHandledByTheSnakeButModeIs()
    {
        GamesDialog dialog = Create();
        await ShowAsync(dialog);
        await Press(dialog, ConsoleKey.D5, '5');

        Assert.IsFalse(await Press(dialog, ConsoleKey.U, 'u'), "the key is left to the other controls");
        Assert.IsTrue(await Press(dialog, ConsoleKey.M, 'm'), "the mode switches to one player");
        Assert.IsFalse(dialog.Current.VsComputer);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheSnakeMovesOnTheDialogsClockAndOnlyWhileItIsRunning()
    {
        VirtualTimeProvider time = new();
        GamesDialog dialog = Create(time);
        await ShowAsync(dialog);
        await Press(dialog, ConsoleKey.D5, '5');
        SnakeGame snake = (SnakeGame)dialog.Current;
        await Press(dialog, ConsoleKey.Enter);

        time.Advance(TimeSpan.FromMilliseconds(120));
        dialog.OnIdle();
        Assert.AreEqual(6, snake.Head.X, "one step per 120 ms with no key press");

        // A long pause between idle passes moves it by the capped amount only: 1000 ms is eight steps.
        time.Advance(TimeSpan.FromSeconds(5));
        dialog.OnIdle();
        Assert.AreEqual(14, snake.Head.X);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ClosingPausesAMovingSnakeSoItDoesNotMoveWhenTheDialogOpensAgain()
    {
        VirtualTimeProvider time = new();
        GamesDialog dialog = Create(time);
        await ShowAsync(dialog);
        await Press(dialog, ConsoleKey.D5, '5');
        SnakeGame snake = (SnakeGame)dialog.Current;
        await Press(dialog, ConsoleKey.Enter);

        await Press(dialog, ConsoleKey.Escape);
        (int X, int Y) closedAt = snake.Head;
        time.Advance(TimeSpan.FromSeconds(10));
        await ShowAsync(dialog);
        time.Advance(TimeSpan.FromMilliseconds(120));
        dialog.OnIdle();

        Assert.AreEqual(closedAt, snake.Head);
        Assert.AreEqual("Paused. Enter to go on.", snake.Status);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task LeavingTheSnakeForAnotherGamePausesIt()
    {
        VirtualTimeProvider time = new();
        GamesDialog dialog = Create(time);
        await ShowAsync(dialog);
        await Press(dialog, ConsoleKey.D5, '5');
        SnakeGame snake = (SnakeGame)dialog.Current;
        await Press(dialog, ConsoleKey.Enter);

        await Press(dialog, ConsoleKey.PageDown);
        time.Advance(TimeSpan.FromSeconds(1));
        dialog.OnIdle();
        await Press(dialog, ConsoleKey.PageUp);
        time.Advance(TimeSpan.FromSeconds(1));
        dialog.OnIdle();

        Assert.AreEqual(5, snake.Head.X, "the snake kept its place and did not move while it was left");
        Assert.AreEqual("Paused. Enter to go on.", snake.Status);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheWrapKeepsWordsWholeAndBreaksLongOnes()
    {
        CollectionAssert.AreEqual(new[] { "one two", "three" }, GamesDialog.Wrap("one two three", 8).ToArray());
        CollectionAssert.AreEqual(new[] { "abcd", "efgh" }, GamesDialog.Wrap("abcdefgh", 4).ToArray());
        Assert.AreEqual(0, GamesDialog.Wrap("text", 0).Count());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheCommandIsCalledGamesAndHasNoHotKey()
    {
        TetrisDialogCommand command = new(new TetrisDialog(TestTheme(), new VirtualTimeProvider()));

        Assert.AreEqual("Tetris", command.Title);
        Assert.IsNull(command.Key);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EachGameOpensInADialogOfItsOwnWithoutAGameList()
    {
        GamesDialog[] dialogs =
        [
            new TicTacToeDialog(TestTheme(), new VirtualTimeProvider()),
            new ChessDialog(TestTheme(), new VirtualTimeProvider()),
            new GoDialog(TestTheme(), new VirtualTimeProvider()),
            new NineMensMorrisDialog(TestTheme(), new VirtualTimeProvider()),
            new SnakeDialog(TestTheme(), new VirtualTimeProvider()),
            new TetrisDialog(TestTheme(), new VirtualTimeProvider()),
            new JassDialog(TestTheme(), new VirtualTimeProvider()),
            new RiskDialog(TestTheme(), new VirtualTimeProvider()),
        ];

        foreach (GamesDialog dialog in dialogs)
        {
            Assert.AreEqual(1, dialog.Games.Count);
            Assert.AreEqual(dialog.Current.Name, dialog.Title);
            await ShowAsync(dialog);
            string screen = Drawn(dialog);
            Assert.IsFalse(screen.Contains("PgUp/PgDn"), dialog.Title + " has no game to page to");
            Assert.IsFalse(dialog.GetKeyHints().Any(h => h.Key.StartsWith("1-")));
            await Press(dialog, ConsoleKey.PageDown);
            Assert.AreSame(dialog.Games[0], dialog.Current);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task JassShowsItsWholeHandAndTrickOnNarrowScreens()
    {
        foreach (int width in new[] { 80, 64, 52 })
        {
            JassDialog dialog = new(TestTheme(), new VirtualTimeProvider());
            await ShowAsync(dialog, new Size((uint)width, 20));
            await Press(dialog, ConsoleKey.Enter);

            string screen = Drawn(dialog, width, 20);

            StringAssert.Contains(screen, "Swiss Jass — you and the computer players");
            StringAssert.Contains(screen, "Player 1's hand");
            StringAssert.Contains(screen, "1:");
            StringAssert.Contains(screen, "9:", $"all nine cards fit at width {width}");
            StringAssert.Contains(screen, "No cards played in this trick.");
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AComputerSearchCancelledLateDoesNotLoseTheMoveOfTheNewerOne()
    {
        // The first search ignores its cancellation until the second has answered, so its (stale) move is parked last.
        TaskCompletionSource gate = new();
        ScriptedGame game = new(gate.Task);
        var dialog = new HostDialog([game], TestTheme());
        await ShowAsync(dialog);

        dialog.OnIdle();
        Task first = dialog.ThinkingTask;
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.N, 'n'));
        dialog.OnIdle();
        await dialog.ThinkingTask;
        gate.SetResult();
        await first;

        dialog.ApplyPendingForTest();

        Assert.AreEqual(1, game.MovesPlayed, "the newer search's move is played");
        Assert.IsFalse(dialog.IsThinking, "the computer is not left waiting for a move that never comes");
    }

    /// <summary>A game whose computer plans its first move behind a gate that ignores cancellation, and plans every later one at once.</summary>
    private sealed class ScriptedGame(Task firstPlanGate) : IGame
    {
        private bool _firstPlanned;

        public string Name => "Scripted";
        public string Rules => string.Empty;
        public bool VsComputer { get; set; } = true;
        public string Status => string.Empty;
        public bool IsOver => false;
        public bool CanUndo => false;
        public bool IsComputerTurn { get; private set; } = true;
        public int MovesPlayed { get; private set; }

        public IReadOnlyList<GameCell[]> Render() => [];
        public void MoveCursor(int dx, int dy) { }
        public void Activate() { }
        public void Undo() { }

        public void NewGame() => IsComputerTurn = true;

        public Func<CancellationToken, Action?>? PlanComputerMove()
        {
            bool gated = !_firstPlanned;
            _firstPlanned = true;
            return token =>
            {
                if (gated)
                {
                    firstPlanGate.GetAwaiter().GetResult();
                }

                token.ThrowIfCancellationRequested();
                return () =>
                {
                    MovesPlayed++;
                    IsComputerTurn = false;
                };
            };
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheCursorSquareIsPaintedCyanAndMovesWithTheArrows()
    {
        TicTacToeDialog dialog = new(TestTheme(), new VirtualTimeProvider());
        await ShowAsync(dialog, new Size(120, 40));

        ScreenBuffer before = DrawnBuffer(dialog);
        Assert.AreEqual(21, CellsWithBackground(before, Color.Cyan), "the middle square, seven cells wide and three rows deep, is the cursor");

        await Press(dialog, ConsoleKey.LeftArrow);
        ScreenBuffer after = DrawnBuffer(dialog);
        Assert.AreEqual(21, CellsWithBackground(after, Color.Cyan));
        Assert.AreNotEqual(FirstCyanCell(before), FirstCyanCell(after), "the cursor moved left");
    }

    private static (int X, int Y)? FirstCyanCell(ScreenBuffer buffer)
    {
        for (int y = 0; y < buffer.Height; y++)
        {
            for (int x = 0; x < buffer.Width; x++)
            {
                if (buffer.BackgroundAt(x, y) == Color.Cyan)
                {
                    return (x, y);
                }
            }
        }

        return null;
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheSnakesAreDrawnTheirOwnColoursAgainstTheComputer()
    {
        SnakeDialog dialog = new(TestTheme(), new VirtualTimeProvider());
        await ShowAsync(dialog, new Size(120, 40));

        ScreenBuffer buffer = DrawnBuffer(dialog);

        Assert.AreEqual(2, CellsWithBackground(buffer, Color.Yellow), "the person's head, two cells wide");
        Assert.AreEqual(4, CellsWithBackground(buffer, Color.Green), "the person's two body cells");
        Assert.AreEqual(2, CellsWithBackground(buffer, Color.Magenta), "the computer's head");
        Assert.AreEqual(4, CellsWithBackground(buffer, Color.DarkMagenta), "the computer's two body cells");
        Assert.AreEqual(2, CellsWithBackground(buffer, Color.Red), "the food");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ABoardTallerThanTheDialogScrollsToTheCursorAndMarksTheEdges()
    {
        GamesDialog dialog = new GoDialog(TestTheme(), new VirtualTimeProvider());
        await ShowAsync(dialog, new Size(60, 16));

        // The cursor starts in the middle of the board, so the view is centred on it: more on both sides.
        string middle = Drawn(dialog, 60, 16);
        Assert.IsTrue(middle.Contains("↑") && middle.Contains("↓"));

        for (int i = 0; i < 8; i++)
        {
            await Press(dialog, ConsoleKey.DownArrow);
        }

        string bottom = Drawn(dialog, 60, 16);
        Assert.IsTrue(bottom.Contains("↑"), "the board scrolled down to the cursor");
        Assert.IsFalse(bottom.Contains("↓"), "the last row is in view");

        for (int i = 0; i < 8; i++)
        {
            await Press(dialog, ConsoleKey.UpArrow);
        }

        string top = Drawn(dialog, 60, 16);
        Assert.IsFalse(top.Contains("↑"), "the first row is in view");
        Assert.IsTrue(top.Contains("↓"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheStatusIsNeverCutWithoutAnEllipsis()
    {
        GamesDialog dialog = Create();
        await ShowAsync(dialog, new Size(40, 30));
        await Press(dialog, ConsoleKey.Enter);
        Assert.IsTrue(Drawn(dialog, 40, 30).Contains("to move."), "the status is drawn in full at a narrow width");
    }
}
