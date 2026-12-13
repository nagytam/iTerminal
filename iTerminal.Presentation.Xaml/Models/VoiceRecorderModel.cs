using System.Diagnostics;
using iTerminal.Application.Services.Voice;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Records from the microphone into a WAV file, with a transcription if wanted. Enter starts and stops, Esc discards a recording or
/// cancels the transcription, T switches the transcription. The recorder is only called from background tasks.
/// </summary>
public sealed class VoiceRecorderModel : ObservableModel, IDisposable
{
    public const string Footer = "Enter start/stop  T transcription  Esc discard/close";

    private enum State
    {
        Idle,
        Starting,
        Recording,
        Working,
    }

    private readonly IVoiceRecorderService _recorder;
    private readonly Stopwatch _elapsed = new();
    private State _state;
    private bool _transcribe = true;
    private bool _closed;
    private string _status = "Press Enter to record.";
    private string _result = string.Empty;
    private Task? _start;
    private Task<VoiceRecording?>? _stop;
    private CancellationTokenSource? _cancellation;

    public VoiceRecorderModel(IVoiceRecorderService recorder) => _recorder = recorder;

    public string Options => $"AI transcription: {(_transcribe ? "on" : "off")}{(_transcribe && !_recorder.IsModelInstalled ? " (the model is downloaded first)" : string.Empty)}";

    public string Status { get => _status; private set => Set(ref _status, value); }

    /// <summary>The file and the transcript of the last recording.</summary>
    public string Result { get => _result; private set => Set(ref _result, value); }

    public bool IsBusy => _state != State.Idle;

    public void ToggleTranscription()
    {
        if (_state is State.Idle or State.Recording)
        {
            _transcribe = !_transcribe;
            OnPropertyChanged(nameof(Options));
        }
    }

    public void Enter()
    {
        if (_state == State.Idle)
        {
            _state = State.Starting;
            Status = "Opening the microphone…";
            Result = string.Empty;
            _start = Task.Run(_recorder.Start);
        }
        else if (_state == State.Recording)
        {
            _state = State.Working;
            _elapsed.Stop();
            Status = _transcribe ? "Saving and transcribing…" : "Saving…";
            _cancellation = new CancellationTokenSource();
            var (transcribe, token) = (_transcribe, _cancellation.Token);
            _stop = Task.Run(() => _recorder.StopAsync(transcribe, token));
        }
    }

    /// <summary>Esc while busy: drops the recording, or cancels the work on it.</summary>
    public void Discard()
    {
        if (_state == State.Recording)
        {
            _state = State.Idle;
            _elapsed.Stop();
            Status = "Discarded.";
            _ = Task.Run(_recorder.Discard);
        }
        else if (_state == State.Working)
        {
            _cancellation?.Cancel();
        }
    }

    public void Tick()
    {
        if (_start is { IsCompleted: true } started)
        {
            _start = null;
            if (started.IsFaulted)
            {
                _state = State.Idle;
                Status = started.Exception!.GetBaseException().Message;
            }
            else
            {
                _state = State.Recording;
                _elapsed.Restart();
            }
        }
        if (_state == State.Recording)
        {
            Status = $"Recording {_elapsed.Elapsed:mm\\:ss}. Enter stops and saves.";
        }
        if (_stop is { IsCompleted: true } stopped)
        {
            _stop = null;
            _state = State.Idle;
            _cancellation?.Dispose();
            _cancellation = null;
            if (stopped.IsCanceled)
            {
                Status = "Cancelled.";
            }
            else if (stopped.IsFaulted)
            {
                Status = stopped.Exception!.GetBaseException().Message;
            }
            else if (stopped.Result is { } recording)
            {
                Status = recording.Problem ?? $"Saved, {recording.Duration:mm\\:ss}.";
                Result = recording.Transcript is { Length: > 0 } text ? $"{recording.WavPath}\n{text}" : recording.WavPath;
            }
            else
            {
                Status = "Nothing was recorded.";
            }
        }
    }

    public void Dispose()
    {
        if (_closed)
        {
            return;
        }
        _closed = true;
        _cancellation?.Cancel();
        // A recording nobody will stop is dropped, also when the microphone is still opening.
        if (_start is { } start)
        {
            _ = start.ContinueWith(_ => _recorder.Discard(), TaskScheduler.Default);
        }
        else if (_state == State.Recording)
        {
            _ = Task.Run(_recorder.Discard);
        }
    }
}
