using System.Globalization;
using iConsole.Data;
using iConsole.Helper;
using iTerminal.Application.Services.Signing;
using iTerminal.Security.OpenPgp;
using iTerminal.Security.Signing;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>What the dialog reports as a notification: a signing outcome, or a request that was refused.</summary>
public sealed record SignatureNotice(string Title, string Body, bool Failed);

/// <summary>
/// Ctrl+Shift+F7: the signatures of the file under the cursor, and signing it (<see cref="ISignatureService"/>). Opening checks the embedded
/// Authenticode signature (Windows) and any detached <c>.asc</c>/<c>.sig</c>/<c>.gpg</c>/<c>.sign</c> beside the file, each with its own
/// verdict lines. One box takes the key: the gpg key id (F2), the certificate thumbprint (F3) or the PEM private key file (F4), and for F5
/// the PEM public key a <c>.sig</c> is checked against; blank means gpg's default key or the only certificate. Signing never overwrites a
/// signature file. The outcome of a signing, and a refused request, is a <see cref="SignatureNotice"/> the dialog shows as a notification,
/// as the original does; the box keeps only the verdicts. Every call runs on a background task; a request made while one runs waits for it
/// (the latest one only).
/// </summary>
public sealed class SignatureModel(ISignatureService service, string filePath) : ObservableModel
{
    /// <summary>The width a row is cut to: the box's inner width, as the original's rows are shrunk to it.</summary>
    private const int VerdictWidth = 76;

    private SigningCapabilities? _capabilities;
    private IReadOnlyList<string> _verdictRows = ["Checking…"];
    private IReadOnlyList<string> _verdicts = ["Checking…"];
    private string? _currentVerdict;
    private string _key = string.Empty;
    private string _status = string.Empty;
    private SignatureNotice? _notice;
    private Task<(string? Message, bool Failed, IReadOnlyList<SignatureVerdict> Verdicts)>? _work;
    private Action? _next;

    /// <summary>The heading, as the original's: the file's name.</summary>
    public string Heading => $"File  {Path.GetFileName(filePath)}";

    /// <summary>The rows the box lists: the verdicts, then (after a signing or a refused request) a blank row and the status, as the original's box.</summary>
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

    /// <summary>The last signing's message: what the shell's status line says once the dialog closes.</summary>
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

    /// <summary>The line in the bottom border, as the original's: the keys, fitted to the box.</summary>
    public static string Footer(int width) =>
        " F2:sign gpg  F3:sign Authenticode  F4:sign key file  F5:check again  Esc:close ".FitHints(Math.Max(0, width));

    /// <summary>The notification the dialog has not shown yet; taken once.</summary>
    public SignatureNotice? TakeNotice()
    {
        var notice = _notice;
        _notice = null;
        return notice;
    }

    public void Start() => Run(async () =>
    {
        _capabilities = await service.GetCapabilitiesAsync();
        return (null, false);
    }, null);

    /// <summary>F5 (with the box as the public key) or R (without).</summary>
    public void Verify(bool withPublicKey)
    {
        var key = withPublicKey ? KeyPath() : null;
        if (withPublicKey && key is null)
        {
            Refuse("Type the PEM public key file to check against.", "Signatures");
            return;
        }
        Run(() => Task.FromResult<(string?, bool)>((null, false)), key);
    }

