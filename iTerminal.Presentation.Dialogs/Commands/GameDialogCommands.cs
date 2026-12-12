using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iConsole.Localization;
using iTerminal.Presentation.Dialogs.Games;

namespace iTerminal.Presentation.Commands;

[CommandKind(DialogCommandKind.TicTacToeDialog)]
public class TicTacToeDialogCommand(TicTacToeDialog dialog) : ShowDialogCommand<TicTacToeDialog>(dialog)
{
    public override string Title => "Tic-Tac-Toe";
    public override string Description => "Play Tic-Tac-Toe against the computer or a friend.";

    // No hot key: every Ctrl+Shift+F-key is taken. Open it from Tools or the command palette.
    public override Key? Key { get; init; } = null;
}

[CommandKind(DialogCommandKind.ChessDialog)]
public class ChessDialogCommand(ChessDialog dialog) : ShowDialogCommand<ChessDialog>(dialog)
{
    public override string Title => "Chess";
    public override string Description => "Play Chess against the computer or a friend.";

    // No hot key: every Ctrl+Shift+F-key is taken. Open it from Tools or the command palette.
    public override Key? Key { get; init; } = null;
}

[CommandKind(DialogCommandKind.GoDialog)]
public class GoDialogCommand(GoDialog dialog) : ShowDialogCommand<GoDialog>(dialog)
{
    public override string Title => "Go";
    public override string Description => "Play Go (9x9, 13x13 or 19x19) against the computer or a friend.";

    // No hot key: every Ctrl+Shift+F-key is taken. Open it from Tools or the command palette.
    public override Key? Key { get; init; } = null;
}

[CommandKind(DialogCommandKind.NineMensMorrisDialog)]
public class NineMensMorrisDialogCommand(NineMensMorrisDialog dialog) : ShowDialogCommand<NineMensMorrisDialog>(dialog)
{
    public override string Title => "Nine Men's Morris";
    public override string Description => "Play Nine Men's Morris against the computer or a friend.";

    // No hot key: every Ctrl+Shift+F-key is taken. Open it from Tools or the command palette.
    public override Key? Key { get; init; } = null;
}

[CommandKind(DialogCommandKind.SnakeDialog)]
public class SnakeDialogCommand(SnakeDialog dialog) : ShowDialogCommand<SnakeDialog>(dialog)
{
    public override string Title => "Snake";
    public override string Description => "Play Snake: steer the snake to the food without hitting a wall or yourself.";

    // No hot key: every Ctrl+Shift+F-key is taken. Open it from Tools or the command palette.
    public override Key? Key { get; init; } = null;
}

[CommandKind(DialogCommandKind.TetrisDialog)]
public class TetrisDialogCommand(TetrisDialog dialog) : ShowDialogCommand<TetrisDialog>(dialog)
{
    public override string Title => "Tetris";
    public override string Description => "Play Tetris: stack the falling pieces into full rows.";

    // No hot key: every Ctrl+Shift+F-key is taken. Open it from Tools or the command palette.
    public override Key? Key { get; init; } = null;
}

[CommandKind(DialogCommandKind.JassDialog)]
public class JassDialogCommand(JassDialog dialog) : ShowDialogCommand<JassDialog>(dialog)
{
    public override string Title => "Swiss Jass";
    public override string Description => UiText.Get(
        "Games.Jass.CommandDescription",
        "Play four-player partnership Jass (Schieber) at one keyboard.");
    public override Key? Key { get; init; } = null;
}

[CommandKind(DialogCommandKind.RiskDialog)]
public class RiskDialogCommand(RiskDialog dialog) : ShowDialogCommand<RiskDialog>(dialog)
{
    public override string Title => "Risk";
    public override string Description => "Play Risk: take territories from the computer or a friend, one turn at a time.";

    // No hot key: every Ctrl+Shift+F-key is taken. Open it from Tools or the command palette.
    public override Key? Key { get; init; } = null;
}
