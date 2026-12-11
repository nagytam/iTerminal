using iConsole.Data;
using iConsole.Inputs;
using iConsole.Services;
using System.Diagnostics;
using iConsole.Diagnostics;

namespace iConsole.Jobs;

/// <summary>
/// Drains <see cref="ITerminalInputSource"/> queues (mouse + keyboard) and dispatches to the modal control tree.
/// </summary>
public class TerminalInputConsumerJob(
    ITerminalInputSource inputSource,
    IBeepService beepService,
    IToolTipService? toolTipService = null,
    MainLoopWatchDog? watchDog = null,
    IUserActivityService? userActivityService = null
) : Job
{
    private readonly ITerminalInputSource _inputSource = inputSource;
    private readonly IToolTipService? _toolTipService = toolTipService;
    private readonly MainLoopWatchDog? _watchDog = watchDog;
    private readonly IUserActivityService? _userActivityService = userActivityService;
    public override JobPriority Priority => JobPriority.Input;

    protected override async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await _inputSource.InputAvailableSignal.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            while (_inputSource.MouseQueue.TryDequeue(out var mouseEvent)
                && mouseEvent is not null)
            {
                await DispatchAsync("mouse", () => HandleMouseEventAsync(mouseEvent));
            }

            while (_inputSource.KeyQueue.TryDequeue(out var keyEvent)
                && keyEvent is not null)
            {
                await DispatchAsync("key", () => HandleKeyEventAsync(keyEvent));
            }
        }
    }

    /// <summary>
    /// Runs one event's handler, containing anything it throws. This loop is the only thing reading
    /// the keyboard: an exception let out of it ends the job (<see cref="Job.ExecuteAsync"/> swallows
    /// it), and from then on every key is ignored — an app that still draws but no longer responds.
    /// Commands already contain their own exceptions; this covers a control's handler, which does not.
    /// </summary>
    private async Task DispatchAsync(string label, Func<Task<bool>> handle)
    {
        // Timed for the watchdog: a handler past its budget is reported while it is still running.
        using var pass = _watchDog?.Watch(label);
        try
        {
            await handle();
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Input handler failed: {exception}");
        }
    }

    public async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        // Hover panels follow every pointer event, clicks included, so they stay open while the user clicks inside them.
        _toolTipService?.NoteLastPosition(mouseEvent.Position);

        // Tooltips follow the pointer; anything that is not a hover (a click, a drag, a wheel turn) hides them.
        if (mouseEvent.IsHover)
        {
            _toolTipService?.ReportPointer(mouseEvent.Position);
        }
        else
        {
            _toolTipService?.Dismiss();
            _userActivityService?.NoteActivity();
        }

        var modalControl = Desktop?.GetModalChildControl();
        if (modalControl is null)
        {
            return false;
        }

        return await modalControl.HandleMouseEventAsync(mouseEvent);
    }

    public async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        // The Windows input publishes a key-up for the keys without a character (the arrows). Controls act on a press, so a
        // release must not reach them: an arrow would otherwise move twice, once on the press and once on the release.
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return false;
        }

        _toolTipService?.Dismiss();
        _userActivityService?.NoteActivity();

        var modalControl = Desktop?.GetModalChildControl();
        if (modalControl is null)
        {
            return false;
        }

        var isHandled = await modalControl.HandleKeyEventAsync(keyEvent);
        if (!isHandled)
        {
            Debug.WriteLine($"Unhandled key: {keyEvent.ConsoleKey}");
            beepService.Beep();
        }

        // Traced on both input paths, so the diagnostic does not depend on which driver is active.
        Helper.KeyTraceHelper.Trace(keyEvent, isHandled);
        return isHandled;
    }
}
