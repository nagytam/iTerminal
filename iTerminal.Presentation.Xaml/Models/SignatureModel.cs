using iConsole.Data;
using iConsole.Helper;
using iTerminal.Application.Services.Signing;
using iTerminal.Security.Signing;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Ctrl+Shift+F7: the signatures of the file under the cursor, and signing it (<see cref="ISignatureService"/>). Opening checks the embedded
/// Authenticode signature (Windows) and any detached <c>.asc</c>/<c>.sig</c>/<c>.gpg</c>/<c>.sign</c> beside the file, each with its own
/// verdict line. One box takes the key: the gpg key id (F2), the certificate thumbprint (F3) or the PEM private key file (F4), and for F5
/// the PEM public key a <c>.sig</c> is checked against; blank means gpg's default key or the only certificate. Signing never overwrites a
/// signature file. Every call runs on a background task; a request made while one runs waits for it (the latest one only).
/// </summary>
public sealed class SignatureModel(ISignatureService service, string filePath) : ObservableModel
{
    private const int VerdictWidth = 72;
    private SigningCapabilities? _capabilities;
    private IReadOnlyList<string> _verdicts = ["Checking…"];
    private string? _currentVerdict;
    private string _key = string.Empty;
    private string _status = string.Empty;
    private Task<(string? Message, IReadOnlyList<SignatureVerdict> Verdicts)>? _work;
    private Action? _next;

    /// <summary>The heading, as the original's: the file's name.</summary>
    public string Heading => $"File  {Path.GetFileName(filePath)}";

    public IReadOnlyList<string> Verdicts
    {
        get => _verdicts;
        private set => Set(ref _verdicts, value);
    }

    public string? CurrentVerdict
    {
        get => _currentVerdict;
        set => Set(ref _currentVerdict, value);
    }

    /// <summary>The gpg key id, the certificate thumbprint, or a PEM key file.</summary>
    public string Key
    {
        get => _key;
        set => Set(ref _key, value ?? string.Empty);
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsBusy => _work is not null;

    /// <summary>The key hints, in the key bar as the original shows them.</summary>
    public static readonly (string Key, string Description)[] KeyHints =
    [
        ("F2", "Sign with gpg"), ("F3", "Authenticode"), ("F4", "Sign with the PEM key"), ("F5", "Check with the PEM public key"),
        ("R", "Check again"), ("Esc", "Close"),
    ];

    public void Start() => Run(async () =>
    {
        _capabilities = await service.GetCapabilitiesAsync();
        return null;
    }, null);

    /// <summary>F5 (with the box as the public key) or R (without).</summary>
    public void Verify(bool withPublicKey)
    {
        var key = withPublicKey ? KeyPath() : null;
        if (withPublicKey && key is null)
        {
            Status = "Type the PEM public key file to check against.";
            return;
        }
        Run(() => Task.FromResult<string?>(null), key);
    }

    /// <summary>F2, F3, F4: signs, then checks again.</summary>
    public void Sign(SignatureMethod method)
    {
        switch (method)
        {
            case SignatureMethod.Gpg when _capabilities is { Gpg: false }:
                Status = "gpg is not installed: F4 signs with a PEM key without it.";
                return;
            case SignatureMethod.Authenticode when _capabilities is { Authenticode: false }:
                Status = "Authenticode signatures are made on Windows.";
                return;
            case SignatureMethod.Pem when KeyPath() is null:
                Status = "Type the PEM private key file to sign with.";
                return;
        }
        var key = _key.Trim();
        Run(async () =>
        {
            var result = await service.SignAsync(filePath, method,
                method == SignatureMethod.Pem ? null : key.Length == 0 ? null : key,
                method == SignatureMethod.Pem ? key : null);
            return result.Message;
        }, null);
    }

    /// <summary>On the idle passes: the verdicts, once the latest call has answered.</summary>
    public void Tick()
    {
        if (_work is not { IsCompleted: true } work)
        {
            return;
        }
        _work = null;
        if (_next is { } next)
        {
            // A key pressed while the last call ran: the latest one runs now, on the answer that call left.
            _next = null;
            next();
            return;
        }
        if (work.IsFaulted)
        {
            Status = $"Failed: {work.Exception?.GetBaseException().Message}";
            return;
        }
        var (message, verdicts) = work.Result;
        Verdicts = verdicts.Count == 0 ? ["No signature was found for this file."] : [.. verdicts.SelectMany(verdict => Wrapped(Line(verdict)))];
        CurrentVerdict = _verdicts[0];
        Status = message ?? (verdicts.Any(verdict => verdict.Status == SignatureStatus.Valid) ? "Signed." : "No valid signature.");
    }

    private string? KeyPath()
    {
        var key = _key.Trim();
        if (key.Length == 0)
        {
            return null;
        }
        return Path.IsPathRooted(key) ? key : Path.Combine(Path.GetDirectoryName(filePath) ?? string.Empty, key);
    }

    private void Run(Func<Task<string?>> before, string? publicKey)
    {
        if (IsBusy)
        {
            _next = () => Run(before, publicKey);
            return;
        }
        Status = "Working…";
        _work = Task.Run(async () =>
        {
            var message = await before();
            var verdicts = await service.VerifyAsync(filePath, null, publicKey);
            return (message, verdicts);
        });
    }

    /// <summary>
    /// A verdict wrapped to the box's width, as the original shows it in full: the list cannot wrap a row, so a long verdict is split into
    /// rows here, and a continuation row is indented.
    /// </summary>
    private static IEnumerable<string> Wrapped(string verdict) =>
        verdict.WrapWords(VerdictWidth).Select((part, index) => index == 0 ? part : "  " + part);

    /// <summary>A verdict as the original lists it: a mark for the status, the method's name, then the message and the signer.</summary>
    private static string Line(SignatureVerdict verdict) =>
        $"{Mark(verdict.Status)} {MethodName(verdict.Method)}: {verdict.Message}{(verdict.Signer.Length > 0 ? "  (" + verdict.Signer + ")" : string.Empty)}";

    private static string Mark(SignatureStatus status) => status switch
    {
        SignatureStatus.Valid => "✓",
        SignatureStatus.Invalid => "✗",
        _ => "–",
    };

    private static string MethodName(SignatureMethod method) => method switch
    {
        SignatureMethod.Gpg => "OpenPGP",
        SignatureMethod.Authenticode => "Authenticode",
        _ => "PEM",
    };
}
