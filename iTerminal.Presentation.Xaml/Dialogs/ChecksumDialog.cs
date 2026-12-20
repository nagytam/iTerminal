using iConsole.Localization;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Xaml;
using iConsole.Layouts;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Presentation.Controls;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Checksums;
using iTerminal.Application.Services.FileAssociations;
using iTerminal.Application.Services.Properties;
using iTerminal.Application.Services.Reputation;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Shift+F12: the file's checksums, the comparison with a written or typed one, its publisher signatures and, on request, what the
/// reputation service says about its hash. Its layout is in <c>ChecksumDialog.xaml</c>.
/// </summary>
public sealed partial class ChecksumDialog : XamlDialog
{
    private const int CaptionWidth = 10;

    private const int SignatureRows = 4;

    private readonly IChecksumService _checksumService;
    private readonly IHashReputationService _reputationService;
    private readonly IPasswordManager _passwords;
    private readonly IFileLauncher _launcher;
    private CancellationTokenSource? _lookupCancellation;
    private int _lookupGeneration;
    private volatile ReputationResult? _reputation;
    private volatile string? _reputationNote;
    private bool _reputationFailed;
    private readonly IPublisherSignatureService? _publisherSignatures;
    private CancellationTokenSource? _cancellation;
    private long _bytesRead;
    private string _lastCompare = string.Empty;
    private Dictionary<int, ChecksumAlgorithm> _hashRows = [];
    private string _saveStatus = string.Empty;
    private bool _saveFailed;

    public ChecksumDialog(IThemeService themeService, IServiceProvider services, IChecksumService checksumService, IHashReputationService reputationService,
        IPasswordManager passwords, IFileLauncher launcher, IPublisherSignatureService? publisherSignatures)
        : base(iConsole.Localization.UiText.Get("Menu.Checksums", "Checksums"), themeService)
    {
        _checksumService = checksumService;
        _reputationService = reputationService;
        _passwords = passwords;
        _launcher = launcher;
        _publisherSignatures = publisherSignatures;
        InitializeComponent(services);
        CompareBox.Label = UiText.Get("Field.Compare", "Compare");
        CompareBox.Placeholder = UiText.Get("Field.PasteExpectedHash", "paste the expected hash");
    }

    /// <summary>Run when the dialog closes.</summary>
    public Action? Dismissed { get; set; }

    protected override IControl? InitialFocus => CompareBox;

    protected override Size? PreferredSize
    {
        get
        {
            if (Parent is null)
            {
                return null;
            }
            var width = Math.Clamp((int)Parent.ViewSize.Width - 4, 50, 80);
            var infoHeight = InfoHeight(Math.Max(16, width - 4 - CaptionWidth));
            return new Size(width, Math.Min(infoHeight + 10, Math.Max(17, (int)Parent.ViewSize.Height - 2)));
        }
    }


    public Task LookupTask { get; private set; } = Task.CompletedTask;

    public string Reputation => ReputationLines.Text;

    public Url? Url { get; private set; }

    public ChecksumResult? Result { get; private set; }

    public string? Error { get; private set; }

    public ExpectedChecksum? Written { get; private set; }

    public IReadOnlyList<PublisherVerification>? Signatures { get; private set; }

    public Task ComputeTask { get; private set; } = Task.CompletedTask;

    public string Compare
    {
        get => CompareBox.Text ?? string.Empty;
        set => CompareBox.Text = value ?? string.Empty;
    }

    public string Verdict => VerdictLines.Text;

    public string Details => Info.Text;

    private IFileSystem? _fileSystem;

    public void Load(Url url, IFileSystem? fileSystem)
    {
        Url = url;
        _fileSystem = fileSystem;
        Result = null;
        Error = null;
        Written = null;
        CancelLookup();
        _reputation = null;
        _reputationNote = null;
        Signatures = null;
        Compare = string.Empty;
        _lastCompare = string.Empty;
        _saveStatus = string.Empty;
        _saveFailed = false;
        Interlocked.Exchange(ref _bytesRead, 0);
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        StartComputing();
        UpdateLines();
    }

