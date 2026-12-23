# YubiKey support (`Services/YubiKey/`, `YkmanYubiKeyService`, `YubiKeyDialog`)

A YubiKey is used through YubiKey Manager's `ykman` command, never through the USB device directly, so the app ships no native
library. `ykman` is installed by the user (the package `yubikey-manager`, or the installer from yubico.com) and is found on the PATH;
it is not downloaded by the app, which is why it is not in `runtime-dependencies.md`'s on-demand list. A missing tool is a state
the dialog shows, not an error.

**What the features use: HMAC-SHA1 challenge-response in slot 2.** A challenge (a random or stored value of 1 to 64 bytes) goes to
`ykman otp calculate 2 <hex>`, and the 20-byte answer is a secret of the key. The answer is never the key itself: it is combined
with a salt through HKDF-SHA256 (`YubiKeyKeys.DeriveKey`, with a purpose string per use), so one answer serves every file and the
vault without the results being related. The slot is not configured by the app: a slot with no credential is reported and the
command that sets one up (`ykman otp chalresp --generate 2`, which overwrites slot 2) is only shown.

- **Which key.** `IYubiKeyService.SelectedSerial` is the `YubiKey.Serial` setting, chosen in the YubiKey dialog. Without a selection
  one connected key is used; with several, the call fails as ambiguous. The serial is passed as `--device`.
- **Failures are one type.** `YubiKeyException` carries a `YubiKeyFailure` (tool missing, no key, ambiguous, not configured, failed).
  It is an `InvalidOperationException`, so the file operations that already catch that type report it as a message.
- **Waiting.** A key may ask for a touch, so every call that waits runs on a background task (`Task.Run`) and its outcome lands on
  the idle pass (`PollWork`). Nothing on the key path calls the key.

## The features that use it

1. **File encryption, the YubiKey form (Ctrl+Shift+E, "Factor" box).** The file's header carries KDF id 2 for files that need the
   key. The key is `HKDF(PBKDF2-key || answer, salt)`, where the answer is asked for the file's own 16-byte salt, so each file has
   its own challenge. A file in this form is refused without a YubiKey (`EncryptionFailure.YubiKeyRequired`); a passphrase-only
   file (KDF 1) is unchanged and ignores a key offered. See `file-operations.md`, "File encryption".
2. **Password manager, sealed under the key (Ctrl+Shift+X: K seals or unseals, U unlocks).** The store's key is wrapped under the
   answer to a fresh 32-byte challenge (`PasswordManager.ProtectWithYubiKey`); the app's own sealed copy is removed. The sealed copy
   is checked against the answer before the own copy is dropped, so a failed check leaves the store as it was. `Unlock()` refuses such
   a store, because a touch cannot be waited for on the key path: `RemoteConnectionService`, the cloud and mail credential lookups
   say "unlock first" until the Passwords dialog (U) has opened it. **Losing the key loses the passwords**: the dialog asks before
   sealing, and nothing here keeps a second copy.
3. **OATH codes stored on the key (YubiKey dialog).** `ykman oath accounts list` names the accounts; Enter reads one with
   `ykman oath accounts code --single -- <name>`, which may wait for a touch. The code is shown on the status line; it is not copied.
4. **The YubiKey dialog (command palette only: "YubiKey").** Lists the keys and the one in use, tests slot 2 with a random challenge,
   reads OATH codes, and seals or unseals the password store (the same action as K). Reading the keys runs on a task; R rereads.

## Not done, and why

- **No FIDO2/WebAuthn, PIV or OpenPGP-card API.** The app has no FIDO2 client, and no PKCS#11 signing; OpenPGP keys on a YubiKey already
  work in the signature dialog through `gpg` and gpg-agent, with the key id left blank or set to the key.
- **SSH keys on the key** (`ed25519-sk`, `ecdsa-sk`) are not used: the SSH client in the drives does not speak FIDO.
- **TOTP in the vault** does not exist yet (`security-tools.md` plans it); the key's OATH codes are read only in the YubiKey dialog.
- **No lock when the key is pulled out.** A wrapped store stays open until it is locked or the app ends.
- **The `ykman` arguments were checked against Yubico's documentation, not against a key.** The tests fake the process
  (`FakeProcessRunner`); the end-to-end suite replaces the service with `SandboxServices.YubiKeys`, which reports no tool. A run
  with a real key is the test that is still missing.
- **The dialog's text is English**, as the password dialog's is; the file-encryption additions are in the six resource files.

## Where the code is

- `iTerminal.Application/Services/YubiKey/`: `IYubiKeyService` and `YubiKeyException`, `YubiKeyKeys` (slot, lengths, HKDF),
  `YubiKeyPasswordProtection`.
- `iTerminal.Infrastructure/Services/YubiKey/YkmanYubiKeyService.cs`: the `ykman` adapter.
- `iTerminal.Infrastructure/Services/PasswordManager.cs`: the `yubikey` and `yubikeyChallenge` meta rows, `ProtectWithYubiKey`,
  `UnlockWithYubiKey`, `RemoveYubiKeyProtection`.
- `iTerminal.Application/Services/Encryption/FileEncryptionService.cs`: KDF 2, `DeriveFileKeyAsync`.
- `iTerminal.Presentation.Xaml/Models/YubiKeyModel.cs`, `Dialogs/YubiKeyDialog.*`, `Commands/FileCommands.cs` (`YubiKeyCommand`).
- Tests: `iTerminal.Core.Test/Services/YubiKey/`, `iTerminal.Core.Test/Services/Encryption/FileEncryptionYubiKeyTest.cs`.
