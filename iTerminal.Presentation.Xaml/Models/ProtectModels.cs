using iConsole.Data;
using iConsole.Localization;
using iTerminal.Application.Services.Encryption;
using iTerminal.Application.Services.Properties;
using iTerminal.Application.Services.YubiKey;
using iTerminal.Application.Services.Wipe;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>Where the encryption dialog is.</summary>
public enum EncryptionStage
{
    Typing,
    Working,
    AskingOriginals,
    DeletingOriginals,
    Over,
}

/// <summary>
/// Ctrl+Shift+E: encrypts the marked files (or the one under the cursor) to separate <c>.enc</c> files with a passphrase, or decrypts
/// <c>.enc</c> files back (<see cref="IFileEncryptionService"/>). The mode follows the files: all <c>.enc</c> decrypts, otherwise encrypts.
/// The passphrase is not held here: it lives in the dialog's masked boxes and is handed straight to the run. Nothing is overwritten, and
/// the originals are deleted only after a separate y/n. The texts, phases and checks are those of <c>EncryptionDialog</c>.
/// </summary>
public sealed class EncryptionModel(IFileEncryptionService service, IReadOnlyList<string> paths, bool canRecycle, IYubiKeyService? yubiKey = null) : ObservableModel
{
    /// <summary>The factors the Factor box offers: the passphrase alone, or the passphrase and the YubiKey's answer (slot 2).</summary>
    public static IReadOnlyList<string> Factors { get; } = ["Passphrase only", "Passphrase and YubiKey"];

    private string _factor = Factors[0];

    private EncryptionStage _stage = EncryptionStage.Typing;
    private string _status = string.Empty;
    private string _error = string.Empty;
    private string _deleteSummary = string.Empty;
    private Task<EncryptionResult>? _work;
    private Task? _deleting;
    private int _originals;
    private EncryptionResult? _result;
    private EncryptionProgress? _progress;
    private CancellationTokenSource? _cancellation;

    public IReadOnlyList<string> Paths => paths;

    private EncryptionMode _mode = paths.All(path => path.EndsWith(FileEncryptionService.Extension, StringComparison.OrdinalIgnoreCase))
        ? EncryptionMode.Decrypt
        : EncryptionMode.Encrypt;

    /// <summary>The modes the Mode box offers.</summary>
    public static IReadOnlyList<EncryptionMode> Modes { get; } = [EncryptionMode.Encrypt, EncryptionMode.Decrypt];

    /// <summary>
    /// Encrypt or decrypt. It starts as the files suggest (files that are all .enc decrypt), and the Mode box changes it until the run starts.
    /// </summary>
    public EncryptionMode Mode
    {
        get => _mode;
        set
        {
            if (_stage == EncryptionStage.Typing && Set(ref _mode, value))
            {
                OnPropertyChanged(nameof(IsEncrypting));
                OnPropertyChanged(nameof(IsConfirmEnabled));
                OnPropertyChanged(nameof(FirstNote));
                OnPropertyChanged(nameof(SecondNote));
            }
        }
    }

    public bool IsEncrypting => Mode == EncryptionMode.Encrypt;

    /// <summary>The mode and passphrase boxes take input only until the run starts.</summary>
    public bool IsTyping => _stage == EncryptionStage.Typing;

    /// <summary>The confirmation box is there for every mode, and takes input only when encrypting before the run.</summary>
    public bool IsConfirmEnabled => IsTyping && IsEncrypting;

    /// <summary>The source line: the names of the files, separated by commas.</summary>
    public string Source => UiText.Get("Label.Source", "Source") + ": " + string.Join(", ", paths.Select(path =>
        Path.GetFileName(path.TrimEnd('/', '\\')) is { Length: > 0 } name ? name : path));

    /// <summary>The two lines under the passphrase: where the output goes, and (when encrypting) what a lost passphrase costs.</summary>
    public string FirstNote => IsEncrypting
        ? UiText.Get("Encryption.HintEncrypt", "Writes name.enc beside each file; the passphrase is never stored.")
        : UiText.Get("Encryption.HintDecrypt", "Writes the original beside each .enc file; nothing is overwritten.");

    public string SecondNote => !IsEncrypting
        ? string.Empty
        : UseYubiKey
            ? UiText.Get("Encryption.HintLoseYubiKey", "Lose the passphrase or the YubiKey and the data cannot be recovered.")
            : UiText.Get("Encryption.HintLose", "Lose the passphrase and the data cannot be recovered.");

