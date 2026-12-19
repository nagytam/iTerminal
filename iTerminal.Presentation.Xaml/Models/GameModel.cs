using iConsole.Services;
using iTerminal.Application.Games;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// One game of the Games menu. Arrows move, Enter plays, N starts over (asking while a game is on), U takes a move back, M switches
/// between the computer and a second player. The computer thinks on its own task; a move planned for a position that has since changed
/// is dropped.
/// </summary>
public sealed class GameModel : ObservableModel, IDisposable
{
    private const int PanelWidth = 28;

    private readonly IGame _game;
    private readonly ITimeProvider _time;
    private IReadOnlyList<GameCell[]> _cells = [];
    private IReadOnlyList<string> _panel = [];
    private long _last;
    private bool _asking;
    private bool _stuck;
    private CancellationTokenSource? _cancellation;
    private Task<Action?>? _thinking;

    public GameModel(IGame game, ITimeProvider time)
    {
        _game = game;
        _time = time;
        _last = time.MonotonicMilliseconds;
        Show();
    }

    /// <summary>Beside the board: the game, its opponent, how it stands, the keys and the rules.</summary>
    public IReadOnlyList<string> Panel
    {
        get => _panel;
        private set
        {
            _panel = value;
            OnPropertyChanged(nameof(Panel));
        }
    }

    public IReadOnlyList<GameCell[]> Cells
    {
        get => _cells;
        private set
        {
            _cells = value;
            OnPropertyChanged(nameof(Cells));
        }
    }

    public void Move(int x, int y)
    {
        _asking = false;
        _game.MoveCursor(x, y);
        Show();
    }

    public void Activate()
    {
        _asking = false;
        _stuck = false;
        _game.Activate();
        Show();
    }

    /// <summary>A typed character; false when neither the game nor the page has a use for it.</summary>
    public bool Type(char key)
    {
        if (_asking)
        {
            _asking = false;
            if (char.ToLowerInvariant(key) == 'y')
            {
                StartOver();
            }
            Show();
            if (char.ToLowerInvariant(key) is 'y' or 'n')
            {
                return true;
            }
        }
        if (_game.TryChar(key))
        {
            _stuck = false;
            Show();
            return true;
        }
        switch (char.ToLowerInvariant(key))
        {
            case 'n':
                if (_game.InProgress)
                {
                    // Snake and Tetris keep moving while the question is up, so they stop first.
                    _game.Pause();
                    _asking = true;
                    Show();
                }
                else
                {
                    StartOver();
                }
                return true;
            case 'u' when _game.OffersUndo:
                Cancel();
                _stuck = false;
                _game.Undo();
                Show();
                return true;
            case 'm' when _game.OffersComputerOpponent:
                Cancel();
                _stuck = false;
                _game.VsComputer = !_game.VsComputer;
                Show();
                return true;
            default:
                return false;
        }
    }

    public void Tick()
    {
        var now = _time.MonotonicMilliseconds;
        var passed = TimeSpan.FromMilliseconds(Math.Min(now - _last, 1000));
        _last = now;
        var changed = _game.Tick(passed);
        if (_thinking is { IsCompleted: true } done)
        {
            _thinking = null;
            if (done.IsCompletedSuccessfully && done.Result is { } move)
            {
                move();
            }
            else
            {
                _stuck = true;
            }
            changed = true;
        }
        if (_thinking is null && !_stuck && _game.IsComputerTurn)
        {
            if (_game.PlanComputerMove() is { } plan)
            {
                _cancellation?.Dispose();
                _cancellation = new CancellationTokenSource();
                var token = _cancellation.Token;
                _thinking = Task.Run(() => plan(token), token);
                changed = true;
            }
        }
        if (changed)
        {
            Show();
        }
    }

    public void Dispose()
    {
        _game.Pause();
        Cancel();
    }

    private void StartOver()
    {
        Cancel();
        _stuck = false;
        _game.NewGame();
        Show();
    }

    private void Cancel()
    {
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        _cancellation = null;
        _thinking = null;
    }

    private void Show()
    {
        Cells = _game.Render();
        var mode = _game.ModeLabel ?? (!_game.OffersComputerOpponent ? "one player" : _game.VsComputer ? "against the computer" : "two players");
        List<string> panel = [_game.Name, mode, string.Empty];
        if (_asking)
        {
            panel.AddRange(["A game is on.", "Start a new one? (y/n)"]);
        }
        else
        {
            panel.AddRange(Wrap(_game.Status + (_thinking is null ? string.Empty : " The computer is thinking…")));
        }
        panel.AddRange([string.Empty, "Arrows move   Enter play", "N new  U undo  M opponent", "Esc close"]);
        panel.AddRange(_game.ExtraKeys.SelectMany(key => Wrap($"{key.Key}: {key.Description}")));
        panel.Add(string.Empty);
        panel.AddRange(Wrap(_game.Rules));
        Panel = panel;
    }

    private static IEnumerable<string> Wrap(string text)
    {
        var line = string.Empty;
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length > 0 && line.Length + 1 + word.Length > PanelWidth)
            {
                yield return line;
                line = string.Empty;
            }
            line = line.Length == 0 ? word : $"{line} {word}";
        }
        if (line.Length > 0)
        {
            yield return line;
        }
    }
}
