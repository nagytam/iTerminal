using iTerminal.Application.Services.YubiKey;

namespace iTerminal.Core.Test.Services.YubiKey;

[TestClass]
public class YubiKeyKeysTest
{
    private static readonly byte[] Secret = new byte[20];
    private static readonly byte[] Salt = new byte[16];

    [TestMethod]
    public void TheSameInputsGiveTheSameKeyOfAesSize()
    {
        var first = YubiKeyKeys.DeriveKey(Secret, Salt, "purpose");
        var second = YubiKeyKeys.DeriveKey(Secret, Salt, "purpose");

        Assert.AreEqual(YubiKeyKeys.KeyLength, first.Length);
        CollectionAssert.AreEqual(first, second);
    }

    [TestMethod]
    public void EachOfTheSecretSaltAndPurposeChangesTheKey()
    {
        var baseline = YubiKeyKeys.DeriveKey(Secret, Salt, "purpose");
        var otherSecret = new byte[20];
        otherSecret[0] = 1;
        var otherSalt = new byte[16];
        otherSalt[0] = 1;

        CollectionAssert.AreNotEqual(baseline, YubiKeyKeys.DeriveKey(otherSecret, Salt, "purpose"));
        CollectionAssert.AreNotEqual(baseline, YubiKeyKeys.DeriveKey(Secret, otherSalt, "purpose"));
        CollectionAssert.AreNotEqual(baseline, YubiKeyKeys.DeriveKey(Secret, Salt, "other purpose"));
    }
}