    private void StartComputing()
    {
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        var cancellation = _cancellation = new CancellationTokenSource();
        CancellationToken token = cancellation.Token;
        var url = Url;
        if (url is null)
        {
            return;
        }

        // Nothing slow before the dialog appears: the read, and the look for a written checksum
        // (a few small files), both happen behind it.
        ComputeTask = Task.Run(async () =>
        {
            try
            {
                Task signatureTask = Task.CompletedTask;
                if (url.ContainerType == ContainerType.FileSystem)
                {
                    Written = ChecksumService.FindWrittenChecksum(url.FullName);
                    signatureTask = VerifySignaturesAsync(url.FullName, Written?.Source, token);
                }

                var progress = new InlineProgress(bytes => Interlocked.Exchange(ref _bytesRead, bytes));
                var result = await _checksumService.ComputeAsync(url, _fileSystem!, progress, token);
                if (!token.IsCancellationRequested)
                {
                    Result = result;
                }

                await signatureTask;
            }
            catch (OperationCanceledException)
            {
                // Intentionally empty: there is nothing to do for this case.
            }
            catch (Exception exception)
            {
                if (!token.IsCancellationRequested)
                {
                    Error = exception.Message;
                }
            }
        }, CancellationToken.None);
    }

    private async Task VerifySignaturesAsync(string path, string? writtenSource, CancellationToken cancellationToken)
    {
        if (_publisherSignatures is null)
        {
            return;
        }

        try
        {
            IReadOnlyList<PublisherVerification> found = await _publisherSignatures.VerifyAsync(path, writtenSource, cancellationToken);
            if (!cancellationToken.IsCancellationRequested)
            {
                Signatures = found;
            }
        }
        catch (OperationCanceledException)
        {
            // Intentionally empty: there is nothing to do for this case.
        }
        catch (Exception)
        {
            // Whatever the tools did, the checksums above are still good.
            Signatures = [];
        }
    }

    private sealed class InlineProgress(Action<long> report) : IProgress<long>
    {
        public void Report(long value) => report(value);
    }

    public override void OnInitializeLayout()
    {
        // A SHA-512 wraps over more rows the narrower the dialog is, so the facts block grows with it. On a short terminal the
        // facts give way to the compare box.
        if (PreferredSize is { } size)
        {
            var infoHeight = InfoHeight(Math.Max(16, (int)size.Width - 4 - CaptionWidth));
            var height = Math.Min((int)size.Height, (int)Parent!.ViewSize.Height);
            Rows.SetRule(InfoRow, SizeRule.Fixed(Math.Min(infoHeight, Math.Max(4, height - 5))));
        }
        base.OnInitializeLayout();
    }


    public override void OnIdle()
    {
        base.OnIdle();
        UpdateLines();
    }

    internal static int InfoHeight(int valueWidth)
    {
        int rows = 5;
        foreach (int length in new[] { 32, 40, 64, 128 })
        {
            rows += (length + valueWidth - 1) / valueWidth;
        }

        // Beside the written checksum's row: a gap, the verdict on the file, and at most two signature rows.
        return Math.Max(10, rows + SignatureRows);
    }

    private static string Row(string caption, string value) => caption.PadRight(CaptionWidth) + value;

