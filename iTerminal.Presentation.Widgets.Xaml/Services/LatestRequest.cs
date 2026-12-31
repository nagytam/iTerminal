namespace iTerminal.Presentation.Widgets.Xaml.Services;

/// <summary>
/// One background request at a time, of which only the newest may land, as every widget runs its downloads. <see cref="Start"/> cancels
/// the request still running and starts the next on a background task; its outcome is parked, and <see cref="TryTake"/>, called from
/// the dialog's idle pass, hands it over on the UI thread. A late outcome of a replaced or cancelled request is dropped by its generation,
/// so a "Cancelled." of the old request never overwrites the answer of the new one.
/// </summary>
public sealed class LatestRequest<TOutcome>
    where TOutcome : class
{
    private readonly Lock _gate = new();
    private CancellationTokenSource? _cancellation;
    private TOutcome? _pending;
    private int _generation;
    private volatile bool _busy;

    /// <summary>True from <see cref="Start"/> until the newest request's outcome is parked, or it is cancelled: what a spinner shows.</summary>
    public bool IsBusy => _busy;

    /// <summary>The request last started; a test awaits it instead of polling.</summary>
    public Task Task { get; private set; } = System.Threading.Tasks.Task.CompletedTask;

    /// <summary>
    /// Starts <paramref name="work"/> on a background task in place of the one running. A cancellation becomes <paramref name="cancelled"/>,
    /// any other failure <paramref name="failed"/>.
    /// </summary>
    public void Start(Func<CancellationToken, Task<TOutcome>> work, Func<Exception, TOutcome> failed, Func<TOutcome> cancelled)
    {
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        int generation;
        lock (_gate)
        {
            generation = ++_generation;
            _pending = null;
            _busy = true;
        }
        Task = System.Threading.Tasks.Task.Run(async () =>
        {
            TOutcome outcome;
            try
            {
                outcome = await work(token);
            }
            catch (OperationCanceledException)
            {
                outcome = cancelled();
            }
            catch (Exception exception)
            {
                outcome = failed(exception);
            }
            lock (_gate)
            {
                if (generation == _generation)
                {
                    _pending = outcome;
                    _busy = false;
                }
            }
        }, CancellationToken.None);
    }

    /// <summary>The parked outcome of the newest request, once; false when there is none.</summary>
    public bool TryTake(out TOutcome outcome)
    {
        lock (_gate)
        {
            outcome = _pending!;
            _pending = null;
            return outcome is not null;
        }
    }

    /// <summary>On close: cancels the request running, and drops whatever it still reports.</summary>
    public void Cancel()
    {
        _cancellation?.Cancel();
        lock (_gate)
        {
            _generation++;
            _pending = null;
            _busy = false;
        }
    }
}
