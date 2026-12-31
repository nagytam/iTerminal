using iConsole.Services;
using iTerminal.Application.Games;
using iTerminal.Presentation.Xaml.Models;
using Moq;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class GameModelTest
{
    private static GameModel Model(IGame game) => new(game, Mock.Of<ITimeProvider>());

    private static string Text(GameModel model) => string.Join(' ', model.Panel);

    [TestMethod]
    public void NewAsksWhileAGameIsOnAndKeepingItTakesTheQuestionDown()
    {
        TicTacToeGame game = new() { VsComputer = false };
        using GameModel model = Model(game);
        model.Activate();

        Assert.IsTrue(model.Type('n'));
        Assert.IsTrue(model.IsAsking);
        StringAssert.Contains(Text(model), "(y/n)");

        model.KeepGame();

        Assert.IsFalse(model.IsAsking);
        Assert.IsTrue(game.CanUndo);
    }

    [TestMethod]
    public void OnlyTheKeysTheGameAnswersToAreOffered()
    {
        using GameModel snake = Model(new SnakeGame());
        using GameModel chess = Model(new ChessGame());

        Assert.IsFalse(snake.KeyHints.Any(hint => hint.Key == "U"));
        StringAssert.Contains(Text(snake), "Enter:start");
        Assert.IsFalse(Text(snake).Contains("U:undo"));
        Assert.IsTrue(chess.KeyHints.Any(hint => hint.Key == "U"));
        StringAssert.Contains(Text(chess), "U:undo");
    }

    [TestMethod]
    public void ANewWindowShowsTheGameAsItWasLeft()
    {
        TicTacToeGame game = new() { VsComputer = false };
        using (GameModel first = Model(game))
        {
            first.Activate();
        }

        using GameModel second = Model(game);

        StringAssert.Contains(Text(second), "O to move.");
    }
}