    private void UpdateLines()
    {
        var url = Url;
        if (url is null)
        {
            return;
        }

        var colorScheme = ThemeService.CurrentColorScheme;
        var valueWidth = Math.Max(16, (int)Info.ViewSize.Width - CaptionWidth);
        var lines = new List<InfoLines.Line>
        {
            new(Row(UiText.Get("Checksum.RowFile", "File"), iTerminal.Presentation.Commands.FocusedEntry.NameOf(url).Shrink(valueWidth) ?? string.Empty)),
        };

        var result = Result;
        if (Error is { } error)
        {
            lines.Add(new(Row(UiText.Get("Checksum.RowFailed", "Failed"), error.Shrink(valueWidth) ?? string.Empty), colorScheme.Error));
        }
        else if (result is null)
        {
            var read = Interlocked.Read(ref _bytesRead);
            var percent = url.Length > 0 ? $" {Math.Min(100, read * 100 / url.Length)}%" : string.Empty;
            lines.Add(new(Row(UiText.Get("Checksum.RowReading", "Reading…"), $"{read.ToFileSize().Trim().Replace("  ", " ")}{percent}")));
        }
        else
        {
            lines.Add(new(Row(UiText.Get("Checksum.RowSize", "Size"), FilePropertiesService.FormatSize(result.Bytes))));
        }

        lines.Add(default);
        Dictionary<int, ChecksumAlgorithm> hashRows = [];
        foreach (var algorithm in ChecksumService.Algorithms)
        {
            var caption = ChecksumService.DisplayName(algorithm);
            if (result is null)
            {
                lines.Add(new(Row(caption, Error is null ? "…" : string.Empty), colorScheme.DisabledForeground));
                continue;
            }

            // A SHA-512 is 128 characters: over as many rows as it takes, rather than cut.
            var hash = result.Hashes[algorithm];
            for (var start = 0; start < hash.Length; start += valueWidth)
            {
                hashRows[lines.Count] = algorithm;
                lines.Add(new(Row(start == 0 ? caption : string.Empty, hash.Substring(start, Math.Min(valueWidth, hash.Length - start)))));
            }
        }

        if (Written is { } written)
        {
            lines.Add(default);
            if (result is null) lines.Add(new(Row("Written", $"{written.Source}: checking…")));
            else if (string.Equals(result.Hashes[written.Algorithm], written.Hash, StringComparison.OrdinalIgnoreCase)) lines.Add(new(Row("Written", $"✓ matches {written.Source}"), Color.Green));
            else lines.Add(new(Row("Written", $"✗ does NOT match {written.Source}"), colorScheme.Error));
        }

        AddSignatureLines(lines, result, valueWidth, colorScheme);

        _hashRows = hashRows;
        Info.Lines = lines;

        var compare = Compare;
        if (compare != _lastCompare)
        {
            // Typing again clears what F2 last said: the line is about the box now.
            _lastCompare = compare;
            _saveStatus = string.Empty;
        }

        var verdict = new List<InfoLines.Line>();
        if (CompareVerdict(compare, result) is { } answer)
        {
            verdict.Add(new(answer.Text, answer.Matches switch { true => Color.Green, false => colorScheme.Error, _ => null }));
        }

        if (_saveStatus.Length > 0)
        {
            verdict.Add(new(_saveStatus, _saveFailed ? colorScheme.Error : null));
        }

        VerdictLines.Lines = verdict;
        ReputationLines.Lines = ReputationRows(colorScheme, Math.Max(16, (int)ReputationLines.ViewSize.Width));
    }

    private List<InfoLines.Line> ReputationRows(ColorScheme colorScheme, int width)
    {
        var rows = new List<InfoLines.Line>();
        if (_reputation is { } reputation)
        {
            rows.AddRange(Wrap(ReputationHeadline(reputation, colorScheme), width));
            if (reputation.Status == ReputationStatus.Found)
            {
                var first = reputation.FirstSeen is { } f ? f.LocalDateTime.ToString("yyyy-MM-dd HH:mm") : "–";
                var last = reputation.LastSeen is { } l ? l.LocalDateTime.ToString("yyyy-MM-dd HH:mm") : "–";
                rows.Add(new(string.Format(UiText.Get("Reputation.Seen", "First seen {0}, last seen {1}"), first, last).Shrink(width) ?? string.Empty));
            }

            if (reputation.Link is not null)
            {
                rows.Add(new(UiText.Get("Reputation.OpenHint", "F5 opens the VirusTotal page in the browser").Shrink(width) ?? string.Empty, colorScheme.DisabledForeground));
            }
        }
        else if (_reputationNote is { } note)
        {
            rows.AddRange(Wrap(new InfoLines.Line(note, _reputationFailed ? colorScheme.Error : null), width));
        }

        // The block is three rows high: a long message wraps, and the hint line is the first to go.
        return rows.Count > 3 ? rows.GetRange(0, 3) : rows;
    }

