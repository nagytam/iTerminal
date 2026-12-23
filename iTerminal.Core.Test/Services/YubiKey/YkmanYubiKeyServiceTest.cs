using iTerminal.Application.Services;
using iTerminal.Application.Services.YubiKey;
using iTerminal.Core.Test.Helper;
using iTerminal.Infrastructure.Services.YubiKey;

namespace iTerminal.Core.Test.Services.YubiKey;

[TestClass]
public class YkmanYubiKeyServiceTest
{
    private const string ChallengeHex = "010203";
    private const string Answer = "00112233445566778899aabbccddeeff00112233";

    private static readonly byte[] Challenge = [1, 2, 3];

    /// <summary>The settings the selected serial lives in; a plain dictionary, as the service only reads and writes two calls.</summary>
    private sealed class MemorySettings : ISettingsService
    {
        private readonly Dictionary<string, string> _values = [];

        public bool IsDirty => false;

        public bool Written { get; private set; }

        public string? Get(string key) => _values.GetValueOrDefault(key);

        public bool? GetAsBool(string key, bool? defaultValue = false) => defaultValue;

        public void Set(string key, string value) => _values[key] = value;

        public void Write() => Written = true;
    }

    private static YkmanYubiKeyService Service(FakeProcessRunner runner, string? serial = null)
    {
        var settings = new MemorySettings();
        if (serial is not null)
        {
            settings.Set(YkmanYubiKeyService.SerialSetting, serial);
        }

        return new YkmanYubiKeyService(runner, settings);
    }

    [TestMethod]
    public async Task TheOnlyConnectedKeyIsAskedWithoutADeviceOption()
    {
        var runner = new FakeProcessRunner()
            .Answer("ykman list --serials", "12345678\n")
            .Answer($"ykman otp calculate 2 {ChallengeHex}", Answer + "\n");

        var response = await Service(runner).ChallengeResponseAsync(Challenge);

        CollectionAssert.AreEqual(Convert.FromHexString(Answer), response);
        Assert.AreEqual($"ykman otp calculate 2 {ChallengeHex}", runner.Calls[^1].CommandLine);
    }

    [TestMethod]
    public async Task TheSelectedSerialChoosesTheDeviceAndSkipsTheListing()
    {
        var runner = new FakeProcessRunner().Answer($"ykman --device 777 otp calculate 2 {ChallengeHex}", Answer);

        await Service(runner, serial: "777").ChallengeResponseAsync(Challenge);

        Assert.IsFalse(runner.Calls.Any(call => call.CommandLine.StartsWith("ykman list", StringComparison.Ordinal)));
        Assert.AreEqual($"ykman --device 777 otp calculate 2 {ChallengeHex}", runner.Calls[^1].CommandLine);
    }

    [TestMethod]
    public async Task NoConnectedKeyIsReportedAsNoKey()
    {
        var runner = new FakeProcessRunner().Answer("ykman list --serials", string.Empty);

        var exception = await AsyncThrows.ThrowsAsync<YubiKeyException>(() => Service(runner).ChallengeResponseAsync(Challenge));

        Assert.AreEqual(YubiKeyFailure.NoKey, exception.Failure);
    }

    [TestMethod]
    public async Task SeveralKeysWithNoneSelectedAreAmbiguous()
    {
        var runner = new FakeProcessRunner().Answer("ykman list --serials", "1\n2\n");

        var exception = await AsyncThrows.ThrowsAsync<YubiKeyException>(() => Service(runner).ChallengeResponseAsync(Challenge));

        Assert.AreEqual(YubiKeyFailure.Ambiguous, exception.Failure);
    }

    [TestMethod]
    public async Task AMissingToolIsReportedAsToolMissing()
    {
        var runner = new FakeProcessRunner().Answer("ykman list --serials", string.Empty, exitCode: -1, stderr: "not found");

        var exception = await AsyncThrows.ThrowsAsync<YubiKeyException>(() => Service(runner).ChallengeResponseAsync(Challenge));

        Assert.AreEqual(YubiKeyFailure.ToolMissing, exception.Failure);
        Assert.IsFalse(await Service(new FakeProcessRunner().Answer("ykman --version", string.Empty, exitCode: -1)).IsToolInstalledAsync());
    }

