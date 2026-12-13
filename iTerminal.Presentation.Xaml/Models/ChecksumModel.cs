using iConsole.Commands;
using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Application.Services.Checksums;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Shift+F12: the MD5, SHA-1, SHA-256 and SHA-512 of the file under the cursor, read once on a background task. A checksum typed into the
/// box is compared as it is typed, against the algorithm its length says it is; one written down beside the file (<c>name.sha256</c>,
/// <c>SHA256SUMS</c>) is checked without being asked. F2 writes <c>name.sha256</c>, never over a file that says something else.
/// </summary>
public sealed class ChecksumModel : ObservableModel
{
    private readonly string _path;
    private readonly Task<(ChecksumResult Result, ExpectedChecksum? Written)> _work;
    private ChecksumResult? _result;
    private ExpectedChecksum? _written;
    private string _hashes = "Reading…";
    private string _expected = string.Empty;
    private string _verdict = string.Empty;
    private string _status = string.Empty;

    public ChecksumModel(IChecksumService service, IFileSystem files, string path)
    {
        _path = path;
        _work = Task.Run(async () => (await service.ComputeAsync(path, files), ChecksumService.FindWrittenChecksum(path)));
        Write = new WriteChecksumCommand(this);
    }

    public string Heading => Path.GetFileName(_path);

    /// <summary>One line per algorithm.</summary>
    public string Hashes
    {
        get => _hashes;
        private set => Set(ref _hashes, value);
    }

    /// <summary>A checksum to compare, typed or pasted.</summary>
    public string Expected
    {
        get => _expected;
        set
        {
            if (Set(ref _expected, value ?? string.Empty))
            {
                Judge();
            }
        }
    }

    public string Verdict
    {
        get => _verdict;
        private set => Set(ref _verdict, value);
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public static string Footer => "Type a checksum to compare  F2 write .sha256  Esc close";

    /// <summary>F2.</summary>
    public ICommand Write { get; }

    /// <summary>On the idle passes: the checksums, once the file is read.</summary>
    public void Tick()
    {
        if (_result is not null || !_work.IsCompleted)
        {
            return;
        }
        if (_work.IsFaulted)
        {
            Hashes = $"Could not read the file: {_work.Exception?.GetBaseException().Message}";
            return;
        }
        (_result, _written) = _work.Result;
        Hashes = string.Join('\n', ChecksumService.Algorithms.Select(algorithm => $"{ChecksumService.DisplayName(algorithm),-8}  {_result.Hashes[algorithm]}"));
        Judge();
    }

    /// <summary>Writes <c>name.sha256</c> beside the file: kept when it already says the same, refused when it says something else.</summary>
    public void WriteSha256()
    {
        if (_result is null)
        {
            Status = "The checksums are not ready yet.";
            return;
        }
        var hash = _result.Hashes[ChecksumAlgorithm.Sha256];
        var target = _path + ChecksumService.Extension(ChecksumAlgorithm.Sha256);
        var line = ChecksumService.FormatChecksumLine(hash, Path.GetFileName(_path));
        try
        {
            if (File.Exists(target))
            {
                Status = ChecksumService.ParseChecksumFile(File.ReadAllText(target), Path.GetFileName(_path)) == hash
                    ? $"{Path.GetFileName(target)} is already there and matches."
                    : $"{Path.GetFileName(target)} is already there with another checksum: not overwritten.";
                return;
            }
            File.WriteAllText(target, line + "\n");
            Status = $"Wrote {Path.GetFileName(target)}.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Status = $"Could not write {Path.GetFileName(target)}: {exception.Message}";
        }
    }

    private void Judge()
    {
        if (_result is null)
        {
            return;
        }
        var typed = ChecksumService.Normalize(_expected);
        if (typed.Length > 0)
        {
            Verdict = ChecksumService.AlgorithmFor(typed) is { } algorithm
                ? _result.Hashes[algorithm] == typed ? $"✓ The {ChecksumService.DisplayName(algorithm)} matches." : $"✗ The {ChecksumService.DisplayName(algorithm)} does NOT match."
                : "Not a checksum: MD5, SHA-1, SHA-256 and SHA-512 are 32, 40, 64 and 128 hex digits.";
            return;
        }
        Verdict = _written is { } written
            ? _result.Hashes[written.Algorithm] == ChecksumService.Normalize(written.Hash)
                ? $"✓ Matches the {ChecksumService.DisplayName(written.Algorithm)} in {written.Source}."
                : $"✗ Does NOT match the {ChecksumService.DisplayName(written.Algorithm)} in {written.Source}."
            : string.Empty;
    }

    private sealed class WriteChecksumCommand(ChecksumModel model) : Command
    {
        public override string Title => "Write .sha256";

        public override Key? Key { get; init; } = new(ConsoleKey.F2, false, false, false);

        public override Task ExecuteAsync(object? args)
        {
            model.WriteSha256();
            return Task.CompletedTask;
        }
    }
}
