using System.Security.Cryptography;
using iTerminal.Application.Services;
using iTerminal.Application.Services.YubiKey;
using iTerminal.Infrastructure.Services;

using iTerminal.Core.Test.Helper;

namespace iTerminal.Core.Test.Services.YubiKey;

[TestClass]
public class YubiKeyPasswordProtectionTest
{
    /// <summary>A key that answers every challenge with HMAC-SHA1 of its own secret, as a YubiKey in slot 2 does; the other members are never asked.</summary>
    private sealed class FakeKey(byte[] secret) : IYubiKeyService
    {
        public string? SelectedSerial { get; set; }

        public Task<byte[]> ChallengeResponseAsync(byte[] challenge, CancellationToken cancellationToken = default) =>
            Task.FromResult(HMACSHA1.HashData(secret, challenge));

        public Task<bool> IsToolInstalledAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<string>> ListSerialsAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<string> DescribeSlotsAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<string>> ListOathAccountsAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<string> OathCodeAsync(string account, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private static readonly byte[] KeyOne = Enumerable.Repeat((byte)7, 20).ToArray();
    private static readonly byte[] KeyTwo = Enumerable.Repeat((byte)9, 20).ToArray();

    private static (string Database, string Keys) NewStore() =>
        (Path.Combine(Path.GetTempPath(), $"iTerminal.YubiKeyPasswordTest.{Guid.NewGuid():N}.sqlite"),
            Path.Combine(Path.GetTempPath(), $"iTerminal.YubiKeyPasswordKeys.{Guid.NewGuid():N}"));

    private static PasswordManager Open((string Database, string Keys) store) => new(store.Database, store.Keys);

    [TestMethod]
    public async Task AProtectedStoreOpensOnlyWithItsOwnKey()
    {
        var store = NewStore();
        var manager = Open(store);
        manager.Unlock();
        manager.SaveSecret("ssh-1", "hunter2!");
        var protection = new YubiKeyPasswordProtection(manager, new FakeKey(KeyOne));

        await protection.ProtectAsync();
        Assert.IsTrue(protection.IsProtected);
        manager.Lock();

        var reopened = Open(store);
        Assert.IsFalse(reopened.Unlock(), "the app's own key must no longer open the store");
        Assert.IsFalse(await new YubiKeyPasswordProtection(reopened, new FakeKey(KeyTwo)).UnlockAsync(), "another key must not open it");
        Assert.IsTrue(await new YubiKeyPasswordProtection(reopened, new FakeKey(KeyOne)).UnlockAsync());
        Assert.AreEqual("hunter2!", reopened.GetSecret("ssh-1"));
    }

    [TestMethod]
    public async Task RemovingTheProtectionLetsTheAppsOwnKeyOpenTheStoreAgain()
    {
        var store = NewStore();
        var manager = Open(store);
        manager.Unlock();
        manager.SaveSecret("ssh-1", "hunter2!");
        var protection = new YubiKeyPasswordProtection(manager, new FakeKey(KeyOne));
        await protection.ProtectAsync();

        protection.Unprotect();
        manager.Lock();

        var reopened = Open(store);
        Assert.IsFalse(reopened.RequiresYubiKey);
        Assert.IsTrue(reopened.Unlock());
        Assert.AreEqual("hunter2!", reopened.GetSecret("ssh-1"));
    }

    [TestMethod]
    public async Task AUnprotectedStoreHasNoChallengeToAnswer()
    {
        var manager = Open(NewStore());
        manager.Unlock();

        await AsyncThrows.ThrowsAsync<InvalidOperationException>(() => new YubiKeyPasswordProtection(manager, new FakeKey(KeyOne)).UnlockAsync());
    }

    [TestMethod]
    public async Task ProtectingNeedsAnUnlockedStore()
    {
        var manager = Open(NewStore());
        var protection = new YubiKeyPasswordProtection(manager, new FakeKey(KeyOne));

        await AsyncThrows.ThrowsAsync<InvalidOperationException>(() => protection.ProtectAsync());
        Assert.IsFalse(manager.RequiresYubiKey);
    }

    [TestMethod]
    public void TheLockedStoreRefusesTheWrongAnswerWithoutTouchingTheFile()
    {
        var store = NewStore();
        var manager = Open(store);
        manager.Unlock();
        manager.SaveSecret("ssh-1", "hunter2!");
        var challenge = RandomNumberGenerator.GetBytes(32);
        manager.ProtectWithYubiKey(challenge, HMACSHA1.HashData(KeyOne, challenge));
        manager.Lock();

        var reopened = Open(store);
        Assert.IsFalse(reopened.UnlockWithYubiKey(HMACSHA1.HashData(KeyTwo, challenge)));
        Assert.IsFalse(reopened.IsUnlocked);
        Assert.IsTrue(reopened.RequiresYubiKey);
        CollectionAssert.AreEqual(challenge, reopened.YubiKeyChallenge());
    }
}
