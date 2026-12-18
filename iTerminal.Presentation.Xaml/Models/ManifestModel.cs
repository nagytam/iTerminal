using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Localization;
using iTerminal.Application.Services.Checksums;
using iTerminal.Presentation.Services.Checksums;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A choice of the algorithm box.</summary>
public sealed record AlgorithmChoice(ChecksumAlgorithm Algorithm)
{
    public override string ToString() => ChecksumService.DisplayName(Algorithm);
}

/// <summary>A row of the list: its status (the colour) and its text, the status word, the path and the detail.</summary>
public sealed record ManifestRow(ManifestStatus Status, string Text)
{
    public override string ToString() => Text;
}

/// <summary>
/// Shift+Alt+F3: a hash manifest (<c>SHA256SUMS</c>) of the marked rows or the whole folder tree, and a check of the folder against one
/// (<see cref="HashManifest"/>). F2 creates it beside the files, never over a manifest that says something else; F3 verifies: every row is
/// OK, changed, missing or unreadable, every file it does not list is extra; the list shows every row, the OK ones too, as the original's does. Both run on a background task, each file read once; Esc stops
/// a running one, and closing the dialog stops it too.
/// </summary>
public sealed class ManifestModel(IFileSystem files, string folder, IReadOnlyList<string> roots, string? manifest) : ObservableModel
{
    private AlgorithmChoice _algorithm = Algorithms.First(choice => choice.Algorithm == ChecksumAlgorithm.Sha256);
    private IReadOnlyList<ManifestRow> _rows = [];
    private ManifestRow? _current;
    private string _status = "F2 creates a manifest, F3 verifies one.";
    private Task<string>? _work;
    private ManifestProgress? _progress;
    private CancellationTokenSource? _cancellation;
    private IReadOnlyList<ManifestRow>? _found;

    public static IReadOnlyList<AlgorithmChoice> Algorithms { get; } = [.. ChecksumService.Algorithms.Select(algorithm => new AlgorithmChoice(algorithm))];

    /// <summary>The folder the manifest is for, as the original's first line shows it: its URL (file:///...).</summary>
    public string FolderLine => $" Folder: {new Url(folder).FullUrl}";

    /// <summary>What the manifest covers: the whole tree, or the marked rows.</summary>
    public string CoversLine => roots.Count == 0 ? " Covers: the whole folder tree" : $" Covers: {roots.Count} marked rows";

    public AlgorithmChoice Algorithm
    {
        get => _algorithm;
        set
        {
            if (value is not null)
            {
                Set(ref _algorithm, value);
            }
        }
    }

    public IReadOnlyList<ManifestRow> Rows
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public ManifestRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public string Status
    {
        get => _status;
        private set
        {
            if (Set(ref _status, value))
            {
                OnPropertyChanged(nameof(StatusLine));
            }
        }
    }

    /// <summary>The status as the dialog's line shows it: one column in, as the original's lines are.</summary>
    public string StatusLine => " " + _status;

    public bool IsBusy => _work is not null;



    /// <summary>F2: hashes the files and writes the manifest; the failures, if any, are listed.</summary>
    public void Create()
    {
        var algorithm = _algorithm.Algorithm;
        Run("Hashing", async (progress, token) =>
        {
            var created = await HashManifest.CreateAsync(Folder, [.. roots.Select(root => (Url)root)], files, algorithm, progress, token);
            if (created.Failures.Count > 0)
            {
                _found = [.. created.Failures.Select(Line)];
                return $"Not written: {created.Failures.Count} files could not be read.";
            }
            var (_, message, _) = HashManifest.Write(Folder, created);
            _found = [];
            return message;
        });
    }

    /// <summary>F3: checks the folder against the manifest: the one under the cursor, or the algorithm's name in the folder.</summary>
    public void Verify()
    {
        var path = manifest ?? Path.Combine(folder, HashManifest.FileName(_algorithm.Algorithm));
        Run("Verifying", async (progress, token) =>
        {
            var verified = await HashManifest.VerifyAsync(path, Folder, files, progress, null, token);
            _found = [.. verified.Items.Select(Line)];
            return string.Format(UiText.Get("Manifest.Summary", "{0}: {1} OK, {2} changed, {3} missing, {4} extra, {5} unreadable."),
                Path.GetFileName(path),
                verified.Count(ManifestStatus.Ok), verified.Count(ManifestStatus.Changed), verified.Count(ManifestStatus.Missing),
                verified.Count(ManifestStatus.Extra), verified.Count(ManifestStatus.Unreadable));
        });
    }

    /// <summary>Esc: stops a running create or verify; false when nothing runs (so Esc closes).</summary>
    public bool Cancel()
    {
        if (_cancellation is null || _work is null)
        {
            return false;
        }
        _cancellation.Cancel();
        return true;
    }

    /// <summary>On the idle passes: the percentage while it runs, then the outcome.</summary>
    public void Tick()
    {
        if (_work is null)
        {
            return;
        }
        if (!_work.IsCompleted)
        {
            if (_progress is { BytesTotal: > 0 } progress)
            {
                Status = $"{progress.FilesDone} of {progress.FilesTotal} files, {progress.BytesDone * 100 / progress.BytesTotal} %";
            }
            return;
        }
        var work = _work;
        _work = null;
        _cancellation = null;
        Rows = _found ?? [];
        Current = _rows.FirstOrDefault();
        Status = work.IsCanceled || work.Exception?.GetBaseException() is OperationCanceledException
            ? "Stopped."
            : work.IsFaulted ? $"Failed: {work.Exception?.GetBaseException().Message}" : work.Result;
    }

    private Url Folder => folder;

    private void Run(string verb, Func<IProgress<ManifestProgress>, CancellationToken, Task<string>> work)
    {
        if (IsBusy)
        {
            return;
        }
        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        var progress = new Progress<ManifestProgress>(value => _progress = value);
        _progress = null;
        _found = null;
        Rows = [];
        Status = verb + "…";
        _work = Task.Run(() => work(progress, token), token);
    }

    /// <summary>A row as the original's list draws it: the status word in a column of eleven, the path, and the detail after a dash.</summary>
    private static ManifestRow Line(ManifestItem item) => new(item.Status,
        $" {Kind(item.Status),-11} {item.Path}{(item.Detail is { Length: > 0 } detail ? " — " + detail : string.Empty)}");

    private static string Kind(ManifestStatus status) => status switch
    {
        ManifestStatus.Ok => UiText.Get("Manifest.Kind.Ok", "OK"),
        ManifestStatus.Changed => UiText.Get("Manifest.Kind.Changed", "changed"),
        ManifestStatus.Missing => UiText.Get("Manifest.Kind.Missing", "missing"),
        ManifestStatus.Extra => UiText.Get("Manifest.Kind.Extra", "extra"),
        _ => UiText.Get("Manifest.Kind.Unreadable", "unreadable"),
    };
}