    private static IEnumerable<InfoLines.Line> Wrap(InfoLines.Line line, int width)
    {
        var current = string.Empty;
        foreach (var word in line.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (current.Length > 0 && current.Length + 1 + word.Length > width)
            {
                yield return new(current, line.Foreground);
                current = word;
            }
            else
            {
                current = current.Length == 0 ? word : current + " " + word;
            }
        }

        if (current.Length > 0)
        {
            yield return new(current, line.Foreground);
        }
    }

    private static InfoLines.Line ReputationHeadline(ReputationResult reputation, ColorScheme colorScheme)
    {
        switch (reputation.Status)
        {
            case ReputationStatus.Found:
                var text = string.Format(UiText.Get("Reputation.Detections", "VirusTotal: {0}/{1} engines flag this file"), reputation.Detections, reputation.Total);
                return new(text, reputation.Detections > 0 ? colorScheme.Error : Color.Green);
            case ReputationStatus.NotFound:
                return new(UiText.Get("Reputation.NotFound", "VirusTotal has never seen this file (open the page to upload it yourself)."));
            case ReputationStatus.RateLimited:
                var message = reputation.RetryAfter is { } wait
                    ? string.Format(UiText.Get("Reputation.RateLimitedAfter", "VirusTotal rate limit reached: try again in {0} s."), (int)Math.Ceiling(wait.TotalSeconds))
                    : UiText.Get("Reputation.RateLimited", "VirusTotal rate limit reached: try again in a minute.");
                return new(message, colorScheme.Error);
            case ReputationStatus.Offline:
                return new(UiText.Get("Reputation.Offline", "Could not reach VirusTotal: you seem to be offline."), colorScheme.Error);
            case ReputationStatus.InvalidKey:
                return new(UiText.Get("Reputation.InvalidKey", "VirusTotal refused the API key: check the Password Manager entry."), colorScheme.Error);
            default:
                return new(string.Format(UiText.Get("Reputation.Error", "VirusTotal look-up failed: {0}"), reputation.Message ?? "?"), colorScheme.Error);
        }
    }

    private void SetReputationNote(string note, bool failed)
    {
        _reputation = null;
        _reputationNote = note;
        _reputationFailed = failed;
    }

    private void CancelLookup()
    {
        // A pending look-up is of no use once the dialog is gone or shows another file; its answer is
        // dropped by the generation as well as by the token.
        Interlocked.Increment(ref _lookupGeneration);
        _lookupCancellation?.Cancel();
        _lookupCancellation?.Dispose();
        _lookupCancellation = null;
    }

