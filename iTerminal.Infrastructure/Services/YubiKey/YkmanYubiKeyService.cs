using System.Globalization;
using System.Text.RegularExpressions;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Processes;
using iTerminal.Application.Services.YubiKey;

namespace iTerminal.Infrastructure.Services.YubiKey;

/// <summary>
/// <see cref="IYubiKeyService"/> over YubiKey Manager's <c>ykman</c> command. Every call is one process with its arguments passed as a
/// list, and the device is chosen with <c>--device</c> when a serial is selected. The selected serial lives in the settings under
/// <see cref="SerialSetting"/>. Output is parsed into values here; a non-zero exit is read into a <see cref="YubiKeyFailure"/>.
/// </summary>
public sealed partial class YkmanYubiKeyService(IExternalProcessRunner runner, ISettingsService settings) : IYubiKeyService
{
    /// <summary>The settings key of the selected serial number.</summary>
    public const string SerialSetting = "YubiKey.Serial";

    private const string Tool = "ykman";
    private const int MaxText = 4096;
    private const int MaxAccounts = 200;

    public string? SelectedSerial
    {
        get
        {
            var value = settings.Get(SerialSetting);
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
        set
        {
            settings.Set(SerialSetting, value?.Trim() ?? string.Empty);
            settings.Write();
        }
    }

    public async Task<bool> IsToolInstalledAsync(CancellationToken cancellationToken = default)
    {
        var output = await runner.RunAsync(Tool, ["--version"], cancellationToken: cancellationToken);
        return output.Success;
    }

    public async Task<IReadOnlyList<string>> ListSerialsAsync(CancellationToken cancellationToken = default)
    {
        var output = await RunAsync(["list", "--serials"], cancellationToken);
        return Lines(output.StandardOutput).Where(line => line.All(char.IsDigit)).ToList();
    }

    public async Task<string> DescribeSlotsAsync(CancellationToken cancellationToken = default)
    {
        var arguments = await DeviceArgumentsAsync(cancellationToken);
        arguments.AddRange(["otp", "info"]);
        var output = await RunAsync(arguments, cancellationToken);
        return Clip(output.StandardOutput.Trim());
    }

    public async Task<byte[]> ChallengeResponseAsync(byte[] challenge, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(challenge.Length, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(challenge.Length, 64);
        var arguments = await DeviceArgumentsAsync(cancellationToken);
        arguments.AddRange(["otp", "calculate", YubiKeyKeys.Slot.ToString(CultureInfo.InvariantCulture), Convert.ToHexString(challenge)]);
        var output = await RunAsync(arguments, cancellationToken);
        var text = output.StandardOutput.Trim();
        if (!HexResponse().IsMatch(text))
        {
            throw new YubiKeyException(YubiKeyFailure.Failed, "The YubiKey gave no challenge-response answer. Check that it was touched when it asked.");
        }

        return Convert.FromHexString(text);
    }

    public async Task<IReadOnlyList<string>> ListOathAccountsAsync(CancellationToken cancellationToken = default)
    {
        var arguments = await DeviceArgumentsAsync(cancellationToken);
        arguments.AddRange(["oath", "accounts", "list"]);
        var output = await RunAsync(arguments, cancellationToken);
        return Lines(output.StandardOutput).Take(MaxAccounts).ToList();
    }

    public async Task<string> OathCodeAsync(string account, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(account);
        if (account.StartsWith('-'))
        {
            throw new ArgumentException("An account name cannot start with a dash.", nameof(account));
        }

        var arguments = await DeviceArgumentsAsync(cancellationToken);
        // "--" ends the options, so a name that looks like one is still a name.
        arguments.AddRange(["oath", "accounts", "code", "--single", "--", account]);
        var output = await RunAsync(arguments, cancellationToken);
        var code = output.StandardOutput.Trim();
        if (!OathCode().IsMatch(code))
        {
            throw new YubiKeyException(YubiKeyFailure.Failed, "The YubiKey gave no code for that account. If the account asks for a touch, touch the key and try again.");
        }

        return code;
    }

    /// <summary>The <c>--device</c> arguments of the selected key. Without a selection, the one connected key needs none; several keys are ambiguous.</summary>
    private async Task<List<string>> DeviceArgumentsAsync(CancellationToken cancellationToken)
    {
        if (SelectedSerial is { } serial)
        {
            return ["--device", serial];
        }

        var serials = await ListSerialsAsync(cancellationToken);
        return serials.Count switch
        {
            0 => throw new YubiKeyException(YubiKeyFailure.NoKey, "No YubiKey is connected."),
            1 => [],
            _ => throw new YubiKeyException(YubiKeyFailure.Ambiguous, "Several YubiKeys are connected. Choose the one to use in the YubiKey dialog."),
        };
    }

    /// <summary>Runs <c>ykman</c>, and reads a non-zero exit into the failure it means.</summary>
    private async Task<ProcessOutput> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var output = await runner.RunAsync(Tool, arguments, cancellationToken: cancellationToken);
        if (output.ExitCode == -1)
        {
            throw new YubiKeyException(YubiKeyFailure.ToolMissing, "YubiKey Manager (the ykman command) is not installed or is not on the PATH.");
        }

        if (output.Success)
        {
            return output;
        }

        var message = Clip(output.FirstErrorLine);
        var failure = message switch
        {
            _ when message.Contains("No YubiKey", StringComparison.OrdinalIgnoreCase) => YubiKeyFailure.NoKey,
            _ when message.Contains("Multiple YubiKeys", StringComparison.OrdinalIgnoreCase) => YubiKeyFailure.Ambiguous,
            _ when message.Contains("empty", StringComparison.OrdinalIgnoreCase) || message.Contains("not configured", StringComparison.OrdinalIgnoreCase) => YubiKeyFailure.NotConfigured,
            _ => YubiKeyFailure.Failed,
        };
        throw new YubiKeyException(failure, message);
    }

    private static IEnumerable<string> Lines(string text) =>
        text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static string Clip(string text) => text.Length <= MaxText ? text : text[..MaxText];

    [GeneratedRegex("^[0-9a-fA-F]{40}$")]
    private static partial Regex HexResponse();

    [GeneratedRegex("^[0-9]{6,8}$")]
    private static partial Regex OathCode();
}
