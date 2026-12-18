using iConsole.Data;
using iTerminal.Application.Services.Encryption;
using iTerminal.Application.Services.Properties;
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
/// the originals are deleted only after a separate y/n.
/// </summary>
public sealed class EncryptionModel(IFileEncryptionService service, IReadOnlyList<string> paths) : ObservableModel
{
    /// <summary>The shortest passphrase accepted for encrypting.</summary>
    public const int MinimumLength = 8;

    private EncryptionStage _stage = EncryptionStage.Typing;
    private string _status = string.Empty;
    private Task<EncryptionResult>? _work;
    private Task? _deleting;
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
                OnPropertyChanged(nameof(FirstNote));
                OnPropertyChanged(nameof(SecondNote));
            }
        }
    }

    public bool IsEncrypting => Mode == EncryptionMode.Encrypt;

    /// <summary>The source line, as the original shows it: the one file's name, or how many files there are.</summary>
    public string Source => "Source: " + (paths.Count == 1 ? Path.GetFileName(paths[0]) : $"{paths.Count} files");

    /// <summary>The two lines under the passphrase: where the output goes, and (when encrypting) what a lost passphrase costs.</summary>
    public string FirstNote => IsEncrypting
        ? "Writes name.enc beside each file; the passphrase is never stored."
        : "Writes the original beside each .enc file; nothing is overwritten.";

    public string SecondNote => IsEncrypting ? "Lose the passphrase and the data cannot be recovered." : string.Empty;

    /// <summary>The key hints, in the key bar as the original shows them.</summary>
    public static readonly (string Key, string Description)[] KeyHints =
    [
        ("Enter", "Run"), ("Tab", "Next"), ("Esc", "Close (stops a run)"),
    ];

    public EncryptionStage Stage
    {
        get => _stage;
        private set => Set(ref _stage, value);
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }


    /// <summary>Starts the run, or says why not; the passphrase goes straight to the service.</summary>
    public bool Start(string passphrase, string confirmation)
    {
        if (_stage != EncryptionStage.Typing)
        {
            return false;
        }
        if (passphrase.Length == 0)
        {
            Status = "Type the passphrase.";
            return false;
        }
        if (IsEncrypting && passphrase.Length < MinimumLength)
        {
            Status = $"The passphrase is too short: at least {MinimumLength} characters.";
            return false;
        }
        if (IsEncrypting && passphrase != confirmation)
        {
            Status = "The two passphrases differ.";
            return false;
        }
        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        var progress = new Progress<EncryptionProgress>(value => _progress = value);
        Stage = EncryptionStage.Working;
        Status = IsEncrypting ? "Encrypting…" : "Decrypting…";
        _work = Task.Run(() => service.ProcessAsync(paths, Mode, passphrase, progress, token));
        return true;
    }

    public void Cancel() => _cancellation?.Cancel();

    /// <summary>On the idle passes: the byte count while it runs, then the outcome.</summary>
    public void Tick()
    {
        if (_deleting is { IsCompleted: true } deleting)
        {
            _deleting = null;
            Stage = EncryptionStage.Over;
            Status = deleting.IsFaulted ? $"Could not delete the originals: {deleting.Exception?.GetBaseException().Message}" : "The originals are deleted.";
            return;
        }
        if (_work is null)
        {
            return;
        }
        if (!_work.IsCompleted)
        {
            if (_progress is { } progress)
            {
                Status = $"{(IsEncrypting ? "Encrypting" : "Decrypting")} {Path.GetFileName(progress.CurrentFile)}: {progress.BytesDone:N0} of {progress.BytesTotal:N0} bytes";
            }
            return;
        }
        var work = _work;
        _work = null;
        if (work.IsFaulted)
        {
            Stage = EncryptionStage.Over;
            Status = $"Failed: {work.Exception?.GetBaseException().Message}";
            return;
        }
        _result = work.Result;
        var failures = _result.Items.Where(item => !item.Succeeded).Select(item => $"{Path.GetFileName(item.Source)}: {item.Error}").ToList();
        var done = $"{(IsEncrypting ? "Encrypted" : "Decrypted")} {_result.Succeeded} of {_result.Items.Count}." + (_result.Cancelled ? " Stopped." : string.Empty)
            + (failures.Count > 0 ? " " + string.Join("; ", failures) : string.Empty);
        if (_result.Succeeded > 0 && !_result.Cancelled)
        {
            Stage = EncryptionStage.AskingOriginals;
            Status = done + " Delete the originals? (y/n)";
        }
        else
        {
            Stage = EncryptionStage.Over;
            Status = done;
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
            Stage = EncryptionStage.Over;
            Status = "The originals are kept.";
            return null;
        }
        Stage = EncryptionStage.DeletingOriginals;
        Status = "Deleting the originals…";
        return [.. _result.Items.Where(item => item.Succeeded).Select(item => item.Source)];
    }

    /// <summary>The deletion the dialog started for <see cref="Answer"/>.</summary>
    public void Deleting(Task task) => _deleting = task;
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

    /// <summary>The heading, as the original's: the one name, or how many items.</summary>
    public string Heading => "Wipe " + (paths.Count == 1 ? Path.GetFileName(paths[0]) : $"{paths.Count} items");

    /// <summary>The block under the method: the limits, or while armed the warning, as the original shows them.</summary>
    public IReadOnlyList<string> Body => _armed && !IsRunning && !IsOver
        ? ["This destroys the data for good. Press Enter again to wipe,", "any other key to go back.", string.Empty, string.Empty]
        : Limits;

    /// <summary>The pass keys hint under the method, as the original shows it.</summary>
    public static string PassKeys => "        1: one pass   3: three   7: seven   (or ↑↓)";

    /// <summary>What a wipe does and what it cannot reach, in the lines the original gives them.</summary>
    public static IReadOnlyList<string> Limits { get; } =
    [
        "The contents are overwritten and the names removed.",
        "This cannot be undone.",
        "It cannot reach copies that snapshots, backups,",
        "copy-on-write file systems or SSDs keep.",
    ];

    /// <summary>
    /// The footer in the dialog's border, as the original draws it: only the keys that work in the current phase.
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

    /// <summary>The method's line, as the original shows it: the name, changed by the pass keys.</summary>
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