    public void LookUpReputation()
    {
        if (Result is not { } result)
        {
            SetReputationNote(UiText.Get("Reputation.Wait", "Wait until the file has been read, then press F4."), true);
        }
        else if (VirusTotalKey.Resolve(_passwords) is not { } key)
        {
            SetReputationNote(UiText.Get("Reputation.NoKey", "No VirusTotal key: add a Password Manager entry titled \"VirusTotal\" with your API key as its password."), true);
        }
        else
        {
            CancelLookup();
            var cancellation = _lookupCancellation = new CancellationTokenSource();
            CancellationToken lookupToken = cancellation.Token;
            var generation = Volatile.Read(ref _lookupGeneration);
            var hash = result.Hashes[ChecksumAlgorithm.Sha256];
            SetReputationNote(UiText.Get("Reputation.Asking", "Asking VirusTotal about the SHA-256 (only the hash is sent)…"), false);
            LookupTask = Task.Run(async () =>
            {
                ReputationResult answer;
                try
                {
                    answer = await _reputationService.LookUpAsync(hash, key, lookupToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception exception)
                {
                    answer = new ReputationResult(ReputationStatus.Error, Message: exception.Message);
                }

                if (!lookupToken.IsCancellationRequested && generation == Volatile.Read(ref _lookupGeneration))
                {
                    _reputation = answer;
                }
            }, CancellationToken.None);
        }

        UpdateLines();
        StateHasChanged();
    }

    public void OpenReputationPage()
    {
        if (_reputation?.Link is not { } link)
        {
            return;
        }

        var generation = Volatile.Read(ref _lookupGeneration);
        _ = Task.Run(async () =>
        {
            var outcome = await _launcher.OpenUrlAsync(link, CancellationToken.None);
            if (!outcome.Started && generation == Volatile.Read(ref _lookupGeneration))
            {
                SetReputationNote(outcome.Failure ?? UiText.Get("Reputation.OpenFailed", "The browser could not be started."), true);
            }
        }, CancellationToken.None);
    }

    private void AddSignatureLines(List<InfoLines.Line> lines, ChecksumResult? result, int valueWidth, ColorScheme colorScheme)
    {
        if (Signatures is not { Count: > 0 } signatures || Url is null)
        {
            return;
        }

        string fileName = iTerminal.Presentation.Commands.FocusedEntry.NameOf(Url);
        int full = valueWidth + CaptionWidth;
        lines.Add(default);
        string caption = UiText.Get("Checksum.Verified.Caption", "Verified");
        InfoLines.Line? verified = null;
        foreach (PublisherVerification signature in signatures.Where(s => s.Status == PublisherSignatureStatus.Good))
        {
            string signer = signature.Signer.Length > 0 ? signature.Signer : signature.Tool.ToString();
            if (Written is { } written && signature.Subject == written.Source)
            {
                if (signature.SubjectSha256 is null || signature.SubjectSha256 != written.SourceSha256)
                {
                    verified = new(Row(caption, string.Format(UiText.Get("Checksum.Verified.Changed", "✗ {0} changed while it was checked — not verified"), written.Source)).Shrink(full) ?? string.Empty, colorScheme.Error);
                }
                else if (result is null)
                {
                    verified = new(Row(caption, UiText.Get("Checksum.Verified.Waiting", "waiting for the file to be read…")), colorScheme.DisabledForeground);
                }
                else if (string.Equals(result.Hashes[written.Algorithm], written.Hash, StringComparison.OrdinalIgnoreCase))
                {
                    verified = new(Row(caption, string.Format(UiText.Get("Checksum.Verified.List", "✓ file matches {0}, signed by {1}"), written.Source, signer)).Shrink(full) ?? string.Empty, Color.Green);
                    break;
                }
                else
                {
                    verified = new(Row(caption, string.Format(UiText.Get("Checksum.Verified.ListBad", "✗ file does NOT match {0}, which is signed"), written.Source)).Shrink(full) ?? string.Empty, colorScheme.Error);
                    break;
                }
            }
            else if (signature.Subject == fileName)
            {
                verified = new(Row(caption, string.Format(UiText.Get("Checksum.Verified.File", "✓ file matches its signature by {0}"), signer)).Shrink(full) ?? string.Empty, Color.Green);
                break;
            }
        }

        if (verified is { } verifiedLine)
        {
            lines.Add(verifiedLine);
        }

        string captionSig = UiText.Get("Checksum.Sig.Caption", "Signature");
        int shown = signatures.Count > 2 ? 1 : signatures.Count;
        for (int i = 0; i < shown; i++)
        {
            (string text, Color? color) = DescribeSignature(signatures[i], colorScheme);
            lines.Add(new(Row(captionSig, $"{signatures[i].Subject}: {text}").Shrink(full) ?? string.Empty, color));
        }

        if (signatures.Count > shown)
        {
            lines.Add(new(Row(captionSig, string.Format(UiText.Get("Checksum.Sig.More", "+{0} more signatures"), signatures.Count - shown)), colorScheme.DisabledForeground));
        }
    }

    internal static (string Text, Color? Color) DescribeSignature(PublisherVerification signature, ColorScheme colorScheme) => signature.Status switch
    {
        PublisherSignatureStatus.Good => (string.Format(UiText.Get("Checksum.Sig.Good", "good, by a key you hold: {0}"), signature.Signer), Color.Green),
        PublisherSignatureStatus.ExpiredKey => (string.Format(UiText.Get("Checksum.Sig.Expired", "good, but the key expired: {0}"), signature.Signer), Color.Yellow),
        PublisherSignatureStatus.Bad => (UiText.Get("Checksum.Sig.Bad", "BAD signature"), colorScheme.Error),
        PublisherSignatureStatus.UnknownKey => (signature.Signer.Length > 0
            ? string.Format(UiText.Get("Checksum.Sig.UnknownKey", "unknown key {0} (not in your keyring)"), signature.Signer)
            : UiText.Get("Checksum.Sig.UnknownKeyNone", "unknown key (no public key is configured)"), Color.Yellow),
        PublisherSignatureStatus.ToolMissing => (string.Format(UiText.Get("Checksum.Sig.ToolMissing", "{0} is not installed — not checked"), signature.Detail), Color.Yellow),
        PublisherSignatureStatus.Unchecked => (UiText.Get("Checksum.Sig.Unchecked", "not checked: sigstore needs the signer's identity"), Color.Yellow),
        _ => (string.Format(UiText.Get("Checksum.Sig.Error", "could not be checked: {0}"), signature.Detail), colorScheme.Error),
    };

    internal static (string Text, bool? Matches)? CompareVerdict(string? typed, ChecksumResult? result)
    {
        var normalized = ChecksumService.Normalize(typed);
        if (normalized.Length == 0)
        {
            return null;
        }

        if (ChecksumService.AlgorithmFor(normalized) is not { } algorithm)
        {
            return (string.Format(UiText.Get("Checksum.NotYet", "Not a checksum yet: {0} characters (32, 40, 64 or 128 expected)."), normalized.Length), null);
        }

        var name = ChecksumService.DisplayName(algorithm);
        if (result is null)
        {
            return ($"A {name} — compared as soon as the file is read.", null);
        }

        return string.Equals(result.Hashes[algorithm], normalized, StringComparison.OrdinalIgnoreCase)
            ? ($"✓ Matches the {name}.", true)
            : ($"✗ Does NOT match the {name}.", false);
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("F2", UiText.Get("DialogHint.SaveChecksumsNextToFiles", "Save the checksums next to the files"));
        yield return ("F3", UiText.Get("DialogHint.CopySha256", "Copy the SHA-256 checksum"));
        yield return ("F4", UiText.Get("DialogHint.LookUpReputation", "Look the SHA-256 up on VirusTotal (sends only the hash)"));
        yield return ("F5", UiText.Get("DialogHint.OpenReputationPage", "Open the VirusTotal page in the browser"));
        yield return ("Click", UiText.Get("DialogHint.CopyChecksumUnderPointer", "Copy the checksum under the pointer"));
        yield return ("Enter", UiText.Get("DialogHint.CloseReportCompareEmpty", "Close the report while the compare box is empty"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.ConsoleKey == ConsoleKey.F2 && !keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift)
        {
            SaveChecksumFile();
            return true;
        }

        if (keyEvent.ConsoleKey == ConsoleKey.F3 && !keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift)
        {
            CopyHash(ChecksumAlgorithm.Sha256);
            return true;
        }

        if (keyEvent.ConsoleKey == ConsoleKey.F4 && !keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift)
        {
            LookUpReputation();
            return true;
        }

        if (keyEvent.ConsoleKey == ConsoleKey.F5 && !keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift)
        {
            OpenReputationPage();
            return true;
        }

        // With nothing typed there is nothing for Enter to do in the box, so it dismisses the report.
        if (keyEvent.ConsoleKey == ConsoleKey.Enter && !keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift && Compare.Length == 0)
        {
            Close();
            return true;
        }

        var handled = await base.HandleKeyEventAsync(keyEvent);
        UpdateLines();
        return handled;
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (mouseEvent.LeftClicked && AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            long row = mouseEvent.Position.Y - Info.AbsolutePosition.Y;
            long column = mouseEvent.Position.X - Info.AbsolutePosition.X;
            if (column >= 0 && column < Info.ViewSize.Width && _hashRows.TryGetValue((int)row, out ChecksumAlgorithm algorithm))
            {
                CopyHash(algorithm);
                return true;
            }
        }

        return await base.HandleMouseEventAsync(mouseEvent);
    }

    public bool CopyHash(ChecksumAlgorithm algorithm)
    {
        if (Result is not { } result)
        {
            _saveStatus = iConsole.Localization.UiText.Get("Checksum.NothingToCopy", "Nothing to copy yet: the file is still being read.");
            _saveFailed = true;
            UpdateLines();
            StateHasChanged();
            return false;
        }

        string name = ChecksumService.DisplayName(algorithm);
        Task copy = TextClipboard.Current.SetTextAsync(result.Hashes[algorithm], CancellationToken.None);
        _saveStatus = string.Format(iConsole.Localization.UiText.Get("Checksum.Copied", "Copied the {0} to the clipboard."), name);
        _saveFailed = false;
        _ = copy.ContinueWith(task =>
        {
            if (task.IsFaulted)
            {
                _saveStatus = string.Format(iConsole.Localization.UiText.Get("Checksum.CopyFailed", "Could not copy the {0}: {1}"), name, task.Exception?.GetBaseException().Message);
                _saveFailed = true;
                StateHasChanged();
            }
        }, TaskScheduler.Default);
        UpdateLines();
        StateHasChanged();
        return true;
    }

    public bool SaveChecksumFile()
    {
        var url = Url;
        (_saveStatus, _saveFailed) = Save();
        UpdateLines();
        StateHasChanged();
        return !_saveFailed;

        (string Status, bool Failed) Save()
        {
            if (url is null || Result is not { } result)
            {
                return (UiText.Get("Checksum.NothingToSave", "Nothing to save yet: the file is still being read."), true);
            }

            if (url.ContainerType != ContainerType.FileSystem)
            {
                return (UiText.Get("Checksum.LocalOnly", "A checksum file can only be written beside a file on the local disk."), true);
            }

            var name = Path.GetFileName(url.FullName);
            var target = url.FullName + ChecksumService.Extension(ChecksumAlgorithm.Sha256);
            var line = ChecksumService.FormatChecksumLine(result.Hashes[ChecksumAlgorithm.Sha256], name);
            try
            {
                if (File.Exists(target))
                {
                    var existing = ChecksumService.ParseChecksumFile(File.ReadAllText(target), name);
                    return string.Equals(existing, result.Hashes[ChecksumAlgorithm.Sha256], StringComparison.OrdinalIgnoreCase)
                        ? (string.Format(UiText.Get("Checksum.AlreadySaid", "{0} already says so."), Path.GetFileName(target)), false)
                        : (string.Format(UiText.Get("Checksum.Exists", "{0} exists and says something else — not overwritten."), Path.GetFileName(target)), true);
                }

                File.WriteAllText(target, line + "\n");
                return (string.Format(UiText.Get("Checksum.Saved", "Saved {0}."), Path.GetFileName(target)), false);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return (string.Format(UiText.Get("Checksum.CouldNotSave", "Could not save {0}: {1}"), Path.GetFileName(target), exception.Message), true);
            }
        }
    }

    public override void Close()
    {
        if (!BeginClose()) return;
        Dismissed?.Invoke();
        // The read is of no use to anyone once the dialog is gone, and over ssh it is a transfer.
        _cancellation?.Cancel();
        CancelLookup();
        base.Close();
    }

    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var colorScheme = ThemeService.CurrentColorScheme;
        GetColor(colorScheme, GetVisualState(), out var foreground, out _);
        var width = (int)ViewSize.Width;
        var footer = iConsole.Localization.UiText.Get("Checksums.Footer", " F2:save .sha256  F3 or click:copy  F4:VirusTotal  F5:open  Esc:close ").FitHints(Math.Max(0, width - 4));
        var bottom = Border.BottomLeft + Border.Horizontal.Repeat(width - 2) + Border.BottomRight;
        var bottomLine = new ConxelString(StringHelper.AlignCenter(bottom, footer), foreground, colorScheme.Background);
        buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + ViewSize.Height - 1), new Size(bottomLine.Count, 1), bottomLine);
    }
}