    /// <summary>The second factor: the passphrase alone, or the passphrase with the selected YubiKey. Set it before the run starts.</summary>
    public string Factor
    {
        get => _factor;
        set
        {
            if (_stage == EncryptionStage.Typing && Set(ref _factor, value))
            {
                OnPropertyChanged(nameof(UseYubiKey));
                OnPropertyChanged(nameof(SecondNote));
            }
        }
    }

    /// <summary>Whether each file asks the YubiKey for its answer, the second factor.</summary>
    public bool UseYubiKey => _factor == Factors[1];

    public EncryptionStage Stage
    {
        get => _stage;
        private set
        {
            if (Set(ref _stage, value))
            {
                OnPropertyChanged(nameof(IsTyping));
                OnPropertyChanged(nameof(IsConfirmEnabled));
            }
        }
    }

    /// <summary>The status line: the progress of a run, the question about the originals, or how the run ended.</summary>
    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    /// <summary>The line under the status: why a run did not start, or the first file that failed.</summary>
    public string Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    /// <summary>The key hints of the phase the dialog is in.</summary>
    public IEnumerable<(string Key, string Description)> Hints()
    {
        switch (_stage)
        {
            case EncryptionStage.Typing:
                yield return ("Enter", UiText.Get("DialogHint.EncryptionRun", "Encrypt or decrypt with the passphrase"));
                yield return ("Tab", UiText.Get("DialogHint.EncryptionNextField", "Next field"));
                break;
            case EncryptionStage.Working:
                yield return ("Esc", UiText.Get("DialogHint.EncryptionStop", "Stop; files already done stay done"));
                break;
            case EncryptionStage.AskingOriginals:
                yield return ("y", UiText.Get("DialogHint.EncryptionDeleteOriginals", "Delete the originals"));
                yield return ("n", UiText.Get("DialogHint.EncryptionKeepOriginals", "Keep the originals"));
                break;
            case EncryptionStage.Over:
                yield return ("Esc", UiText.Get("Common.Close", "Close"));
                break;
        }
    }

    /// <summary>Starts the run, or says why not; the passphrase goes straight to the service.</summary>
    public bool Start(string passphrase, string confirmation)
    {
        if (_stage != EncryptionStage.Typing)
        {
            return false;
        }
        if (paths.Count == 0)
        {
            Error = UiText.Get("Encryption.Nothing", "Nothing to process: mark files first.");
            return false;
        }
        if (passphrase.Length == 0)
        {
            Error = UiText.Get("Encryption.EmptyPassphrase", "Type a passphrase.");
            return false;
        }
        if (IsEncrypting && passphrase != confirmation)
        {
            Error = UiText.Get("Encryption.Mismatch", "The passphrases do not match.");
            return false;
        }
        YubiKeyChallengeResponder? responder = null;
        if (UseYubiKey)
        {
            if (yubiKey is null)
            {
                Error = UiText.Get("Encryption.NoYubiKey", "YubiKey support is not available in this build.");
                return false;
            }

            responder = yubiKey.ChallengeResponseAsync;
        }

        Error = string.Empty;
        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        var progress = new Progress<EncryptionProgress>(value => _progress = value);
        Stage = EncryptionStage.Working;
        Status = WorkingText();
        _work = Task.Run(() => service.ProcessAsync(paths, Mode, passphrase, progress, token, responder));
        return true;
    }

    public void Cancel() => _cancellation?.Cancel();

    /// <summary>On the idle passes: the byte count while it runs, then the outcome.</summary>
    public void Tick()
    {
        if (_deleting is { IsCompleted: true } deleting)
        {
            _deleting = null;
            if (deleting.IsFaulted)
            {
                _deleteSummary = string.Format(UiText.Get("Encryption.DeleteFailed", "{0} original(s) deleted; {1} failed: {2}"),
                    0, _originals, deleting.Exception?.GetBaseException().Message);
            }
            else
            {
                _deleteSummary = string.Format(UiText.Get("Encryption.Deleted", "{0} original(s) deleted."), _originals);
            }
            Stage = EncryptionStage.Over;
            Status = FinishedText();
            return;
        }
        if (_work is null)
        {
            return;
        }
        if (!_work.IsCompleted)
        {
            Status = WorkingText();
            return;
        }
        var work = _work;
        _work = null;
        _result = work.IsFaulted
            ? new EncryptionResult([new EncryptionItem(paths.FirstOrDefault() ?? string.Empty, null, work.Exception?.GetBaseException().Message ?? string.Empty)], Cancelled: false)
            : work.Result;
        if (_result.Succeeded > 0 && !_result.Cancelled)
        {
            Stage = EncryptionStage.AskingOriginals;
            Status = string.Format(UiText.Get(canRecycle ? "Encryption.AskDelete" : "Encryption.AskDeleteWipe",
                canRecycle
                    ? "Delete the {0} original file(s)? They go to the recycle bin.  y/n"
                    : "Delete the {0} original file(s)? No recycle bin: overwritten and removed for good.  y/n"), _result.Succeeded);
            return;
        }
        Stage = EncryptionStage.Over;
        Status = FinishedText();
        if (_result.Failed > 0)
        {
            var first = _result.Items.First(item => !item.Succeeded);
            Error = _result.Items.Count == 1 ? first.Error ?? string.Empty : $"{Path.GetFileName(first.Source)}: {first.Error}";
        }
    }