    [TestMethod]
    public async Task AnEmptySlotIsReportedAsNotConfigured()
    {
        var runner = new FakeProcessRunner().Answer("ykman --device 777 otp calculate", string.Empty, exitCode: 1, stderr: "Slot 2 is empty");

        var exception = await AsyncThrows.ThrowsAsync<YubiKeyException>(() => Service(runner, serial: "777").ChallengeResponseAsync(Challenge));

        Assert.AreEqual(YubiKeyFailure.NotConfigured, exception.Failure);
    }

    [TestMethod]
    public async Task AnAnswerThatIsNotAResponseFails()
    {
        var runner = new FakeProcessRunner().Answer("ykman --device 777 otp calculate", "Touch timeout");

        var exception = await AsyncThrows.ThrowsAsync<YubiKeyException>(() => Service(runner, serial: "777").ChallengeResponseAsync(Challenge));

        Assert.AreEqual(YubiKeyFailure.Failed, exception.Failure);
    }

    [TestMethod]
    public async Task AChallengeOutsideTheKeysLimitIsRefusedBeforeAnyProcessRuns()
    {
        var runner = new FakeProcessRunner();

        await AsyncThrows.ThrowsAsync<ArgumentOutOfRangeException>(() => Service(runner, serial: "777").ChallengeResponseAsync(new byte[65]));
        await AsyncThrows.ThrowsAsync<ArgumentOutOfRangeException>(() => Service(runner, serial: "777").ChallengeResponseAsync([]));
        Assert.AreEqual(0, runner.Calls.Count);
    }

    [TestMethod]
    public async Task OathCodeEndsTheOptionsBeforeTheAccountName()
    {
        var runner = new FakeProcessRunner().Answer("ykman --device 777 oath accounts code", "123456\n");

        var code = await Service(runner, serial: "777").OathCodeAsync("Issuer:me");

        Assert.AreEqual("123456", code);
        Assert.AreEqual("ykman --device 777 oath accounts code --single -- Issuer:me", runner.Calls[^1].CommandLine);
    }

    [TestMethod]
    public async Task AnAccountNameThatLooksLikeAnOptionIsRefused()
    {
        await AsyncThrows.ThrowsAsync<ArgumentException>(() => Service(new FakeProcessRunner(), serial: "777").OathCodeAsync("--force"));
    }

    [TestMethod]
    public async Task AnOathAnswerThatIsNotACodeFails()
    {
        var runner = new FakeProcessRunner().Answer("ykman --device 777 oath accounts code", "Touch your YubiKey\n");

        var exception = await AsyncThrows.ThrowsAsync<YubiKeyException>(() => Service(runner, serial: "777").OathCodeAsync("Issuer:me"));

        Assert.AreEqual(YubiKeyFailure.Failed, exception.Failure);
    }

    [TestMethod]
    public async Task TheOathAccountsOfTheSelectedKeyAreListed()
    {
        var runner = new FakeProcessRunner().Answer("ykman --device 777 oath accounts list", "Issuer:me\r\nGitHub:me\r\n\r\n");

        var accounts = await Service(runner, serial: "777").ListOathAccountsAsync();

        CollectionAssert.AreEqual(new[] { "Issuer:me", "GitHub:me" }, accounts.ToArray());
    }

    [TestMethod]
    public async Task TheSerialSettingIsTrimmedAndClearedByAnEmptyValue()
    {
        var settings = new MemorySettings();
        var service = new YkmanYubiKeyService(new FakeProcessRunner(), settings);

        service.SelectedSerial = "  42 ";
        Assert.AreEqual("42", service.SelectedSerial);
        Assert.IsTrue(settings.Written);

        service.SelectedSerial = null;
        Assert.IsNull(service.SelectedSerial);
    }
}