    /// <summary>F2, F3, F4: signs, then checks again.</summary>
    public void Sign(SignatureMethod method)
    {
        switch (method)
        {
            case SignatureMethod.Gpg when _capabilities is { Gpg: false }:
                Refuse("gpg is not installed: F4 signs with a PEM key without it.");
                return;
            case SignatureMethod.Authenticode when _capabilities is { Authenticode: false }:
                Refuse("Authenticode signatures are made on Windows.");
                return;
            case SignatureMethod.Pem when KeyPath() is null:
                Refuse("Type the PEM private key file to sign with.");
                return;
        }
        var key = _key.Trim();
        Run(async () =>
        {
            var result = await service.SignAsync(filePath, method,
                method == SignatureMethod.Pem ? null : key.Length == 0 ? null : key,
                method == SignatureMethod.Pem ? key : null);
            return (result.Message, !result.Success);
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
            var failure = $"Failed: {work.Exception?.GetBaseException().Message}";
            ShowStatus(failure);
            _notice = new SignatureNotice("Signing failed", failure, true);
            return;
        }
        var (message, failed, verdicts) = work.Result;
        _verdictRows = verdicts.Count == 0 ? ["No signature was found for this file."] : [.. verdicts.SelectMany(VerdictRows)];
        CurrentVerdict = _verdictRows[0];
        if (message is not null)
        {
            ShowStatus(message);
            _notice = new SignatureNotice(failed ? "Signing failed" : "File signed", $"{Path.GetFileName(filePath)}: {message}", failed);
        }
        else
        {
            Publish();
        }
    }

    /// <summary>A refused request: its message is the status row, and a notification, as the original reports it.</summary>
    private void Refuse(string message, string title = "Signing failed")
    {
        ShowStatus(message);
        _notice = new SignatureNotice(title, message, true);
    }

    private void ShowStatus(string message)
    {
        Status = message;
        Publish();
    }

    /// <summary>The verdict rows, then the status under a blank row once there is one.</summary>
    private void Publish()
    {
        var rows = new List<string>(_verdictRows);
        if (_status.Length > 0)
        {
            rows.Add(string.Empty);
            rows.Add(_status);
        }
        Verdicts = rows;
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

    private void Run(Func<Task<(string? Message, bool Failed)>> before, string? publicKey)
    {
        if (IsBusy)
        {
            _next = () => Run(before, publicKey);
            return;
        }
        _work = Task.Run(async () =>
        {
            var (message, failed) = await before();
            var verdicts = await service.VerifyAsync(filePath, null, publicKey);
            return (message, failed, verdicts);
        });
    }

    /// <summary>
    /// A verdict as the original lists it: the mark, the method's name and the message, then the signer and the facts of the file's signature
    /// packet on rows of their own, each indented. Each row is shrunk to the box's width, as the original shrinks it, so one row stays one row.
    /// </summary>
    private static IEnumerable<string> VerdictRows(SignatureVerdict verdict)
    {
        yield return $"{Mark(verdict.Status)} {MethodName(verdict.Method)}: {verdict.Message}".Shrink(VerdictWidth) ?? string.Empty;
        if (verdict.Signer.Length > 0)
        {
            yield return ("    by " + verdict.Signer).Shrink(VerdictWidth) ?? string.Empty;
        }
        if (verdict.Packet is { } packet)
        {
            // Facts about the file's first signature packet, not a verdict: the signer goes on its own row.
            yield return ("    " + PacketFacts(packet)).Shrink(VerdictWidth) ?? string.Empty;
            yield return ("    " + PacketSigner(packet)).Shrink(VerdictWidth) ?? string.Empty;
        }
    }

    private static string PacketFacts(OpenPgpSignaturePacket packet)
    {
        var created = packet.CreationTime is { } time
            ? time.ToUniversalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC"
            : "not stated";
        return string.Format(
            CultureInfo.InvariantCulture,
            "Packet: v{0}, sig type {1}, {2}, {3}, created {4}",
            packet.Version,
            packet.SignatureType.ToString("x2", CultureInfo.InvariantCulture),
            OpenPgpSignatureReader.PublicKeyName(packet.PublicKeyAlgorithm),
            OpenPgpSignatureReader.HashName(packet.HashAlgorithm),
            created);
    }

    private static string PacketSigner(OpenPgpSignaturePacket packet)
    {
        if (packet.Fingerprint is { } fingerprint)
        {
            return "signer fingerprint " + fingerprint;
        }
        return packet.KeyId is { } keyId ? "signer key ID " + keyId : "signer not named";
    }

    private static string Mark(SignatureStatus status) => status switch
    {
        SignatureStatus.Valid => "✓",
        SignatureStatus.Invalid => "✗",
        SignatureStatus.NotSigned => "–",
        SignatureStatus.UnknownSigner => "?",
        _ => "!",
    };

    private static string MethodName(SignatureMethod method) => method switch
    {
        SignatureMethod.Gpg => "OpenPGP",
        SignatureMethod.Authenticode => "Authenticode",
        _ => "Key signature",
    };
}