    /// <summary>The answer to "delete the originals": the sources that were written out, to delete, when it was yes.</summary>
    public IReadOnlyList<string>? Answer(bool yes)
    {
        if (_stage != EncryptionStage.AskingOriginals || _result is null)
        {
            return null;
        }
        if (!yes)
        {
            _deleteSummary = UiText.Get("Encryption.Kept", "The originals were kept.");
            Stage = EncryptionStage.Over;
            Status = FinishedText();
            return null;
        }
        Stage = EncryptionStage.DeletingOriginals;
        Status = UiText.Get("Encryption.Deleting", "Deleting the originals…");
        var sources = _result.Items.Where(item => item.Succeeded).Select(item => item.Source).ToList();
        _originals = sources.Count;
        return sources;
    }

    /// <summary>The deletion the dialog started for <see cref="Answer"/>.</summary>
    public void Deleting(Task task) => _deleting = task;

    private string WorkingText()
    {
        var progress = _progress;
        var percent = progress is { BytesTotal: > 0 } p ? Math.Min(100, p.BytesDone * 100 / p.BytesTotal) : 0;
        var file = progress is null ? string.Empty : Path.GetFileName(progress.CurrentFile);
        return string.Format(UiText.Get("Encryption.Working", "Working… {0}%  {1}"), percent, file);
    }

    private string FinishedText()
    {
        var result = _result;
        var text = result is null
            ? string.Empty
            : result.Cancelled
                ? string.Format(UiText.Get("Encryption.Stopped", "Stopped: {0} file(s) done."), result.Succeeded)
                : string.Format(UiText.Get("Encryption.Done", "Done: {0} file(s), {1} failed."), result.Succeeded, result.Failed);
        return _deleteSummary.Length > 0 ? text + "  " + _deleteSummary : text;
    }
}

/// <summary>A choice of the wipe pattern box.</summary>
public sealed record WipeChoice(WipePattern Pattern)
{
    public override string ToString() => Pattern switch
    {
        WipePattern.Random => "1 pass of random bytes",
        WipePattern.ThreePass => "3 passes (zeros, ones, random)",
        _ => "7 passes",
    };
}

/// <summary>
/// Ctrl+Shift+F8: overwrites the marked files and folders (or the one under the cursor) and deletes them, so they cannot be read back out of
/// the free space (<see cref="ISecureWipeService"/>). It cannot be undone, so Enter asks twice: the first arms it and says what is about to be
/// destroyed, the second runs it, and a change withdraws. The wipe runs in the background; closing the dialog stops it.
/// </summary>
public sealed class WipeModel(ISecureWipeService service, IReadOnlyList<string> paths) : ObservableModel
{
    private WipeChoice _pattern = Patterns[0];
    private bool _armed;
    // The byte count of the arming message is measured on a worker, never on the key handler; it lands in Tick().
    private Task<long>? _measuring;
    private string _status = "Enter:continue";
    private Task<WipeResult>? _work;
    private WipeProgress? _progress;
    private CancellationTokenSource? _cancellation;

    public static IReadOnlyList<WipeChoice> Patterns { get; } = [.. Enum.GetValues<WipePattern>().Select(pattern => new WipeChoice(pattern))];

    /// <summary>The heading: the one name, or how many items.</summary>
    public string Heading => "Wipe " + (paths.Count == 1 ? Path.GetFileName(paths[0]) : $"{paths.Count} items");

    /// <summary>The block under the method: the limits, or while armed the warning.</summary>
    public IReadOnlyList<string> Body => _armed && !IsRunning && !IsOver
        ? ["This destroys the data for good. Press Enter again to wipe,", "any other key to go back.", string.Empty, string.Empty]
        : Limits;

    /// <summary>The pass keys hint under the method.</summary>
    public static string PassKeys => "        1: one pass   3: three   7: seven   (or ↑↓)";

    /// <summary>What a wipe does and what it cannot reach, in the lines shown.</summary>
    public static IReadOnlyList<string> Limits { get; } =
    [
        "The contents are overwritten and the names removed.",
        "This cannot be undone.",
        "It cannot reach copies that snapshots, backups,",
        "copy-on-write file systems or SSDs keep.",
    ];

    /// <summary>
    /// The footer in the dialog's border: only the keys that work in the current phase.
    /// </summary>
    public string Footer => IsOver ? " Enter:close "
        : IsRunning ? " Esc:stop (wiped files stay wiped) "
        : _armed ? " Enter:wipe for good  any other key:go back "
        : " Enter:arm  1/3/7 or ↑↓:passes  Esc:close ";

    public WipeChoice Pattern
    {
        get => _pattern;
        set
        {
            if (value is not null && Set(ref _pattern, value))
            {
                OnPropertyChanged(nameof(MethodLine));
                Disarm();
            }
        }
    }

    /// <summary>The method's line: the name, changed by the pass keys.</summary>
    public string MethodLine => "Method  " + _pattern;

    /// <summary>True while the method can be chosen: before the first Enter arms the wipe, and not while it runs.</summary>
    public bool IsChoosing => !_armed && !IsRunning && !IsOver;

    /// <summary>The pass keys (1, 3, 7) and the arrows pick a method, only while choosing.</summary>
    public void Choose(WipePattern pattern)
    {
        if (IsChoosing)
        {
            Pattern = Patterns.First(choice => choice.Pattern == pattern);
        }
    }

    /// <summary>The arrows step through the methods in their order, only while choosing.</summary>
    public void Step(int delta)
    {
        if (!IsChoosing)
        {
            return;
        }
        var index = Patterns.ToList().FindIndex(choice => choice.Pattern == _pattern.Pattern);
        Pattern = Patterns[Math.Clamp(index + delta, 0, Patterns.Count - 1)];
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsRunning => _work is not null;

    public bool IsOver { get; private set; }


    /// <summary>Enter: arms it the first time, runs it the second.</summary>
    public void Confirm()
    {
        if (IsRunning || IsOver)
        {
            return;
        }
        if (!_armed)
        {
            _armed = true;
            var measurePattern = _pattern.Pattern;
            _measuring = Task.Run(() => service.Measure(paths, measurePattern));
            Status = "Counting the files…";
            OnPropertyChanged(nameof(Body));
            return;
        }
        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        var progress = new Progress<WipeProgress>(value => _progress = value);
        var pattern = _pattern.Pattern;
        Status = "Wiping…";
        _work = Task.Run(() => service.WipeAsync(paths, pattern, progress, token));
    }

    public void Disarm()
    {
        if (_armed && !IsRunning && !IsOver)
        {
            _armed = false;
            _measuring = null;
            Status = "Withdrawn. Enter arms the wipe again.";
            OnPropertyChanged(nameof(Body));
        }
    }

    public void Cancel() => _cancellation?.Cancel();

    /// <summary>On the idle passes: the byte count, then the outcome; true once, when the wipe has just ended.</summary>
    public bool Tick()
    {
        if (_work is null && _measuring is { IsCompleted: true } measuring)
        {
            _measuring = null;
            if (_armed)
            {
                var bytes = measuring.IsCompletedSuccessfully ? measuring.Result : 0;
                Status = string.Format("{0} written in total, over every pass.", FilePropertiesService.FormatSize(bytes));
            }
            return false;
        }
        if (_work is null)
        {
            return false;
        }
        if (!_work.IsCompleted)
        {
            if (_progress is { } progress)
            {
                Status = $"Wiping {Path.GetFileName(progress.CurrentFile)}: {progress.BytesDone:N0} of {progress.BytesTotal:N0} bytes";
            }
            return false;
        }
        var work = _work;
        _work = null;
        IsOver = true;
        if (work.IsFaulted)
        {
            Status = $"Failed: {work.Exception?.GetBaseException().Message}";
            return true;
        }
        var result = work.Result;
        Status = $"Wiped {result.Files} files and {result.Folders} folders ({result.Bytes:N0} bytes)."
            + (result.Cancelled ? " Stopped: the rest is untouched." : string.Empty)
            + (result.Failures.Count > 0 ? " " + string.Join("; ", result.Failures) : string.Empty);
        return true;
    }
}
