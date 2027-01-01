# Security features overview for iTerminal

This document lists the security features and tools that could suit iTerminal, a dual-pane file manager and terminal, and that the app does not yet have. It is a research record, not a plan. Each active item has one status: **Missing** (not built) or **Partly** (some of it is built, and the item says only what is still missing). Features that are built are removed from this document. What the app already does is in `Documentation/security-tools.md` section 2, which this document does not repeat.

**Highest item number used: 121.** Active items: 118 (22 Partly, 96 Missing). Survey 2 (2027-01-01) added items 113 to 121. The other numbers are unchanged, and a number is never reused, so gaps in the numbering are expected.

## Scope and stance

In scope, defensive and administrative work on files, hosts and secrets: inspecting, hashing, verifying and sanitising files, including untrusted ones; auditing hosts and networks the user administers; handling credentials, keys and certificates; recording evidence with integrity; and learning and CTF-style analysis of encodings, binaries and captures.

Out of scope, whatever the stated purpose: exploitation frameworks, command-and-control and payload generation; password cracking or spraying; evasion of anti-malware or logs; interception of traffic the user is not party to; and default-on lookups that send file contents or hosts off the machine.

Each outside call is opt-in, described in the dialog before it is made, and limited to the least data (a hash, a hash prefix, or a package name and version). Credentials come from the vault or the password manager, never from a URL. A verdict from a heuristic is shown as a hint with its basis, never as a result.

## Current state and basis

- **Date and source:** 2026-12-31, branch `claude/review-agents-file-managers-3d0dee`, commit `61bf425c` (the same commit as `main`).
- **Basis:** official documentation (standards, project repositories and their READMEs, release records and vendor documentation), not run-time behaviour. A feature known only from a search snippet is marked unverified.
- **"Not found" convention:** a case-insensitive `git grep` of the tracked `*.cs` files at commit `61bf425c`, over every project. The code has moved since the earlier surveys: `iTerminal.Core/` holds build output only. The paths below use the current projects: `iTerminal.Application/`, `iTerminal.Infrastructure/`, `iTerminal.Presentation/`, `iTerminal.Presentation.Xaml/`, `iTerminal.Application.Formats/`, `iTerminal.Security/`, `iTerminal.Composition/`, `iTerminal.Domain/` and `iConsole/`.
- **Status check on this pass:** a term sweep of about 110 terms, one or more for each item, found no status change since the 2026-12-24 pass. Paths that had moved were updated.

## Comparison with macOS Finder

macOS Finder was added as a file manager to compare feature sets. The comparison uses only what Apple's own pages describe. Where the page is silent, the row says so.

| Feature | macOS Finder | iTerminal | Item |
| --- | --- | --- | --- |
| Locked file (Get Info, General, Locked) | Yes. Moving a locked file to the Trash asks first; it is deleted only when the Trash is emptied. The page does not say whether Locked is the same as Unix permissions. | Not read. Properties (Ctrl+F12) shows no Locked row, and no Trash prompt for a locked file exists. | 42 |
| Downloaded-file mark | Gatekeeper checks a downloaded app on first open, with the quarantine mark. | Mark of the Web is read and shown in Properties, and can be removed (`FileOriginService`). The launch gate is missing (security-tools 3.2). | 50 (Gatekeeper), security-tools 3.2 |
| Disk encryption status | FileVault is set in System Settings; `fdesetup status` reports On or Off. | Not read. | 107 |
| System integrity status | SIP protects system locations; no Apple page names a status command. | Not read. | 108 |
| Permissions | Sharing and permissions in Get Info. | Present: the access control dialog (Windows ACLs and Unix ACLs, security-tools section 2). | none |
| Delete | Move to the Trash, emptied on request. | Present: recycle bin drive and delete for good (security-tools section 2). | none |

Sources: [Lock a file, Mac Help](https://support.apple.com/guide/mac-help/mchlp1342/mac), [Gatekeeper and runtime protection](https://support.apple.com/guide/security/gatekeeper-and-runtime-protection-sec5599b66df/web) (read in an earlier pass), [fdesetup manual mirror](https://keith.github.io/xcode-man-pages/fdesetup.8.html).

## Research table for this pass

| Candidate | Kind | Official link | Version and date | Features | Source of each feature |
| --- | --- | --- | --- | --- | --- |
| FileVault status (`fdesetup status`) | macOS command | [fdesetup manual mirror](https://keith.github.io/xcode-man-pages/fdesetup.8.html); [Apple deployment guide](https://support.apple.com/guide/deployment/dep0a2cb7686/web) | Mirror dated 2 July 2025, labelled macOS; the deployment guide is dated 17 September 2026 | Prints On or Off; options `-extended` and `-verbose`; some status commands run without root | Mirror page. The deployment guide names no status command. |
| SIP status (`csrutil status`) | macOS command | [SIP, Apple Support](https://support.apple.com/en-us/102149) | Page dated 20 March 2025 | SIP protects system locations and limits root; the command is named only in search snippets | Apple page for the protection. The command is unverified. |
| SQLCipher | C library, BSD-style licence | [sqlcipher](https://github.com/sqlcipher/sqlcipher); [licence](https://www.zetetic.net/sqlcipher/license/) | Releases 4.20.0 and 5.0.0-beta.1 appear in search snippets only (dates unverified); the GitHub releases section was empty | Whole-file encryption; passphrase through `PRAGMA key` or a raw key; `PRAGMA rekey`; attribution required in the app | README and licence page |
| `ssh-add` listing of loaded identities | OpenSSH client | [ssh-add, OpenBSD](https://man.openbsd.org/ssh-add) | Page footer: OpenBSD-current, 23 December 2026 | `-l` fingerprints, `-L` public keys, `-E` md5 or sha256, exit codes 0, 1 and 2 | Man page |
| fscrypt status | Linux tool, Apache-2.0 | [fscrypt](https://github.com/google/fscrypt) | No release shown on the page; the NEWS file was linked and not read | `fscrypt status [PATH]` shows a directory's policy, lock state and protectors; the examples run without sudo | README |
| dm-verity status | Linux kernel target | [dm-verity](https://docs.kernel.org/admin-guide/device-mapper/verity.html) | Kernel 7.4.0 page | Read-only target; status starts with V or C; FEC count | Kernel documentation |
| Finder Locked option | macOS feature | [Lock a file, Mac Help](https://support.apple.com/guide/mac-help/mchlp1342/mac) | Page carries a 2026 copyright; the version selector lists macOS 27 | Locked in Get Info; Trash prompt | Apple Mac Help page |

**Candidates considered and not added on this pass**

- macOS Keychain for item 16: no Apple reference was fetched in this pass, so item 16 keeps its keychain part as unverified.
- Syft (an SBOM generator): not researched. The reader side is items 4 and 34, and .NET SBOM writing already exists (`DotnetSolutionService`).
- Hayabusa and Chainsaw: Sigma-based log hunting, covered by item 8. Not researched here.

## Integrity

### 1. BLAKE3 digest

- **Status:** Missing. `ChecksumAlgorithm` has MD5, SHA-1, SHA-256 and SHA-512 only (`iTerminal.Application/Services/Checksums/ChecksumService.cs`).
- **Fits:** `ChecksumService` (the enum, `Algorithms`, `NameOf`) and the algorithm lists of `ChecksumDialog` and `HashManifestDialog`. .NET has no BLAKE3 type, so a maintained package or a port is needed. A BLAKE3 manifest does not verify with `sha256sum`, so it needs its own algorithm name.
- **Seen in:** the BLAKE3 README, which names CC0 1.0 or Apache-2.0 as the licence and points to the design paper and the C2SP specification ([BLAKE3](https://github.com/BLAKE3-team/BLAKE3)). Latest release 1.8.7 ([releases](https://github.com/BLAKE3-team/BLAKE3/releases)).
- **Not found:** `blake`, `blake3`.
- **Unverified:** the year of release 1.8.7 (the fetched page shows no year).

### 17. Known-good file set (NIST NSRL RDS)

- **Status:** Missing. Nothing holds a set of known file hashes, so no file can be marked as a catalogued, unmodified file.
- **Fits:** a read-only lookup over the hashes that `ChecksumService` computes, used by `HashManifestDialog` (verify) and `DuplicateFinderService` to label a row as in the set. A hit means the bytes match a catalogued file and nothing more: some entries are malicious tools, so the label is never "safe". The set is large, so it would be an on-demand data pack in the Whisper pattern (a pinned URL, with the size and SHA-256 checked by `VerifiedDownload`), if its terms allow it.
- **Seen in:** the NIST NSRL page, updated 31 July 2026. The Reference Data Set holds file fingerprints of known software, some of it malicious ([NSRL](https://www.nist.gov/itl/csd/secure-systems-and-applications/national-software-reference-library-nsrl)).
- **Not found:** `nsrl`, `known-good`, `known good`. (A grep for `known good` hits one code comment in `FolderCopyPipeline.cs` that is not a feature.)
- **Unverified:** the NSRL licence and terms (the redistribution policy was not read), the release signature, and the hash algorithms.

### 24. fs-verity status of a file (Linux)

- **Status:** Missing. Nothing reads the fs-verity state of a file, and no `FS_IOC_` call exists.
- **Fits:** a read-only row in `PropertiesDialog` (Ctrl+F12), read by `FS_IOC_MEASURE_VERITY` through the libc import pattern that `LinkService` and `FreedesktopTrash` use, on a background task. The row says "not enabled", or shows the digest and its algorithm: a fact about the disk, not a verdict on the file. Enabling verity writes a tree and can take a long time, so it needs a y/n in the footer or stays out.
- **Seen in:** the kernel fs-verity documentation, described for kernel 7.4.0-rc3. `FS_IOC_MEASURE_VERITY` returns the digest; `FS_IOC_READ_VERITY_METADATA` exists since Linux 5.12; ext4 and f2fs are supported from 5.4 and btrfs from 5.15. Without signatures it detects accidental corruption only ([fs-verity](https://docs.kernel.org/filesystems/fsverity.html)).
- **Not found:** `fs-verity`, `fsverity`, `merkle`, `FS_IOC_`, `\bverity\b`.
- **Unverified:** the ioctl numbers and structure layouts (not on the fetched page), and whether the ext4 requirement changed in later kernels.

### 28. Fuzzy hash for near-duplicate files

- **Status:** Missing. Duplicates are found by size and then by exact SHA-256 only (`DuplicateFinderService`), so a file that differs by a few bytes from another is never reported as related.
- **Fits:** a pure digest and difference function in `iConsole` (a new folder beside `iTerminal.Security`), and a "similar" mode in `DuplicateFinderService` that shows the score with the threshold it used. It must not feed `ChecksumService`, whose results are exact. The score is a hint about two files, never proof of a shared origin or of harm. `FuzzyMatcher` in `iConsole/Helper` is a text-completion matcher and is not this.
- **Seen in:** the TLSH repository ([trendmicro/tlsh](https://github.com/trendmicro/tlsh)). Its LICENSE file grants a choice of Apache License 2.0 or BSD 3-Clause ([LICENSE](https://raw.githubusercontent.com/trendmicro/tlsh/master/LICENSE)). The README says a digest needs at least 50 bytes, begins with `T1`, and that a difference score of 0 means almost identical.
- **Not found:** `tlsh`, `ssdeep`, `sdhash`, `fuzzy hash`, `locality sensitive`.
- **Unverified:** the TLSH release date (tag 5.0.2 is dated in a form that can be read two ways); a NuGet package `Tlsh.net` named by a search result, whose licence and upkeep are unchecked; ssdeep (not checked).

### 41. IMA measurement list status (Linux, read-only)

- **Status:** Missing. Nothing reads whether the kernel's Integrity Measurement Architecture is active or how many measurements it holds. No `securityfs` or `/sys/kernel/security` path is read.
- **Fits:** a read-only probe in `iTerminal.Application/Services/SystemInfo/LinuxSystemProbes.cs`, shown in the System Info dialog as present, not present, or needs a privilege. It runs as a background probe, as the other probes do.
- **Seen in:** the kernel's IMA export and delete page, marked 7.4.0-rc3 ([IMA measurements export and delete](https://docs.kernel.org/security/IMA-export-delete.html)). The measurements are exposed through `securityfs` in a binary and an ASCII form; writes need root and `CAP_SYS_ADMIN`. The kernel security index ([security index](https://docs.kernel.org/security/index.html)) links the template page.
- **Not found:** `securityfs`, `/sys/kernel/security`, `runtime_measurements`.
- **Unverified:** the file name `ascii_runtime_measurements` (from a secondary wiki, [Gentoo IMA wiki](https://wiki.gentoo.org/wiki/Integrity_Measurement_Architecture)); whether reading the list needs root; the line format.

### 36. Installed-file verification against the package record (`rpm --verify`, `debsums`)

- **Status:** Missing. Nothing compares an installed file with the package that owns it. `md5sums` matches only a comment on hash-manifest file names in `HashManifest.cs`.
- **Fits:** a read-only action on a package in the package manager dialog (Alt+F8), run through `PackageManagerProcess` (`iTerminal.Application/Services/PackageManager/PackageManagerProcess.cs`), and a line in Properties for a file that a package owns. The output lists each changed attribute as a fact. A changed file is not a verdict of compromise, so the dialog points to the file integrity monitor (security-tools 3.7) for that.
- **Seen in:** the debsums(1) manual page, from the Ubuntu 22.04 copy of debsums 3.0.2. It checks installed files against `/var/lib/dpkg/info/*.md5sums` and returns exit codes 0 to 3 and 255 ([debsums(1)](https://manpages.ubuntu.com/manpages/jammy/man1/debsums.1.html)). The rpm manual for rpm 6.1.0, dated 20 August 2026: verify compares size, digest, mode, file type, owner, group, time and capabilities, and prints a question mark when a test cannot run ([rpm(8)](https://rpm.org/docs/latest/man/rpm.8)).
- **Not found:** `debsums`, `rpm -V`, `rpm --verify`, `dpkg -V`.
- **Unverified:** the `rpm -Vp` form for a package file (not documented on the page); whether `dpkg --verify` is available to the apt service.

### 53. Structured comparison of archives and binaries (diffoscope)

- **Status:** Partly. A byte comparison (`BinaryDiffView`), a text diff (`FileDiffDialog`) and a folder comparison by name, size and date (`CompareFoldersDialog`) exist.
- **Still missing:** nothing unpacks an archive to compare its members, and nothing converts a binary (ELF, PE, class file or PDF) into readable form before comparing. The compare dialogs read no archive. Security-tools 3.7 proposes a folder comparison by hash, which is separate.
- **Fits:** a comparison service in `iTerminal.Application.Formats` for the in-app readers, or a diffoscope call installed on demand through `SystemToolRuntimeDependency`, as `RarRuntimeDependency` is. Either shows its result in `FileDiffDialog`. Unpacking is the risky part: it runs out of process with a time limit, uses the archive checks of security-tools 3.2 (paths that leave the folder, size ceilings), and never runs or opens what it unpacks.
- **Seen in:** the diffoscope project page, latest release 339 dated 13 November 2026, GPL-3.0-or-later. It unpacks archives recursively and converts binary formats such as ELF, PE and class files ([diffoscope](https://diffoscope.org/)).
- **Not found (for the missing part):** `diffoscope`, `reproducible`, `ArchiveCompare`.
- **Unverified:** the full format list (taken from the page summary); winget and Homebrew availability; the GPL means the tool runs as a separate program, which the maintainer should confirm against project policy.

### 112. dm-verity status of a block device (Linux, read-only)

- **Status:** Missing. Nothing reads a dm-verity target or its status. Low value for a file manager, because it reads a block device the user has mapped, not a file.
- **Fits:** a read-only status row in the disk manager (Alt+F9) or in `LinuxSystemProbes`, run through `IExternalProcessRunner` with a fixed argument list (`dmsetup status <name>`). The row shows the state as a fact.
- **Seen in:** the kernel dm-verity documentation, page for kernel 7.4.0. The target is read-only. The status line starts with V (every check so far passed) or C (a check failed), then the blocks corrected by forward error correction, or "-" when FEC is off. The kernel does not parse the on-disk header; a user-space tool such as `veritysetup` verifies it ([dm-verity](https://docs.kernel.org/admin-guide/device-mapper/verity.html)).
- **Not found:** `dmsetup`, `veritysetup`, `dm-verity`, `verity`.
- **Unverified:** the exact `dmsetup status` output for this target (the dmsetup manual was not read).

## Encryption and key material

### 2. Argon2id key derivation for `.enc` files

- **Status:** Missing. The file format has one key-derivation id, PBKDF2-HMAC-SHA256 (id 1), and the reader refuses any other id (`FileEncryptionService`, `iTerminal.Application/Services/Encryption/FileEncryptionService.cs`; the format table in `file-operations.md`).
- **Fits:** `FileEncryptionService`. A header that names a memory cost needs the same bounds as the iteration count (`MinIterations`, `MaxIterations`), or a hostile file could exhaust memory.
- **Seen in:** RFC 9106 (Informational, September 2021), which recommends Argon2id when the threat model is unknown, gives two parameter sets and recommends a 128-bit salt ([RFC 9106](https://www.rfc-editor.org/rfc/rfc9106)). The .NET 11 namespace lists `Rfc2898DeriveBytes` and no Argon2 type ([System.Security.Cryptography](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography?view=net-11.0)). Konscious.Security.Cryptography.Argon2 1.3.1 is MIT-licensed; its last release is dated 19 June 2024, so its upkeep must be checked before adoption ([NuGet](https://www.nuget.org/packages/Konscious.Security.Cryptography.Argon2)). A NuGet package is shipped, not downloaded.
- **Not found:** `argon`, `\bscrypt\b`. (The plain word `scrypt` matches only `IsCrypted` in the archive code.)
- **Related:** Argon2 verification of stored hashes is security-tools 3.5. That is a different use.

### 29. Encrypted folder drive (Cryptomator-style vault)

- **Status:** Missing. Encryption works per file (one `.enc` beside each file), so an encrypted folder cannot be browsed as a folder.
- **Fits:** a new URL scheme, following the checklist in `panels-and-drives.md` (the `Container` constant, a `Url` branch, a `ContentModelService.AddContentModel` case, a DI registration, `FolderUrlValidationModel.SupportedSchemes` and the Places page). The passphrase comes from a password-manager entry, never from a URL. The vault's key material and configuration sit in files inside the vault folder, not in `Settings`.
- **Seen in:** the Cryptomator security documentation. It describes file contents encrypted with AES-GCM in 32 KiB chunks, file names encrypted with AES-SIV using the parent directory's ID as associated data, and a configuration file named `vault.cryptomator`. The page names no format version and no licence ([Cryptomator vault](https://docs.cryptomator.org/security/vault/)).
- **Not found:** `cryptomator`, `masterkey`, `vault.cryptomator`, `\bSIV\b`, `vault://`, `gocryptfs`, `encfs`.
- **Unverified:** Cryptomator format 8 and the introduction of format 8 in Cryptomator 1.6.0 (from a search summary); the Cryptomator licence (not checked).

### 74. ML-KEM key encapsulation for file recipients (FIPS 203)

- **Status:** Missing. `.enc` files are passphrase-only, so there is no way to wrap a file key for a recipient's public key.
- **Fits:** a recipient mode in `FileEncryptionService`, with the decapsulation key kept in the password manager (`iTerminal.Infrastructure/Services/PasswordManager.cs`), never in `Settings`, a URL or a log line. The .NET 11 `MLKem` class is the platform API, and its `IsSupported` depends on the platform, so a fallback or a hybrid is the maintainer's choice. The format needs a version change and the same bounds as item 2. ML-DSA signatures are in `SignatureService`, and ML-KEM is a different primitive.
- **Seen in:** NIST FIPS 203, final, dated 13 August 2024, which specifies ML-KEM-512, ML-KEM-768 and ML-KEM-1024 for key generation, encapsulation and decapsulation ([FIPS 203](https://csrc.nist.gov/pubs/fips/203/final)). The Microsoft Learn `MLKem` reference, updated 1 July 2026, says `IsSupported` reports platform support ([MLKem](https://learn.microsoft.com/dotnet/api/system.security.cryptography.mlkem)). The age specification (item 75) names a hybrid recipient type with ML-KEM-768 and X25519.
- **Not found:** `mlkem`, `ml-kem`, `kyber`, `encapsulat`.
- **Unverified:** a planning note dated 17 November 2025 that the FIPS 203 page links (not read); whether `IsSupported` is true on each target platform (not run).

### 75. age file header reader

- **Status:** Missing. Nothing reads the text header of an `.age` file, so its recipient types are not shown.
- **Fits:** a pure parser in `iConsole` for the version line, the recipient stanzas and the closing MAC line, with an F3 view for `.age` files. The parser lists the type of each stanza and does not decrypt. A stanza of a type it does not know is listed as unknown, because the specification says clients ignore those. Decryption stays with an external `age` program under the runtime-dependency pattern (security-tools 3.4).
- **Seen in:** the C2SP age specification. It describes a text header that begins with a version line, has one or more recipient stanzas that start with an arrow, and ends with a MAC line, followed by the binary payload ([C2SP age](https://github.com/C2SP/C2SP/blob/main/age.md)). The page names five native recipient types (X25519, scrypt, p256tag, MLKEM768-X25519 and mlkem768p256tag) and says that a client ignores a stanza it does not recognise. It shows no date or revision.
- **Not found:** `age-encryption`, `X25519` (the only hit is a name in `OpenPgpSignatureReader`), `\bscrypt\b`.
- **Unverified:** the exact stanza encoding and payload layout (taken from a summary, not the grammar); the revision date.

### 90. ChaCha20-Poly1305 as a second cipher for `.enc` files

- **Status:** Missing. `FileEncryptionService` writes and reads AES-256-GCM only (cipher id 1 in the header), so no file can use the second AEAD.
- **Fits:** `FileEncryptionService` (its `AesGcm` uses), with a cipher id in the header beside the KDF id. Existing `.enc` files stay readable as AES-256-GCM. The gain is interoperability and speed on hardware without AES acceleration; it is not stronger than AES-256-GCM. The format change needs an update to `file-operations.md`.
- **Seen in:** RFC 8439, "ChaCha20 and Poly1305 for IETF Protocols" (June 2018, Informational): the AEAD with a 256-bit key, a 96-bit nonce and a 128-bit tag ([RFC 8439](https://www.rfc-editor.org/rfc/rfc8439)). The .NET 11 `ChaCha20Poly1305` class (updated 1 July 2026) has `Encrypt`, `Decrypt` and an `IsSupported` property that depends on the platform ([ChaCha20Poly1305](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.chacha20poly1305)).
- **Not found:** `ChaCha`, `Poly1305`, `XChaCha`, `libsodium`.
- **Unverified:** the value of `IsSupported` on Windows and Linux; XChaCha20 (not researched).

### 109. Encrypted SQLite database (SQLCipher)

- **Status:** Missing. The app's SQLite files are plain: the main database (settings, caches and the vault index) and the password store (`passwords.sqlite`, security-tools section 2). The password store seals its keys under the Data Protection keys (item 16), but the file itself is not encrypted.
- **Fits:** an option for the password store (`iTerminal.Infrastructure/Services/PasswordManager.cs`), or for the main database through its SQLite provider. Either needs a provider build that includes SQLCipher, and its package name is unverified. The key (a passphrase or a raw key) comes from the vault or the Data Protection keys, never from `Settings`, a URL or a command line. `PRAGMA key` must be the first operation after the file is opened. The main database is rebuilt when the model changes (`CLAUDE.md`), so the schema-stamp rule still applies to any change there.
- **Seen in:** the SQLCipher README on GitHub. It says that all data in the file is encrypted, that the cipher is AES-256 in CBC mode with HMAC for tamper detection, that a passphrase is turned into a key with PBKDF2, and that `PRAGMA key`, `PRAGMA rekey` and `sqlite3_key` set and change the key ([sqlcipher](https://github.com/sqlcipher/sqlcipher)). The Community Edition licence is BSD-style and requires the attribution to be given in the app ([licence](https://www.zetetic.net/sqlcipher/license/)).
- **Not found:** `sqlcipher`, `PRAGMA key`, `sqlite3_key`, `rekey`.
- **Unverified:** whether the Community licence allows commercial use (the page refers to the full text, which was not read); the dates of 4.20.0 and 5.0.0-beta.1 (search snippets); the .NET provider package that carries SQLCipher (not checked).

### 111. Linux per-directory encryption status (fscrypt)

- **Status:** Missing. Nothing reads fscrypt policies or lock state.
- **Fits:** a read-only Linux row in `PropertiesDialog` for a folder, from `fscrypt status PATH` run through `IExternalProcessRunner` with a fixed argument list (the path after `--`). The row shows the policy, the lock state and the protectors as facts. A folder with no fscrypt policy reads "not encrypted with fscrypt". The tool comes from the system package manager through `SystemToolRuntimeDependency`. Unlock and lock are not offered.
- **Seen in:** the fscrypt README on GitHub, Apache-2.0. It lists `status [PATH]` ("gets detailed info about filesystems or paths"), `setup`, `encrypt`, `unlock`, `lock`, `purge` and `metadata`, and its status examples run without sudo ([fscrypt](https://github.com/google/fscrypt)). The README says the project is not an official Google product.
- **Not found:** `fscrypt`.
- **Unverified:** the release version and date (the page shows no release entry; the NEWS file was not read); whether `status` needs root on common file systems; the package name per distribution.

## Signatures and provenance

### 6. C2PA content credentials viewer

- **Status:** Missing. There is no manifest reader. The word "manifest" in the code refers to hash manifests only.
- **Fits:** a read-only viewer for the image types the reader supports, placed in `iConsole` if a managed reader exists, or in `iTerminal.Application` for a native one. The reference implementation is Rust. A .NET build would call its C interface, a native library, which is either shipped or installed on demand under the runtime-dependency pattern. A verdict must say that a signature is valid for its issuer; whether to trust the issuer is the user's decision.
- **Seen in:** the c2pa-rs README, dual-licensed MIT or Apache-2.0, which names version 2.4 of the C2PA specification and says the library reads and validates manifests ([c2pa-rs](https://github.com/contentauth/c2pa-rs)). The latest release on the page is the C interface, c2pa-c-ffi v0.92.2, published 16 November 2026 by the page's release notes ([releases](https://github.com/contentauth/c2pa-rs/releases)).
- **Not found:** `c2pa`, `jumbf`, `content credential`, `provenance`.
- **Unverified:** the crate version 0.90.17 (search snippet); the image types the reader supports (not listed in the README).

### 9. in-toto attestation check

- **Status:** Missing. Nothing reads an attestation (a `Statement` with `subject` digests and a `predicateType`), and no subject digest is compared with a file.
- **Fits:** a pure JSON reader in `iConsole` for the statement; a subject check in `iTerminal.Application/Services/Checksums` that uses `ChecksumService` for the file's SHA-256; and an F3 viewer that recognises a statement by its `_type` field. A matching digest says the file is the one the statement names, and nothing about whether the builder is trusted. The verdict says so. Checking the envelope's signature is a separate step.
- **Seen in:** the in-toto Attestation Framework repository, which describes a format specification with maintainer-vetted predicates, says it is still under development, and names bindings for Go, Python, Rust and Java ([in-toto/attestation](https://github.com/in-toto/attestation)). Latest release v1.2.0 ([releases](https://github.com/in-toto/attestation/releases)); the v1.1.0 notes give the statement type `https://in-toto.io/Statement/v1`. A search snippet says SLSA provenance is one of the predicate types ([SLSA blog](https://slsa.dev/blog/2023/05/in-toto-and-slsa)).
- **Not found:** `in-toto`, `intoto`, `slsa`, `attestation`, `provenance`. `cosign` and `sigstore` match only the publisher-signature code, which reports them as not checked.
- **Unverified:** the year of v1.2.0; the repository licence; the SLSA predicate link (search snippet).

### 10. Git tag signatures and the signing key

- **Status:** Partly. The `%G?` status letter is read in the git client's log (`iTerminal.Infrastructure/Services/Git/GitService.cs`) and in the commit entries of the `git://` drive (`iTerminal.Application/Services/Git/GitDriveService.cs`). The signer name (`%GS`) is read too, and `GitCommit.Signer` carries it (`iTerminal.Domain/Model/Git/GitCommit.cs`).
- **Still missing:** tag signatures (`verify-tag`), the signing key (`%GK`), its fingerprint (`%GF`) and the trust level (`%GT`). Whether git runs its verifier once for each signed commit, which costs time on a long log, is unverified.
- **Fits:** the format string in `GitDriveService` and a field on the model. A letter `G` says the signature checks against a key in the user's keyring; it does not say the key is trusted, which is the rule that publisher signatures already follow.
- **Seen in:** the git pretty-formats manual, for Git 2.54.0, which says the text is unchanged through 2.56.1 ([pretty-formats](https://git-scm.com/docs/pretty-formats)). `%G?` prints one letter: G good, B bad, U good with unknown validity, X good but expired, Y good made by an expired key, R good made by a revoked key, E cannot be checked, N no signature. `%GS` is the signer, `%GK` the key, `%GF` the fingerprint, `%GT` the trust level and `%GG` the raw verifier output.
- **Not found (for the missing part):** `verify-tag`, `%GK`, `%GF`, `gitsign`, `gpgsig`.
- **Unverified:** whether SSH-signed commits give the same letters; the cost of the verifier on a long log.

### 11. PDF signature inspector

- **Status:** Partly. `PdfSignatureReader` (`iTerminal.Application.Formats/Pdf/PdfSignatureReader.cs`) finds the `/ByteRange` and the signature dictionaries, checks whether the signed bytes still match, and checks the signer's chain with revocation off (`NoCheck`, line 298). The F3 viewer shows a "Digital signatures" section.
- **Still missing:** the PAdES profile, a revocation check, and the signer's trust decision (`file-operations.md`).
- **Fits:** extensions of `PdfSignatureReader`. A listed signature stays a fact about the file, never a verdict that it is valid.
- **Seen in:** ETSI EN 319 142-1, the PAdES part 1 baseline, version 1.2.1 dated 2024 according to search results ([ETSI EN 319 142-1](https://www.etsi.org/deliver/etsi_en/319100_319199/31914201/01.02.01_60/en_31914201v010201p.pdf)). The PDF did not read as text.
- **Unverified:** every PAdES detail (the PDF could not be read). A search snippet says the signature dictionary holds `Filter`, `SubFilter`, `ByteRange` and `Contents` (unverified).

### 33. SSHSIG signature check (`ssh-keygen -Y`)

- **Status:** Missing. No verifier reads an armoured `-----BEGIN SSH SIGNATURE-----` block. `PublisherSignatureService.PickTool` names gpg, minisign and Sigstore, and reads the head of a `.sig` file only to tell this program's own format from the others.
- **Fits:** a new `PublisherTool` value, chosen in `PickTool` by the armour line and run through `IExternalProcessRunner` with a fixed argument list. It is checked against an allowed-signers file the user names. The key is never taken from beside the signed file, as `file-operations.md` requires. A check that does not identify the signer says so in its verdict.
- **Seen in:** the OpenSSH `PROTOCOL.sshsig`, revision 1.5 as read on GitHub, with the OpenBSD tag dated 10 October 2026 ([PROTOCOL.sshsig](https://github.com/openssh/openssh-portable/blob/master/PROTOCOL.sshsig)). It defines the armour lines, a blob that starts with the magic `SSHSIG`, a version that a verifier must reject when it is newer than it supports, the signer's key, a namespace, a reserved field, a hash name (sha256 or sha512) and the signature. The signed data wraps the magic, namespace, reserved field, hash name and message hash.
- **Not found:** `sshsig`, `SSH SIGNATURE`, `allowed_signers`, `ssh-keygen`.
- **Unverified:** the `ssh-keygen -Y verify` arguments and the `check-novalidate` variant (from a search summary; the man page was not read); how a `.sig` in this format is reported today (not run).

### 38. Sigstore bundle check (offline)

- **Status:** Missing. A `.bundle` file is routed to `PublisherTool.Sigstore`, and `VerifyOneAsync` returns Unchecked for it. Nothing reads a bundle's certificate, log entry or timestamp. Security-tools section 2 lists `.bundle` among the checked formats, but the code reports it as not checked; that row needs correction in security-tools.md, which this pass did not edit.
- **Fits:** a verifier in `iTerminal.Application/Services/Checksums`, behind the existing Sigstore branch, which compares the bundle's signed digest with the file's SHA-256. The trusted roots and the expected signer identity come from a file the user sets, never from the bundle or a URL. A verdict names the identity that matched.
- **Seen in:** the Sigstore bundle format page, version 0.3.2 dated 14 January 2025 ([bundle](https://docs.sigstore.dev/about/bundle/)). The verification material holds a certificate or key hint, log entries and RFC 3161 timestamps. The content is a message signature or one DSSE envelope signature. A log entry holds an inclusion promise or an inclusion proof with a checkpoint. The page describes no offline procedure.
- **Not found:** `rekor`, `fulcio`, `inclusion proof`. `sigstore` and `cosign` match only the Unchecked branch and its label.
- **Unverified:** whether an offline check is possible (the protobuf schema and the checkpoint rules come from search summaries); the Rekor v2 and cosign version notes.

### 39. signify check for signed checksum lists

- **Status:** Missing. `PublisherTool` names gpg, minisign and Sigstore only (`iTerminal.Application/Services/Checksums/PublisherSignatureService.cs`). Nothing runs `signify` on a signed `SHA256` list.
- **Fits:** a new `PublisherTool` value, chosen in `PickTool` from the signature file's form, run through `IExternalProcessRunner` with a fixed argument list (`-C`, `-p`, `-x`, then the file). The public key comes from a key file the user names, never from beside the signed file. The tool is installed through `SystemToolRuntimeDependency`, as `RarRuntimeDependency` is.
- **Seen in:** the OpenBSD signify manual page, dated 16 July 2026 by its footer ([signify](https://man.openbsd.org/signify)). `-C` verifies a signed list and then each file it names; `-V` verifies a message against its signature; `-p` names the public key; `-x` names the signature file; exit status 0 means success. The portable project repeats the usage, is ISC-licensed and shows no release ([aperezdc/signify](https://github.com/aperezdc/signify)).
- **Not found:** `signify`.
- **Unverified:** the Debian and Ubuntu package name `signify-openbsd` (search summary, [signify-openbsd](https://manpages.debian.org/signify-openbsd)); the latest release of the portable project; the verifier's arguments, read on the man page and not run.

### 49. PKCS #11 signing with a key that stays on a token

- **Status:** Partly. Windows Authenticode signing selects a certificate from `Cert:\CurrentUser\My` by thumbprint (`iTerminal.Application/Services/Signing/SignatureService.cs`), so a certificate that the Windows store holds can sign. Whether a smart-card certificate appears there was not tested. PEM signing reads a key file that the user names.
- **Still missing:** no PKCS #11 module is loaded, and there is no path on Linux or macOS. A key that cannot leave a hardware token cannot sign for the in-process `.sig` format or for a publisher check, and the PIN is not handled anywhere.
- **Fits:** an `I*Service` in `iTerminal.Application/Services/Signing` that loads a module the user names (not shipped), opens a session, asks for the PIN through the password prompt, holds it in memory only, and signs the SHA-256 of the file with the token's key. The result has the shape that the verifier already checks. A module installed on demand follows the runtime-dependency pattern; one the user installed needs none.
- **Seen in:** the PKCS #11 Base Specification Version 3.0, an OASIS Standard dated 15 June 2020. It defines `C_Sign` and `C_Verify` and the user types for login and the private-key object ([PKCS #11 3.0](https://docs.oasis-open.org/pkcs11/pkcs11-base/v3.0/pkcs11-base-v3.0.html)).
- **Not found:** `pkcs11`, `C_Sign`, `CKA_`, `smart card`, `SmartCard`, `\bpiv\b`, `hardware token`.
- **Unverified:** the status of version 3.2 (the committee specification PDF did not read as text, [PKCS #11 3.2 CS01](https://docs.oasis-open.org/pkcs11/pkcs11-spec/v3.2/cs01/pkcs11-spec-v3.2-cs01.pdf)); the Windows store's handling of token certificates.

### 50. macOS code signature and Gatekeeper status (read-only)

- **Status:** Partly. The Mach-O reader sets `Signed` when the code-signature load command (0x1D, `iTerminal.Application.Formats/Executables/MachOAnalyzer.cs`, line 153) is present, and the analysis result carries the flag. `FileOriginService` reads `com.apple.quarantine`, which Properties shows.
- **Still missing:** no check that a signature is valid (`codesign` verify), and no Gatekeeper assessment (`spctl`). The presence flag is a fact about the file, not a valid signature. Terms `\bcodesign\b`, `spctl`, `gatekeeper` and `notariz` match nothing; the Authenticode code is Windows only.
- **Fits:** a macOS-only, read-only check through `IExternalProcessRunner` with a fixed argument list (a `codesign` verify call, then `spctl` for an app bundle), on a background task, with a row in Properties beside the quarantine row. The row shows the tool's own words and names the tool.
- **Seen in:** Apple's archived Code Signing Guide, the section on examining a code signature, which gives `codesign -v` as the check and a deep option for nested code. The guide is dated 2016 ([Code Signing Guide](https://developer.apple.com/library/archive/documentation/Security/Conceptual/CodeSigningGuide/Procedures/Procedures.html)). Apple's Gatekeeper page, published 19 December 2024, says downloaded software needs a Developer ID signature or an App Store origin, notarization and no change since signing ([Gatekeeper](https://support.apple.com/guide/security/gatekeeper-and-runtime-protection-sec5599b66df/web)).
- **Unverified:** the current `codesign` and `spctl` options (the official man pages did not load; the `--strict` option comes from an unofficial 2011 mirror, [codesign mirror](https://keith.github.io/xcode-man-pages/codesign.1.html)); whether `spctl --assess` needs an app bundle.

### 52. RPM package signature check (`rpmkeys --checksig`)

- **Status:** Missing. Nothing checks the digests and signatures of a `.rpm` file. Terms `rpmkeys`, `rpm -K`, `debsig`, `dpkg-sig` match nothing; the term `checksig` matches only `CheckSignature` methods in the timestamp and PDF code, which are not rpm calls.
- **Fits:** a read-only action on a `.rpm` file, from Properties (Ctrl+F12) or the package manager dialog, through `PackageManagerProcess` with a fixed argument list. The keys come from the RPM database, which the user fills with the import command, and never from beside the package, as `file-operations.md` requires for publisher keys. The verdict is rpm's own OK or NOT OK, with its per-class letters. The `.deb` case is item 102.
- **Seen in:** the rpmkeys(8) page for RPM 6.1.0, dated 20 August 2026. `--checksig` checks the digests and signatures in a package file; each class prints in lower case when it passes and in upper case when it fails; an expired signature, or one with a legacy algorithm, is ignored unless no trusted signature remains. `--import` takes ASCII-armoured keys ([rpmkeys](https://rpm.org/docs/6.1.x/man/rpmkeys.8)).
- **Unverified:** the exact argument form (not run); the default `%_pkgverify_level` macro (not read); the rpm licence (not read).

### 65. Online transparency-log lookup (Rekor)

- **Status:** Missing. Nothing asks a public transparency log whether an artifact was logged. `PublisherSignatureService` reads a `.bundle` file offline and reports sigstore as found and not checked.
- **Fits:** an opt-in lookup beside the publisher-signature result, run on a background task. Only the SHA-256 of the file is sent, after a y/n in the footer that names the request, as the VirusTotal lookup does (security-tools section 2). The lookup is two calls: a search by hash returns entry IDs, and a fetch by ID returns the entry. The result is a fact ("logged, with its index"), not a verdict on the file. Tests replace the network with a sandbox service.
- **Seen in:** the Rekor OpenAPI file. It lists the search at `/api/v1/index/retrieve` (POST, with a hash field, returning entry IDs) and the entry fetch at `/api/v1/log/entries/{entryUUID}` ([openapi](https://raw.githubusercontent.com/sigstore/rekor/main/openapi.yaml)). The README gives the Apache-2.0 licence ([Rekor](https://github.com/sigstore/rekor)). The release record shows v1.6.5, published 22 November 2026 ([release API](https://api.github.com/repos/sigstore/rekor/releases/latest)).
- **Not found:** `rekor`, `index/retrieve`, `transparency log`, `log/entries`.
- **Unverified:** the address of the public instance and its rate limits; the content of an entry; what a hash query reveals to the log operator.

### 91. SLH-DSA signatures (FIPS 205) beside ML-DSA

- **Status:** Missing. The in-process `.sig` format takes ML-DSA (in `SignatureService`), and no code names an SLH-DSA scheme.
- **Fits:** a further algorithm branch in `iTerminal.Application/Services/Signing/SignatureService.cs`, using the PEM handling that ML-DSA already added, with the result types beside it.
- **Seen in:** NIST FIPS 205, "Stateless Hash-Based Digital Signature Standard", published 13 August 2024, DOI 10.6028/NIST.FIPS.205 ([FIPS 205](https://csrc.nist.gov/pubs/fips/205/final)). The page names no parameter sets and gives no signature sizes. The stateful scheme in SP 800-208 is a different standard and is out of scope.
- **Not found:** `SlhDsa`, `SLH-DSA`, `SPHINCS`, `FIPS 205`.
- **Unverified:** whether .NET 11 has an SLH-DSA class and whether it is supported on each target; the signature sizes (a search summary says they are large).

### 101. OpenSSF model signing check for model folders

- **Status:** Missing. Nothing checks a signature or a file manifest on a model folder, so the model files of items 94 and 95 are read without a provenance check. Terms `model-signing`, `model_signing`, `model transparency` and `\boms\b` match nothing; the only `model.sign` hit is `ViewModel.Sign(` in `ProtectDialogs.cs`.
- **Fits:** a pure manifest check in `iTerminal.Security`. It reads the detached signature bundle that item 38 would read, and compares each file's digest with the manifest, one fact per file. A verdict says that the files match the manifest and which signer the bundle names. It does not say that the signer is trusted. The reference implementation is a Python package, and the installation rule in `runtime-dependencies.md` names system package managers only, so a pip route is a decision for the maintainer.
- **Seen in:** the OpenSSF Model Signing specification README. It describes a detached signature in the Sigstore bundle format, holding a DSSE envelope with an in-toto statement and a manifest of file hashes (SHA-256 by default, or BLAKE2b). It accepts bare keys, PKI chains and keyless signing, and names Apache-2.0 for the source and the Community Specification License 1.0 for the specifications ([model-signing-spec](https://raw.githubusercontent.com/ossf/model-signing-spec/main/README.md)). The release record of the model-transparency project shows v1.1.1, published 10 October 2025 ([release record](https://api.github.com/repos/sigstore/model-transparency/releases/latest)).
- **Not found:** `model-signing`, `model_signing`, `model transparency`, `\boms\b`.
- **Unverified:** the date of the specification (the README gives only a 2024 copyright notice); the licence of the model-transparency repository.

### 102. Debian package signature check (`debsig-verify`)

- **Status:** Missing. Nothing checks the origin signature of a `.deb` file. Terms `debsig`, `dpkg-sig`, `origin signature` and `dpkg-deb` match nothing. Item 52 covers `.rpm` packages only.
- **Fits:** a read-only action on a `.deb` file beside the rpm check, through `IExternalProcessRunner` with a fixed argument list. The tool is installed by the system package manager through `SystemToolRuntimeDependency`, as `RarRuntimeDependency` is. The policies and keyrings are the system's own (`/etc/debsig/policies/` and `/usr/share/debsig/keyrings/`), and a key is never taken from beside the package. Each exit code becomes a sentence: success, no origin signature, no matching policy, no policy passed, or verification failed.
- **Seen in:** the `debsig-verify(1)` manual page, version 0.35 in the unstable suite, with its source last updated 18 September 2026. The policy's origin must match the key ID of the origin signature; the exit codes are 0, 1 and 10 to 14 ([debsig-verify(1)](https://manpages.debian.org/unstable/debsig-verify/debsig-verify.1.en.html)).
- **Unverified:** the licence of debsig-verify (not read); whether the package is in the apt repositories of the target distributions (not checked).

### 27. TUF signed metadata for self-update

- **Status:** Partly. A self-update downloads the release's `.msi` or portable archive, checks it against the `sha256` digest that GitHub records, and checks the Authenticode signature of the MSI (`iTerminal.Application/Services/Updates/AuthenticodeVerifier.cs`, `iTerminal.Infrastructure/Services/Updates/UpdateService.cs`; `runtime-dependencies.md`, Self-update). Linux portable copies are checked by SHA-256 only.
- **Still missing:** signed metadata for the release, signed by a key separate from the GitHub account, with expiry times, version numbers and a rollback check, so that one compromised account cannot change a file and its digest together.
- **Fits:** an `IUpdateMetadataVerifier` in `iTerminal.Application/Services/Updates`, run by the update check before a download, with the trusted root key carried in the installer and never in `Settings` or a URL. Systems other than Windows get only a notice today, so the first effect is on Windows.
- **Seen in:** the TUF specification, version 1.0.37, last modified 8 October 2026. It names four top-level roles (root, targets, snapshot and timestamp) and an optional mirrors role ([TUF specification](https://theupdateframework.github.io/specification/latest/)).
- **Not found (for the missing part):** `\btuf\b`, `update framework`, `root.json`, `targets.json`, `snapshot.json`, `timestamp.json`.
- **Unverified:** the description of the timestamp key as an online key re-signed on a schedule (search summary only).

## Inventory and packages

### 4. CycloneDX SBOM reader

- **Status:** Partly. `SbomSummary` (`iTerminal.Application.Formats/Sbom/SbomSummary.cs`) reads CycloneDX JSON files named `.cdx.json` or `.bom.json` and lists their components, and the F3 viewer reaches it through `FileToTextConverterService`. The .NET SBOM writer (`iTerminal.Infrastructure/Services/Dotnet/DotnetSolutionService.cs`) writes CycloneDX as XML or JSON, so the writer's output gives the reader test data.
- **Still missing:** the XML form of CycloneDX, and the hand-over of the component list to the package check of security-tools 3.6.
- **Fits:** an XML branch in the same reader, and the component list as an input to the package check.
- **Seen in:** the CycloneDX overview, which names JSON, XML and Protocol Buffers as its formats and gives version 1.7 ([overview](https://cyclonedx.org/specification/overview/)). Version 1.7 was released on 21 October 2025 ([announcement](https://cyclonedx.org/news/cyclonedx-v1.7-released)). The latest tag on the specification repository is 1.7.2, dated 17 September ([releases](https://github.com/CycloneDX/specification/releases/latest)).
- **Unverified:** the year of tag 1.7.2 (no year on the fetched page); the licence of the specification (none named on the fetched pages).

### 34. SPDX document reader

- **Status:** Partly. The same reader reads SPDX 2.x JSON (a `spdxVersion` key, `.spdx.json`) and the SPDX tag-value form (`.spdx`). An SPDX 3.x JSON-LD document has no `spdxVersion` key, so `Summarize` throws a `FormatException` for it.
- **Still missing:** SPDX 3.x. The reader must read the version first, because SPDX 2.x and 3.x are different models.
- **Fits:** an SPDX 3.x branch in `SbomSummary`, and the component list as an input to the package check of security-tools 3.6.
- **Seen in:** the SPDX 3.0.1 specification introduction, which describes SPDX as a data exchange format and lists the model's profiles (Core, Software, Security, Licensing, Dataset, AI, Build, Lite and Extension) ([SPDX 3.0.1](https://spdx.github.io/spdx-spec/v3.0.1/front/introduction)). The releases page marks 3.0.1 as Latest and lists v3.1-RC1 as a pre-release ([releases](https://github.com/spdx/spdx-spec/releases)).
- **Unverified:** the serialisations (JSON-LD comes from a search summary); the years of 3.0.1 and v3.1-RC1; whether 3.1 is final, since only the pre-release is on the page.

### 66. Read-only host query (SQL over operating-system tables, osquery)

- **Status:** Missing. Nothing exposes running processes, listening sockets, accounts or loaded modules as tables that can be queried in one place. `SqliteViewerDialog` and `SqlQueryArray` query SQLite files, not the host. Terms `osquery` and `osqueryi` are not found.
- **Fits:** a read-only probe through `IExternalProcessRunner` that runs `osqueryi` with a fixed, SELECT-only query chosen from a list built into the app, with the rows shown in the grid of `SqliteViewerDialog`. The program comes from `SystemToolRuntimeDependency` through `SystemPackageInstallPlan`, once the package name for each manager is checked. A table that needs a column (the `file` table, for example) must name it, because without one the query walks every mounted file system.
- **Seen in:** the osquery README on GitHub, which lists Linux, macOS and Windows and describes the operating system as a relational database ([osquery](https://github.com/osquery/osquery)). The SQL introduction on the stable documentation: statements are in practice SELECT; INSERT, UPDATE, DELETE and ALTER are accepted but do nothing on the built-in tables; some tables need a column condition ([SQL introduction](https://osquery.readthedocs.io/en/stable/introduction/sql/)). Release 5.24.1, published 29 October 2026 ([release API](https://api.github.com/repos/osquery/osquery/releases/latest)).
- **Unverified:** the licence. The GitHub licence entry reads "Other", and the LICENSE file says contributions are Apache-2.0 or GPL-2.0-only ([licence API](https://api.github.com/repos/osquery/osquery/license)), so the licence of a distributed binary is not settled. Package names per manager, table stability across releases, and the stable documentation's version (it names none).

### 71. APK signing-scheme reader (the v2, v3 and v4 blocks)

- **Status:** Missing. No reader for the APK signing block. APK files are handled as ZIP archives (`iTerminal.Infrastructure/Services/Archives/ArchiveDriveService.cs`), so the signing scheme of a package is never shown. Terms `APK Sig Block`, `0x7109871a`, `SigningBlock`, `AndroidManifest` and `classes.dex` match nothing. The word `apk` matches only the Alpine package-manager name in `SystemPackageInstallPlan`.
- **Fits:** a pure reader in `iTerminal.Application.Formats/Services`, beside the ZIP handling. It finds the signing block before the central directory by its 16-byte magic, lists the block IDs, and reports which schemes are present as facts ("v2 block present, no v3 block"). A v4 signature is in a separate `.idsig` file beside the package, so the reader looks there too. Checking the digests is a separate step, and the verdict says "present", not "valid".
- **Seen in:** the Android APK signature scheme v2 page. The signing block sits directly before the ZIP central directory, the 16-byte magic is "APK Sig Block 42", the v2 block ID is 0x7109871a, and an APK needs a v1 (JAR) signature to install on Android 6.0 and older ([APK v2](https://source.android.com/docs/security/features/apksigning/v2)). The v3 page, which gives the v3 block ID and describes v4 as a separate `.idsig` file, was seen only in a search snippet ([APK v3](https://source.android.com/docs/security/apksigning/v3)).
- **Unverified:** the v3 and v4 block layouts (search snippet only); the layout of the ID-value pairs inside the block; how a v1-only package is recognised.

## Vulnerability data and triage

### 25. SARIF results reader

- **Status:** Missing. Nothing reads or writes SARIF, so the findings of a scanner (the secret scanner, item 87, and the image scan, item 14) have no shared shape.
- **Fits:** a JSON reader in `iConsole` for `runs` and `results` (rule ID, level, message and locations), an F3 viewer for `*.sarif` and `*.sarif.json`, and a Markdown export through the shared report writer (security-tools 3.9). A result is one tool's finding and is shown in that tool's words, never as a verdict. The reader follows the errata: a region needs a line, character or byte offset, and a relative location has no leading slash.
- **Seen in:** the SARIF 2.1.0 Errata 01 (OASIS, 28 August 2023), which lists the corrections to the 2.1.0 standard and says the errata do not change its conformance requirements ([errata 01](https://docs.oasis-open.org/sarif/sarif/v2.1.0/errata01/sarif-v2.1.0-errata01.html)). The OASIS approval date and the IANA media type `application/sarif+json` come from a search summary ([IANA media types](https://www.iana.org/assignments/media-types/application/sarif+json)).
- **Not found:** `sarif`, `ruleId`, `static analysis result`.
- **Unverified:** the OASIS approval date (27 March 2020, search summary); the IANA entry; the licence of the errata.

### 26. OpenVEX statement reader

- **Status:** Missing. Nothing reads a VEX document, so a package or image report cannot say whether a listed vulnerability affects the product.
- **Fits:** a JSON reader in `iConsole`, beside the CycloneDX reader (item 4), that shows for each statement its product, vulnerability and status, with the author named. A statement is the publisher's claim, not a finding by iTerminal, and the verdict says so (security-tools section 5, rule 9).
- **Seen in:** the OpenVEX specification repository, which says the specification is a draft, is licensed CC0-1.0, uses the JSON-LD context `https://openvex.dev/ns/v0.2.0`, and shows the status `fixed` in its example ([openvex/spec](https://github.com/openvex/spec)). The page shows no release tag.
- **Not found:** `openvex`, `\bvex\b`, `exploitability`, `csaf`.
- **Unverified:** the other status values, for example `not_affected` (the status list was not reached); a search summary says go-vex v0.2.5 implements v0.2.0 and that Trivy and Grype accept OpenVEX files.

### 48. STIX 2.1 indicator reader

- **Status:** Missing. Nothing reads a STIX bundle, so a list of shared indicators cannot be matched against the SHA-256 of a file.
- **Fits:** a parser in `iTerminal.Application.Formats`, beside the CycloneDX, SPDX and SARIF readers (items 4, 34 and 25), that reads the indicator objects and the `hashes` of file observables. The file's digest comes from `ChecksumService`. A hit is shown as a hint that names the indicator and its source, never as a verdict. A TAXII feed is a network call and is outside this item.
- **Seen in:** the STIX 2.1 specification, an OASIS Standard incorporating draft 01 of Errata 01, dated 2 April 2025. Indicators are STIX domain objects, bundles wrap objects, and a file's hashes are a table keyed by the algorithm name, with SHA-256 recommended ([STIX 2.1](https://docs.oasis-open.org/cti/stix/v2.1/stix-v2.1.html)). The copyright is OASIS Open's, with copying allowed when the notices are kept.
- **Not found:** `stix`, `indicator of compromise`, `threat intel`, `taxii`, `misp`, `\bioc\b`. The word `indicator` matches only UI controls.
- **Unverified:** the file-object section (the fetched text stopped before it); the approval of STIX 2.1 as an OASIS Standard on 10 June 2021 (search summary); whether STIX 2.2 is in progress.

### 64. Known-exploited vulnerability flag (CISA KEV feed)

- **Status:** Missing. No finding carries a signal for whether a vulnerability is known to be exploited. Terms `known_exploited`, `KEV`, `cisa`, `cveID` and `dateAdded` are not found.
- **Fits:** a data file in the data folder, read by a service in `iTerminal.Application/Services` and matched to findings by CVE ID. A match shows the listing date and the due date as facts, never a severity. The file changes whenever the catalogue does, so it cannot use the pinned size and hash of the Whisper pack (`VerifiedDownload`). A fetch is therefore a decision for the maintainer: for example, the git blob hash that the repository's API gives, or a signed copy. Any fetch is opt-in and sends no local data, and the file is checked against the repository's JSON schema before it is used.
- **Seen in:** the cisagov/kev-data repository, which states that the data is CC0 and mirrors the JSON and CSV files and a schema file, updated whenever the catalogue is ([kev-data](https://github.com/cisagov/kev-data)). The schema requires the top-level fields `catalogVersion`, `dateReleased`, `count` and `vulnerabilities`, and each entry's `cveID`, `vendorProject`, `product`, `vulnerabilityName`, `dateAdded`, `shortDescription`, `requiredAction` and `dueDate` ([schema](https://raw.githubusercontent.com/cisagov/kev-data/main/known_exploited_vulnerabilities_schema.json)). The latest commit is dated 28 November 2026 ([commits](https://api.github.com/repos/cisagov/kev-data/commits?per_page=1)).
- **Unverified:** whether every field of the mirror matches the cisa.gov feed (not compared); the catalogue's entry count (search results disagreed).

### 67. CVSS v4.0 vector reader and base score

- **Status:** Missing. No CVSS vector is read and no score is computed, so a finding from a scanner (items 14 and 25) or a known-exploited entry (item 64) cannot show the metrics behind its severity. Terms `cvss`, `CVSS:`, `base score`, `vector string` and `severity score` are not found.
- **Fits:** a pure parser and scorer in `iConsole` (or `iTerminal.Security`, beside the rules for other findings), used by the SARIF and image-scan views when a result names a vector, and shown as the metric list with its score. The base metrics are assigned by the publisher or an analyst, so the line must say whose values they are. Environmental values come from the user and are labelled as the user's.
- **Seen in:** the FIRST CVSS v4.0 specification, document version 1.2. Its version history gives 1 November 2023 for version 1.0, 9 November 2023 for 1.1 and 18 June 2024 for 1.2 ([CVSS v4.0](https://www.first.org/cvss/v4-0/specification-document)). The page gives the vector prefix `CVSS:4.0/`, eleven base metrics in three impact groups, and four metric groups (base, threat, environmental and supplemental).
- **Unverified:** the scoring formula and its lookup tables (the full text was not read); reference vectors for tests (a calculator seen in a search result was not used).

### 68. EPSS exploit-probability lookup

- **Status:** Missing. No finding carries an estimate of how likely a vulnerability is to be exploited. Terms `epss`, `exploit prediction` and `exploitability` are not found.
- **Fits:** a data source beside item 64, read by a service in `iTerminal.Application/Services`, matched by CVE ID and shown with its date as a fact ("estimated 30-day probability on this date"). Two routes exist, and the choice is the maintainer's: an opt-in request for the CVE IDs in a finding (only the IDs leave the machine), or a daily CSV that falls under the download decision of item 64. The number is a model's estimate and never a verdict on the machine.
- **Seen in:** the FIRST EPSS page. It says the model estimates the probability that a published CVE will be exploited in the wild within the next 30 days, gives scores from 0 to 1 with a percentile, says scores are published daily, and names a CSV download, an API and a GitHub repository ([EPSS](https://www.first.org/epss/)). The page names no licence for the data.
- **Unverified:** the current model version and date (a search summary gave version 4); the API address and its rate limits; the licence of the published data; a search summary says the model's operational details are not public (not fetched).

### 82. CVE JSON 5 record reader

- **Status:** Missing. Nothing reads a CVE record file, so a CVE ID in a finding (items 64 and 68) has no local description. Terms `cve-` with a number, `CveRecord`, `cvelist` and `cve record` are not found.
- **Fits:** a pure JSON reader in `iConsole` for the CVE JSON 5 fields (the description, the affected products and the metrics), shown in the F3 viewer for `CVE-*.json` files, and a lookup of a downloaded data pack by ID, under the runtime-dependency pattern. The text is the publisher's statement and is shown as such.
- **Seen in:** the cve-schema repository, which holds the CVE JSON 5 record format as a JSON Schema and says its main branch is the production version used by CVE Services ([cve-schema](https://github.com/CVEProject/cve-schema)). Its latest release is v5.2.0, published 29 October 2025, and the release record names no licence ([release record](https://api.github.com/repos/CVEProject/cve-schema/releases/latest)).
- **Unverified:** the licence of the schema; a conflict between the release record (5.2.0) and a search summary of the CVE Services page, which gives 5.1.1 as current ([CVE Services](https://cve.org/allresources/CveServices)). The release record is taken as the later source.

### 84. CSAF advisory reader (JSON)

- **Status:** Missing. Nothing reads a CSAF document, so a vendor advisory cannot be shown with its products and their status.
- **Fits:** a JSON reader in `iTerminal.Application.Formats`, beside the SARIF and OpenVEX readers (items 25 and 26). It shows the publisher and the tracking status of the document, and for each vulnerability its CVE identifier and the product statuses with the product names. The output names the publisher as the source of each statement and never states iTerminal's own finding (security-tools section 5, rule 9). A first step reads only the VEX profile of one file.
- **Seen in:** the OASIS Common Security Advisory Framework Version 2.1, Committee Specification 01, dated 9 November 2026. The fetched page says it supersedes CSAF 2.0, and it lists the document properties, the product tree, the vulnerabilities, nine profiles (VEX among them) and the test rules. It carries a copyright line for OASIS Open under the non-assertion mode, which allows copying without change and forbids modification ([CSAF 2.1](https://docs.oasis-open.org/csaf/csaf/v2.1/csaf-v2.1.html)). CSAF 2.0 is an OASIS Standard dated 18 November 2022, according to a search result ([OASIS news](https://www.oasis-open.org/?p=9299)).
- **Not found:** `csaf`, `ProductTree`, `\bvex\b`, `cvrf`, `\bcve\b`. The `csaf` text in the Posix input code is a false match on `TCSAFLUSH`.
- **Unverified:** the stage of the document. A search summary gave Committee Specification Draft 02, dated 25 February 2026, which conflicts with the fetched page; the OASIS technical committee page should be checked before a reader is built. The date of CSAF 2.0 comes from a search result only.

### 106. CISA Stakeholder-Specific Vulnerability Categorization (SSVC) outcome

- **Status:** Missing. No finding shows a triage outcome. The known-exploited flag (item 64), the EPSS estimate (item 68) and the CVSS metrics (item 67) are proposed, but none gives a decision. Terms `ssvc`, `decision point`, `exploitation status`, `automatable` and `mission prevalence` are not found.
- **Fits:** a pure function in `iTerminal.Security`, beside `SecurityHeaderGrader`, that takes the decision-point values the user gives and returns an outcome label with the path it took through the tree. The exploitation value can come from item 64 when the user accepts it. The label is an aid to the user's own triage. It is never a severity and never a verdict on a system.
- **Seen in:** the CISA SSVC page, which names five decision points (exploitation status, technical impact, automatable, mission prevalence and public well-being impact), four outcomes (Track, Track*, Attend and Act), and links the SSVC guide and calculator ([CISA SSVC](https://cisa.gov/ssvc)). The page states no licence or reuse terms.
- **Unverified:** the guide's date (a search summary gives November 2022; the PDF was not read); the value sets of each decision point and the mapping to outcomes (not read from the guide); the licence of the guide and of the open repository.

## Malware and file triage

### 5. Windows shortcut (.lnk) inspector

- **Status:** Partly. `ShellLinkReader` (`iTerminal.Application.Formats/Services/ShellLinkReader.cs`) is wired to the F3 text viewer through `FileToTextConverterService`. F3 shows the target, relative path, arguments, working folder, description and icon as text, with hints, and never launches the shortcut.
- **Still missing:** the info-strip line, decoding of the target ID list, and the extra-data blocks.
- **Fits:** the info-strip line in the panel; the target ID list and the extra-data blocks extend `ShellLinkReader`. The reader reads the target, arguments and working folder as text and never resolves, follows or launches them.
- **Seen in:** MS-SHLLINK, the Shell Link Binary File Format, last updated 21 November 2025 ([introduction](https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-shllink/99e8d0e5-5bc6-4aed-af37-da7f584f832a)). Its structures are a header, an optional target ID list, optional link info, optional string data and extra data ([structures](https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-shllink/747629b3-b5be-452a-8101-b9a2ec49978c)). The string data holds a name, a relative path, a working folder, command-line arguments and an icon location ([StringData](https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-shllink/17b69472-0f34-4bcf-b290-eccdb8de224b)).

### 54. Capability report for executables (capa)

- **Status:** Missing. Nothing lists the capabilities of a PE, ELF, .NET module or shellcode file. The analysers in `iTerminal.Application.Formats/Executables/` (`ExecutableAnalyzer`, `PeAnalyzer`, `ElfAnalyzer` and `MachOAnalyzer`) report structure, headers and flags, not rule-based capabilities.
- **Fits:** a report beside the executable analysis, shown in the F3 executable view. It runs as an external process through `IExternalProcessRunner` with a fixed argument list, on a background task, and its output is shown in the tool's own words. The tool is a standalone binary from its GitHub release, so it follows the `OllamaRuntimeDependency` contract in `runtime-dependencies.md`: the download is checked against the digest GitHub records, and an asset without one is refused. The rules come from a second repository, which must be pinned in the same way. The pip route is outside the pattern. A capability is a rule match on the file, never a verdict that the file is harmful.
- **Seen in:** the capa README on GitHub, which gives the Apache-2.0 licence, the targets (PE and ELF files, .NET modules and shellcode), the MITRE tables of its output, the `-vv` evidence view, standalone binaries, and a warning that packed or obfuscated samples give incomplete results ([capa](https://github.com/mandiant/capa)). The rules are in the separate `mandiant/capa-rules` repository.
- **Not found:** `\bcapa\b`, `att&ck`, `attack technique`.
- **Unverified:** the latest release tag and its date (the fetched page's Releases section was empty); whether release assets carry the GitHub digest that the contract needs; whether the standalone binary reads a file without executing it (the README says static analysis; this was not tested).

### 55. Learned content-type detection (Magika)

- **Status:** Missing. File types come from the name, the magic bytes that `FileDisguiseChecker` reads, and the mismatch rules in `iTerminal.Security/FileDisguise.cs`. Nothing uses a learned model, so a file with no known signature (a script or a source file without a shebang, for example) gets no second opinion. Terms `magika` and `libmagic` are not found.
- **Fits:** a second opinion in `FileDisguise`, reported as one line beside the existing type mismatch in `FileDisguiseMessage`, and never replacing it. The model runs as an external process through `IExternalProcessRunner`, or as a binary installed on demand under the `OllamaRuntimeDependency` contract, since the project publishes prebuilt binaries on GitHub Releases. The pip, npm and cargo forms are outside the pattern. The line names the model's label and its score, and a low score is a fact about the model, not about the file.
- **Seen in:** the Magika README on GitHub, which gives the Apache-2.0 licence, the output (label, group, MIME type, extensions, a text flag and a score), the install forms, and a model of a few megabytes ([magika](https://github.com/google/magika)). The Google Open Source blog announced Magika 1.0 in November 2025, read from its headline only ([Magika 1.0](https://opensource.googleblog.com/2025/11/announcing-magika-10-now-faster-smarter.html)).
- **Unverified:** the current release version (the fetched page showed only 2.0 release candidates); whether the model ships inside the package; the content of the 1.0 announcement; the count of 113 content types, from a search summary ([arXiv 2409.13768](https://arxiv.org/abs/2409.13768)).

### 94. Pickle opcode scan of model files (read-only)

- **Status:** Missing. Nothing reads the opcodes of a pickle stream, so a PyTorch or other pickle-based model file gets no check before a user opens it. The terms `pickle` and `modelscan` match no feature (the one `pickle` hit is a recipe name in `iTerminal.Domain/Model/Recipes/PreloadedRecipes.cs`).
- **Fits:** a pure opcode reader in `iTerminal.Security` that lists the global imports and the call opcodes a pickle stream would make, with a file reader in `iTerminal.Application.Formats/Pickle/`. The scan must read opcodes and never unpickle, so the file never runs. A zip-packed model is read in memory through the existing archive reader, with no extraction to disk. The result is a hint with its basis, never a verdict (security-tools section 5, rule 9).
- **Seen in:** the picklescan README (MIT licence). The project describes itself as a security scanner that detects pickle files performing suspicious actions, and it can load pickles from zip archives in the PyTorch layout ([picklescan](https://github.com/mmaitre314/picklescan)). The repository page showed no release tag or date.
- **Unverified:** whether picklescan works statically (the page does not say, so the static design is unverified and the project's source must be read before the item is built); its latest release and date. The other scanners named in search snippets were not read and are not cited.

### 95. safetensors header reader (read-only)

- **Status:** Missing. No code reads a safetensors header, so tensor names, dtypes, shapes and the size of the data are not shown for a `.safetensors` file. The terms `safetensors` and `data_offsets` match nothing.
- **Fits:** a header reader in `iTerminal.Application.Formats/Safetensors/`. It reads the 8-byte length and the JSON header, and never the tensor data. It checks the length against the file size before it reads the header, so a damaged or hostile length cannot cause a large allocation. The summary shows in the F3 viewer for the extension. The reader is pure parsing, so it needs no runtime dependency.
- **Seen in:** the safetensors README (Apache-2.0 licence). The first eight bytes hold an unsigned little-endian length; a UTF-8 JSON header follows, begins with `{`, and may end with spaces. Each tensor has a dtype, a shape and `data_offsets`. An optional `__metadata__` key holds a string map, and duplicate keys are not allowed ([safetensors](https://github.com/huggingface/safetensors)).
- **Unverified:** the release tag and date (none shown). A 2023 security review of the format by Trail of Bits, read only as a search snippet, called the format underspecified; whether the specification has since been tightened is not checked ([review](https://www.trailofbits.com/documents/2023-03-eleutherai-huggingface-safetensors-securityreview%20(2).pdf)). A header-size ceiling of 100 MB appears in secondary guides only and is not used here as a rule.

## Scanning and secret detection

### 14. Container image vulnerability scan (Trivy, on demand)

- **Status:** Missing. The docker drive lists containers with `docker ps` (its format includes the image name, `iTerminal.Infrastructure/Services/Docker/DockerDriveService.cs`), and nothing scans an image or reads a vulnerability database. Terms `trivy` and `grype` are not found.
- **Fits:** an `IImageScanService` beside `DockerDriveService`, run through `IExternalProcessRunner` on a background task, started from a container row on the `docker://` drive with the image name from its `Image` column, and a `TrivyRuntimeDependency`. The runtime-dependency pattern applies: a GitHub release asset checked against the digest GitHub records, as `OllamaRuntimeDependency` does, or the package-manager form, `SystemToolRuntimeDependency`. A database update is a network call, so it is opt-in, and the dialog states what is sent before the first run. This overlaps the package check of security-tools 3.6 (OSV); whether one tool serves both is the maintainer's choice.
- **Seen in:** the Trivy repository, licence Apache-2.0. Its scan targets are container images, filesystems, remote Git repositories, virtual machine images and Kubernetes ([aquasecurity/trivy](https://github.com/aquasecurity/trivy)). The latest release is v0.76.2, marked Latest, published 5 November ([releases](https://github.com/aquasecurity/trivy/releases/latest)).
- **Unverified:** the year of Trivy v0.76.2 (the fetched page shows none); whether the scan works offline with a downloaded database, and what a database update sends (not stated in the README or the home page).

### 59. SCAP compliance evaluation (OpenSCAP `oscap`)

- **Status:** Missing. Nothing runs SCAP content (an XCCDF benchmark, OVAL definitions or a source data stream) or shows its pass and fail results. Terms `oscap`, `xccdf`, `OVAL`, `SCAP` and `compliance` are not found.
- **Fits:** a runtime tool through `SystemToolRuntimeDependency`, installed by the system's package manager as `FfmpegRuntimeDependency` is. It runs through `IExternalProcessRunner` with a fixed argument list (one profile, with the results written to a file in the data folder), on a background task, and its result is shown as a list in a dialog, in the tool's own terms. The SCAP content is data, and any download of it needs its own pinned digest before it is used. This is the engine a benchmark-style report (security-tools section 3.6) could use.
- **Seen in:** the OpenSCAP README on GitHub, which gives the LGPL-2.1 licence, describes the toolkit as a NIST-certified SCAP 1.2 implementation, and names the `oscap` commands for XCCDF, OVAL, source data streams and OCIL ([OpenSCAP](https://github.com/OpenSCAP/openscap)). The release record shows version 1.4.6, published on 22 October 2026 ([release API](https://api.github.com/repos/OpenSCAP/openscap/releases/latest)).
- **Unverified:** whether `oscap xccdf eval` changes nothing on the system (the README was read for its commands, not its side effects, so no read-only claim is made); whether it needs root; the output formats it writes (the README summary did not name ARF); the digest or signature of SCAP Security Guide content.

### 60. Host hardening audit (Lynis)

- **Status:** Missing. Nothing runs a host hardening audit or reads its report. Terms `lynis`, `CISOfy`, `lynis-report` and `hardening index` are not found. Items 31 and 56 read single controls, not a whole audit.
- **Fits:** a runtime tool. The release asset follows the `OllamaRuntimeDependency` contract only if GitHub records a digest for it, since an asset without one is refused; otherwise the system's package manager is used through `SystemToolRuntimeDependency`. The audit runs through `IExternalProcessRunner`, and the report it writes is read back and shown as the tool's own warnings and suggestions. The version check that the project lists as a step of a scan contacts a network service, so it stays off unless the user asks (security-tools section 5, rule 8). The tool writes its own files, so a test needs a sandbox replacement in `SandboxServices`.
- **Seen in:** the Lynis README on GitHub, which gives the GPL-3.0 licence, describes a security auditing and hardening tool for UNIX-like systems, and names compliance checks for HIPAA, ISO 27001 and PCI DSS ([Lynis](https://github.com/CISOfy/lynis)). The project page names `lynis.log` (technical detail) and `lynis-report.dat` (findings) ([Lynis project page](https://cisofy.com/lynis/)). The release record shows version 3.1.7, published on 25 June 2026 ([release API](https://api.github.com/repos/CISOfy/lynis/releases/latest)).
- **Unverified:** whether a full audit needs root; where the two output files go on each system; the layout of `lynis-report.dat`; whether the version check can be switched off.

### 73. Infrastructure-as-code misconfiguration scan (Checkov, on demand)

- **Status:** Missing. Nothing checks Terraform, CloudFormation, Kubernetes, Dockerfile or CI workflow files for misconfiguration. Terms `checkov`, `bridgecrew`, `prisma`, `IaC`, `infrastructure as code`, `tfsec` and `kics` are not found. `terraform` and `dockerfile` match only the syntax highlighter.
- **Fits:** an external program through `IExternalProcessRunner` with a fixed argument list, run on a background task over a folder the user picks, with the findings in a list and, if Checkov's output allows it, the SARIF reader of item 25. Checkov is a Python package. The installation rule in `runtime-dependencies.md` names only the system package managers (winget, Homebrew, apt-get, dnf, zypper, pacman and apk), so a pip route is a new install plan for the maintainer to decide. Its README says that a call to the Prisma Cloud API adds links to remediation guides, and that `--skip-download` turns the call off. That call must be off by default and named in the dialog (security-tools section 5, rule 8).
- **Seen in:** the Checkov README on GitHub, which gives the Apache-2.0 licence and lists the formats it scans (Terraform and its plan and JSON forms, OpenTofu, CloudFormation, SAM, Kubernetes, Helm, Kustomize, Dockerfile, Serverless, Ansible, Bicep, OpenAPI, ARM and CI workflow files), the install routes (pip, Homebrew and Docker), and the Python range 3.10 to 3.13 ([Checkov](https://github.com/bridgecrewio/checkov)). The release record shows version 3.4.11, published 25 November 2026 ([release API](https://api.github.com/repos/bridgecrewio/checkov/releases/latest)).
- **Unverified:** Checkov's output formats (the README summary did not name SARIF or JSON); the Homebrew formula name; whether a run with `--skip-download` makes any other network call.

### 87. Secret scanner engine (gitleaks, or its successor Betterleaks)

- **Status:** Missing. Nothing in the repository scans files or git history for secret-shaped text. The only key-header patterns are PEM labels in the certificate viewer, the SSH key summary and the signing code, and none of them is a scanner. Terms `gitleaks`, `betterleaks`, `secret.?scan`, `SecretPattern`, `api.?key.?pattern` are not found; `PRIVATE KEY-----` matches only PEM labels.
- **Fits:** a service in `iTerminal.Application` that runs an installed gitleaks in directory mode through `IExternalProcessRunner`, reads its JSON report back and masks every matched value. The binary is an on-demand runtime dependency that follows `runtime-dependencies.md`. This is the engine for the secret scanner of security-tools 3.4. The runtime-dependency decision comes first. A managed scanner would avoid the dependency, and that choice is the maintainer's (security-tools section 7).
- **Seen in:** the gitleaks README (MIT licence; scan modes for git history, directories and stdin; a `.gitleaks.toml` config; a baseline option; JSON, CSV, JUnit and SARIF output; a notice that the project is feature complete and that its maintainer is moving to Betterleaks) ([gitleaks](https://github.com/gitleaks/gitleaks)). The releases page marks v8.30.1 as Latest, published 21 March ([releases](https://github.com/gitleaks/gitleaks/releases/latest)). The Betterleaks README (MIT licence; install routes; benchmarks against gitleaks v8.30.1) ([betterleaks](https://github.com/betterleaks/betterleaks)); no release is listed in the capture.
- **Unverified:** the year of gitleaks v8.30.1; whether Betterleaks has a stable release; the word "successor", which the Betterleaks README does not use.

### 99. Personal-data pattern scan (email addresses and card numbers)

- **Status:** Missing. The secret scanner (item 87) looks for secrets, not personal data. Terms `luhn`, `\biban\b`, `credit.?card` and `bulk.?extractor` match nothing.
- **Fits:** a pure matcher in `iConsole` (a pattern for each kind of value, plus its checksum), tested in `iConsole.Test`, run over a folder as a background task by a service in `iTerminal.Application`. The report masks each match, showing only the first and last few characters, as security-tools 3.4 sets out. A match is a hint with its basis, and it is never logged or sent to a model.
- **Seen in:** the bulk_extractor README. The project is a C++17 forensics tool that scans disk images, files and folders without parsing the file system, extracts email addresses and credit card numbers into feature files, and decodes some encodings before it rescans them ([bulk_extractor](https://github.com/simsong/bulk_extractor)). The page shows release 2.2.0 dated 17 August 2026 and gives no tag. It has no native Windows build, only a cross-compiled one.
- **Unverified:** the Luhn check (its definition must be read from an official source before the matcher is written); the IBAN check (ISO 13616, a paid standard that was not read); the licence of bulk_extractor (the LICENSE file was not read); the release date, which rests on one page.

### 85. OpenSSF Scorecard report reader

- **Status:** Missing. Nothing reads a Scorecard report or runs Scorecard, so a repository's published practice checks (such as branch protection) cannot be seen from the app.
- **Fits:** first, an offline reader of a saved `scorecard` JSON report in `iTerminal.Application.Formats`, which needs no network. Second, and only after a consent decision, an opt-in run through `IExternalProcessRunner` with a fixed argument list, started from the git client for the repository's remote. A release binary would follow the GitHub-release pattern in `runtime-dependencies.md`, checked against the digest GitHub records. A GitHub token comes from the vault, never from a URL or a command line, and the dialog states before the run that the repository name and the token go to GitHub. A score describes the project's practices, shown as a fact about the project and never as a verdict that its code is safe.
- **Seen in:** the Scorecard repository README, Apache-2.0, which describes checks that score a project from 0 to 10, says that scans of GitHub projects need a token to avoid rate limits, lists Docker, a release binary with SLSA provenance, Nix, the AUR and Homebrew as install routes, and gives text and JSON output ([ossf/scorecard](https://github.com/ossf/scorecard)). The latest release is v5.7.0, marked Latest, published 19 November ([release page](https://github.com/ossf/scorecard/releases/latest)).
- **Unverified:** the year of v5.7.0 (the page shows none); whether a CLI run calls the hosted REST API that the README describes for pre-calculated scores; how the SLSA provenance of a release is verified.

## Auditing and logs

### 8. Sigma rules over event logs

- **Status:** Missing. There is no rule matcher. The F3 event-log summary (`iTerminal.Application.Formats/EventLog/EventLogSummary.cs`) is not a rule engine.
- **Fits:** a rule evaluator in `iConsole` (field matching, modifiers and the `condition` expression), fed by the Windows event log viewer and the authentication log summary in security-tools 3.7. It runs as a background task, and a rule hit is shown as a hint with its rule name, never as a verdict (security-tools section 5, rule 9). Hayabusa and Chainsaw, which also use Sigma rules, are not new items here.
- **Seen in:** the sigma-specification repository, which holds the rules specification, a JSON schema for rules, and appendices for modifiers, tags and the taxonomy of field names and log sources ([sigma-specification](https://github.com/SigmaHQ/sigma-specification)). The latest release is v2.1.0, dated 12 September ([releases](https://github.com/SigmaHQ/sigma-specification/releases)).
- **Not found:** `sigma`, `winevt`, `journalctl`, `auth.log`.
- **Unverified:** the year of Sigma specification v2.1.0 (no year on the fetched page); the licences of the specification and the rules (a search snippet says the specification is public domain and the rules are under DRL 1.1).

### 46. Journal sealing check (systemd Forward Secure Sealing, Linux)

- **Status:** Missing. Nothing runs `journalctl --verify`, and nothing reads whether journal sealing is set up.
- **Fits:** a read-only check in `iTerminal.Application/Services`, beside the authentication log summary (security-tools 3.7) and item 8, run through `IExternalProcessRunner` with fixed arguments: `journalctl --verify`, with `--verify-key` only when the user names the key. A set-up journal is a fact. A failed or missing check is shown as a result, never as a verdict that the machine was tampered with. A system without systemd gets "not available".
- **Seen in:** the journalctl(1) man page, systemd 262~devel, fetched from upstream on 4 August 2026 ([journalctl](https://man7.org/linux/man-pages/man1/journalctl.1.html)). `--setup-keys` makes a sealing key that stays on the host and a verification key to keep elsewhere; `--verify` checks a journal for internal consistency and checks the seal when a verification key is given; `--verify-key` names that key; `--interval` sets how often the sealing key changes. The version is a development build, not a release.
- **Not found:** `journalctl`, `systemd-journal`, `verify-key`, `forward secure sealing`.
- **Unverified:** what `--verify` reports (the page does not say whether it prints PASS, FAIL or missing tags); a secondary note that a plain verify can fail on an archive with no corruption (Ghaf documentation, not read in full); a search summary names a paper that reports weaknesses in journald's sealing, which was not read, so sealing is tamper evidence and not a guarantee.

### 56. Linux audit subsystem status (`auditctl -s`, read-only)

- **Status:** Missing. Nothing reads whether the kernel audit subsystem is enabled, whether the audit daemon runs, or how many records were lost. Terms `auditctl`, `auditd`, `audit subsystem` and `CAP_AUDIT` are not found. Items 8 and 46 read logs, not the audit state.
- **Fits:** a row in `LinuxSystemProbes` (`iTerminal.Application/Services/SystemInfo/LinuxSystemProbes.cs`), shown in the System Info dialog. It runs `auditctl -s` through `IExternalProcessRunner` with a fixed argument list, on a background probe. Each field is shown as a fact: enabled, failure mode, daemon process ID, backlog and lost records. "Not installed" and "needs root" are given as facts. Nothing is changed.
- **Seen in:** the auditctl(8) man page of the Linux audit project, dated September 2023, with an HTML copy fetched in 2026 ([auditctl(8)](https://www.man7.org/linux/man-pages/man8/auditctl.8.html)). The `-s` option reports the in-kernel settings: enabled (0 off, 1 on, 2 locked until reboot), failure mode, the process ID of the daemon (0 when none runs), rate limit, backlog limit, lost records and the queued backlog. `-i` with `-s` turns the numbers into words.
- **Unverified:** whether `-s` needs root (the page does not say; search results show it run with `sudo`); the exit code of `-s` (not given on the page).

### 104. Windows audit policy status (`auditpol /get`, read-only)

- **Status:** Missing. Nothing reads the system audit policy, so the user cannot see which Windows events the machine records. Terms `auditpol`, `AuditPolicy`, `Get-AuditPolicy` and `AuditCategory` are not found.
- **Fits:** a Windows row in `WindowsSystemProbes` (`iTerminal.Application/Services/SystemInfo/WindowsSystemProbes.cs`), beside the Windows root store listing (item 58) and the Secure Boot state (item 43), shown in the System Info dialog. It runs `auditpol /get /category:* /r` through `IExternalProcessRunner` with a fixed argument list and shows each subcategory's setting as a fact. "Needs an administrator" is shown when the read is refused. Nothing is changed.
- **Seen in:** the Microsoft Learn page for `auditpol get`, updated 22 October 2025. It gives the switches `/category` (with `*` for every category), `/subcategory`, `/user`, `/option` and `/r` for CSV output, and says that a read needs the Read permission on the policy object or the right to manage auditing and the security log ([auditpol get](https://learn.microsoft.com/windows-server/administration/windows-commands/auditpol-get)).
- **Unverified:** whether a standard account can run the read (the page gives the permission rule and no test); the exact column layout of the CSV output (no example on the page).

## Hardening

### 15. Windows application control status (App Control for Business and AppLocker)

- **Status:** Missing. Nothing reads whether an App Control policy or an AppLocker policy is applied on the machine. Terms `applocker` and `wdac` are not found.
- **Fits:** a read-only report, Windows only, beside the Windows permissions audit (security-tools 3.6), with "no policy found" stated as a fact and never as a verdict on the machine's security. It changes nothing.
- **Seen in:** the Microsoft Learn page "App Control and AppLocker Overview", last updated 29 March 2026. App Control for Business controls which drivers and applications may run on a Windows client and applies to the whole computer. The page says AppLocker does not meet the servicing criteria for a security feature and that App Control should be used where it can be ([overview](https://learn.microsoft.com/en-us/windows/security/application-security/application-control/app-control-for-business/appcontrol-and-applocker-overview)).
- **Unverified:** where the applied state is read from (no registry key or command was checked). The Linux equivalents are item 31.

### 31. Linux access-control status (SELinux and AppArmor), read-only

- **Status:** Missing. Nothing reads the SELinux mode or the AppArmor state. Terms `selinux`, `apparmor`, `getenforce` and `aa-status` are not found.
- **Fits:** a read-only line in the Linux part of Properties or in the Unix permissions audit (security-tools 3.6), stated as the system's state, with "not installed" or "needs root" given as facts and never as a verdict. A tool run goes through `IExternalProcessRunner` with a fixed argument list, never through a shell.
- **Seen in:** the libselinux `security_getenforce` page, which returns 0 for permissive, 1 for enforcing and -1 on error ([security_getenforce(3)](https://www.man7.org/linux/man-pages/man3/security_getenforce.3.html)). The AppArmor `aa-status` man page (version 3.1) says it needs root to read the loaded policy. Its exit codes: 0 enabled with a policy loaded, 1 not enabled, 2 enabled with no policy, 3 missing control files, 4 insufficient privilege, 42 internal error. It has an `--enabled` option ([aa-status](https://apparmor.net/man/3.1/aa-status)).
- **Unverified:** the `/sys/fs/selinux/status` path (search summary only); the behaviour on other distributions.

### 35. Kernel lockdown and Secure Boot state (Linux, read-only)

- **Status:** Missing. Nothing reads whether the kernel is in lockdown or whether Secure Boot is on. The term `lockdown` matches only the iOS device service, and `secureboot`, `secure_boot` and `mokutil` match nothing.
- **Fits:** a read-only line beside the SELinux and AppArmor status (item 31), stated as the system's state, with "not available" given as a fact. A Secure Boot tool, if one is used, runs through `IExternalProcessRunner` with a fixed argument list and never through a shell.
- **Seen in:** the `kernel_lockdown(7)` man page, man-pages 6.19 ([kernel_lockdown(7)](https://man7.org/linux/man-pages/man7/kernel_lockdown.7.html)). Lockdown was added in Linux 5.4; it needs `CONFIG_SECURITY_LOCKDOWN_LSM` and `lockdown` in the `lsm=` parameter; it blocks `/dev/mem`, `/dev/kmem`, `/dev/kcore`, BPF and kprobes; and it requires modules to be validly signed.
- **Unverified:** the names of the integrity and confidentiality modes and the sysfs file that shows the active one (search summary; the fetched man page does not describe them); the Secure Boot command (`mokutil` not checked); the Windows Secure Boot and TPM state, which is item 43.

### 43. Windows platform security state (Secure Boot, virtualization-based security, Credential Guard), read-only

- **Status:** Missing. Nothing reads whether Secure Boot, virtualization-based security (VBS) or Credential Guard is on. The only WMI calls in the source read printers, the operating system and the computer name (`PrintService`, `SystemSettingsService`). Terms `DeviceGuard`, `SecureBoot`, `Win32_Tpm`, `credential guard` and `Confirm-SecureBootUEFI` are not found.
- **Fits:** a read-only probe in `iTerminal.Application/Services/SystemInfo/WindowsSystemProbes.cs`, shown in the System Info dialog. It runs as a `Get-CimInstance` call or a Secure Boot cmdlet through PowerShell, as `PrintService` and `SystemSettingsService` already do. Each fact is shown as on, off, or "needs an administrator" when the call is refused. Nothing on the machine is changed.
- **Seen in:** the Credential Guard page on Microsoft Learn, updated 17 November 2026. Credential Guard relies on VBS and requires Secure Boot; TPM and UEFI lock are recommended; on Windows 11 22H2 and later it is enabled by default on eligible domain-joined devices that are not domain controllers ([Credential Guard](https://learn.microsoft.com/en-us/windows/security/identity-protection/credential-guard/)). The Learn page for `Confirm-SecureBootUEFI` returns True or False, reports "not supported" on a BIOS computer and needs administrator mode ([Confirm-SecureBootUEFI](https://learn.microsoft.com/en-us/powershell/module/secureboot/confirm-securebootuefi)).
- **Unverified:** the properties of the `Win32_DeviceGuard` class and their codes (its Learn page was not reached, and a Microsoft Q&A thread and community pages give different codes for `SecurityServicesRunning`); whether a given machine meets the default-enablement rules.

### 51. systemd unit exposure audit (`systemd-analyze security`, Linux, read-only)

- **Status:** Missing. Nothing reads unit files, and no `systemd-analyze` or `systemctl` call exists. The persistence review in security-tools 3.6 lists unit files but not their sandboxing settings. Terms `systemd-analyze`, `NoNewPrivileges`, `ProtectSystem`, `/etc/systemd` and `list-units` are not found.
- **Fits:** a Linux row or page in the persistence review (security-tools 3.6), with one `IExternalProcessRunner` call and a fixed argument list, run on a background task. It shows each unit's exposure value as the tool prints it. The value estimates how little the unit restricts itself; a high value is not a claim that the service is vulnerable.
- **Seen in:** the systemd-analyze man page for systemd 262. The `security` verb estimates an exposure value from 0.0 to 10.0 for the settings systemd enforces; a high value means little sandboxing. The page says that a high value does not prove a weakness and that protections inside a service's own code are not counted. `--offline` reads unit files without PID 1, and `--json` gives the table in machine form ([systemd-analyze](https://www.freedesktop.org/software/systemd/man/latest/systemd-analyze.html)).
- **Unverified:** the rating labels (MEDIUM, EXPOSED and UNSAFE come from a search summary; the page names only OK, as an example); whether system units need root (not stated on the page).

### 57. TPM 2.0 measured-boot values (`tpm2_pcrread`, read-only)

- **Status:** Missing. Nothing reads a TPM or its platform configuration registers. Terms `tpm2`, `tss2`, `pcrread` and `measured boot` are not found, and `\bpcr\b` is not found as a whole word. Item 43 covers Secure Boot and TPM on Windows, and item 35 covers Secure Boot and lockdown on Linux.
- **Fits:** a read-only block in `LinuxSystemProbes`, beside item 56, shown in the System Info dialog. It calls `tpm2_pcrread` through `IExternalProcessRunner` with a fixed argument list (a hash bank and a PCR list). The values are facts. No expected value is shipped: a comparison with a value the user supplies is a separate step the user asks for. The tool is installed through the system's package manager by `SystemToolRuntimeDependency`, and an absent tool is shown as "not installed".
- **Seen in:** the tpm2_pcrread(1) manual of tpm2-tools, stable documentation with no version shown. With no arguments it prints every PCR and bank, and a bank and PCR list narrows the output. Its default output is YAML, `-o` writes the binary values, and one dump can hold about 24 PCRs on most TPMs ([tpm2_pcrread](https://tpm2-tools.readthedocs.io/en/stable/man/tpm2_pcrread.1/)).
- **Unverified:** the default TCTI device and the access rights needed (a search summary names `/dev/tpm0`); how PCRs are extended during boot (not sourced); whether the kernel exposes the values another way.

### 61. Linux application allowlisting status (fapolicyd)

- **Status:** Missing. Nothing reads the state of an application allowlisting daemon on Linux. Terms `fapolicyd`, `allowlist`, `whitelist` and `fanotify` are not found. Item 15 covers Windows application control, and item 31 covers SELinux and AppArmor; neither reads this daemon.
- **Fits:** a read-only Linux row in `LinuxSystemProbes`, beside the audit row of item 56, in the System Info dialog. The row shows whether the service runs, which policy is compiled, the result of the rule check (`fapolicyd-cli --check-rules`) and the number of trust entries, each as a fact. The probe calls `fapolicyd-cli` through `IExternalProcessRunner` with a fixed argument list. It never runs the commands that change the trust database (`--file add` and `--update`). "Not installed" and "needs root" are shown as facts.
- **Seen in:** the fapolicyd README on GitHub, which gives the GPL-3.0 licence, the kernel requirement (4.20 or later, with `FANOTIFY_OPEN_EXEC_PERM`), the trust database under `/var/lib/fapolicyd/`, the trust file with SHA-256 entries, first-match-wins rule order, the two shipped policies and the rule check ([fapolicyd](https://github.com/linux-application-whitelisting/fapolicyd)). The release record shows version 2.0.2, published 14 October 2026 ([release API](https://api.github.com/repos/linux-application-whitelisting/fapolicyd/releases/latest)). The page links a Debian FAQ that says the maintainers are looking for collaborators, so the maintainer should judge the project's upkeep before depending on it.
- **Unverified:** whether `--check-rules` needs root; whether the status output is stable across versions; the Red Hat documentation, which was read only as search snippets.

### 83. Linux file capabilities status (`security.capability`), read-only

- **Status:** Missing. Nothing reads the file capability sets of an executable, so a file that carries capabilities looks like any other file in Properties. Terms `getcap`, `setcap`, `security.capability`, `CAP_SETFCAP`, `libcap`, `cap_get_file` and `file capabilit` are not found. `GetCapabilitiesAsync` and `SigningCapabilities` belong to the signing services and are not this feature.
- **Fits:** a row in `PropertiesDialog` (Ctrl+F12, as item 24 proposes), read with `getxattr` on the name `security.capability` through the libc import that `StreamAttributeService` already uses (`iTerminal.Application/Services/Streams/StreamAttributeService.cs`), on a background task. The row states the permitted and inheritable sets and the effective bit as facts, or "none". Decoding the stored value needs the kernel's layout, which was not read, so the decoder waits for that check. Writing the attribute is out of scope; the man page says it needs CAP_SETFCAP.
- **Seen in:** capabilities(7), the Linux manual page in man-pages 6.19, whose footer is dated 8 February 2026. It says file capabilities arrived in Linux 2.6.24, that a file's capability sets live in the extended attribute `security.capability`, that the effective bit is a single flag, and that writing the attribute needs CAP_SETFCAP ([capabilities(7)](https://www.man7.org/linux/man-pages/man7/capabilities.7.html)).
- **Unverified:** whether a process without root can read `security.capability` on common file systems; the layout of the stored value; the licence of the man page.

### 42. Immutable and append-only file flags (Linux, and the macOS Locked option), read-only

- **Status:** Missing. Properties (Ctrl+F12) shows the permission bits and, on Windows, the attributes, but not the Linux `immutable` and `append-only` flags. A file with the immutable flag cannot be opened for writing, deleted or renamed, so a wipe or a delete of it fails, and nothing names the flag as the reason. On macOS, Finder's Locked option (see the Finder comparison above) is not read either. Terms `chattr`, `lsattr`, `FS_IOC`, `FS_IMMUTABLE`, `IOC_GETFLAGS`, `ioctl`, `UF_IMMUTABLE`, `uchg` and `chflags` are not found.
- **Fits:** two read-only rows in `PropertiesDialog`, in its Linux part beside the permission bits, read on a background task as the origin read is (`FileOriginService`, `OriginTask`). Two ways on Linux: the `FS_IOC_GETFLAGS` ioctl through a libc import (the `LinkService` pattern), or `lsattr -d --` through `IExternalProcessRunner` with a fixed argument list. A file system without flags gives a fact, not an error. The secure wipe can name the flag when an overwrite is refused (`SecureWipeService`). A macOS row would read the Locked state; whether that state is the BSD user-immutable flag is unverified.
- **Seen in:** the chattr(1) man page, e2fsprogs 1.47.4, March 2025 ([chattr](https://www.man7.org/linux/man-pages/man1/chattr.1.html)). `a` lets a file be opened only for appending; `i` stops changes, deletion, renaming, linking and opening for writing. Only the superuser or a process with `CAP_LINUX_IMMUTABLE` can set or clear either, and not every flag works on every file system. The ioctl and its flag values are in ioctl_iflags(2), named by a search summary ([ioctl_iflags(2)](https://manpages.ubuntu.com/manpages/focal/man2/ioctl_iflags.2.html)). Apple's Mac Help page says a locked file moved to the Trash prompts first ([Lock a file](https://support.apple.com/guide/mac-help/mchlp1342/mac)).
- **Unverified:** the flag values and ioctl numbers (not read on the fetched pages); the behaviour on file systems other than ext4; whether `lsattr` is installed on the target systems; whether Finder's Locked option is the same flag.

### 86. Microsoft Defender exclusion status (read-only)

- **Status:** Missing. Nothing reads the exclusion list of Microsoft Defender Antivirus or asks whether one path is excluded, so a folder that Defender skips looks like any other folder. Terms `ExclusionPath`, `ExclusionProcess`, `ExclusionExtension`, `MpPreference`, `CheckExclusion` and `TamperProtection` are not found.
- **Fits:** a read-only service beside `DefenderScanService` (`iTerminal.Application/Services/Defender/DefenderScanService.cs`), which already finds `MpCmdRun.exe`. `MpCmdRun.exe -CheckExclusion -Path` answers for one path the user picks, shown as a fact in the Properties row or in the Defender scan dialog. A full list would come from `Get-MpPreference`, which can hide exclusions, so the output says that a path not listed is not the same as a path not excluded. The item changes nothing; a change to the list is a command the user runs (security-tools 3.6).
- **Seen in:** the Microsoft Learn page on custom exclusions, updated 5 December 2026. It lists file and folder, process and contextual exclusions; the cmdlets `Add-MpPreference`, `Set-MpPreference`, `Remove-MpPreference` and `Get-MpPreference`; and the `MpCmdRun.exe -CheckExclusion -Path` check, which needs Microsoft Defender Antivirus 4.18.2111-5.0 (December 2021) or later and exits with 0 for an excluded path and 1 for one not excluded. The page says that the `HideExclusionsFromLocalAdmins` setting keeps exclusions out of `Get-MpPreference` and the Registry Editor, and that a folder exclusion also covers the files inside it ([Configure custom exclusions](https://learn.microsoft.com/en-us/defender-endpoint/configure-exclusions-microsoft-defender-antivirus)).
- **Unverified:** whether a standard account can run `MpCmdRun.exe -CheckExclusion`, or whether it needs an elevated prompt, which the page uses in its examples.

### 88. Controlled folder access status (Windows, read-only)

- **Status:** Missing. Nothing reads whether Microsoft Defender's controlled folder access is off, in audit mode or on, so the user cannot see whether a protected folder refuses writes from apps that are not on its allowed list. Terms `ControlledFolder`, `controlled folder`, `EnableControlledFolderAccess`, `AttackSurface` and `attack surface` are not found.
- **Fits:** a read in `iTerminal.Application/Services/Defender/`, beside `DefenderScanService`, sharing its route with items 86 and 97. The mode is a row in Properties (items 24 and 86 share that place) or a line in the Defender dialog. Any change stays a command the user runs. The read runs on a background task, never on a key handler.
- **Seen in:** Microsoft Learn, "Configure controlled folder access", updated 5 December 2026. It names five modes from 0 (disabled, the default) to 4 (audit disk modification only); `Get-MpPreference` shows the mode; `Set-MpPreference` overwrites the protected-folder and allowed-app lists, while `Add-MpPreference` and `Remove-MpPreference` change one entry; the Windows Security app offers only on and off ([controlled folder access](https://learn.microsoft.com/en-us/defender-endpoint/controlled-folder-access-configure), [customise page](https://learn.microsoft.com/defender-endpoint/customize-controlled-folders)).
- **Unverified:** whether a standard account can read the mode without elevation (the page's elevated-prompt note covers the Set commands).

### 97. Attack surface reduction rule status (Windows Defender, read-only)

- **Status:** Missing. Nothing reads whether the attack surface reduction (ASR) rules are configured, or in which mode each one runs. Terms `attack.?surface`, `AttackSurfaceReduction` and `MpPreference` match nothing.
- **Fits:** a read in `iTerminal.Application/Services/Defender/`, beside `DefenderScanService`, sharing the `Get-MpPreference` route with item 88 and item 86. The list of rules with their state shows in Properties or the Defender dialog. Any change stays a command the user runs. The read runs on a background task.
- **Seen in:** Microsoft Learn, "ASR rules reference", updated 14 December 2026. It lists 19 rules (three standard and sixteen others), each with a GUID and its operating-system support, and says the rules are a Defender Antivirus feature on any Windows edition that includes that antivirus, configured locally with PowerShell or Group Policy ([ASR reference](https://learn.microsoft.com/en-us/defender-endpoint/attack-surface-reduction-rules-reference)). The troubleshooting page, read as a search snippet only, names `AttackSurfaceReductionRules_Ids` and `AttackSurfaceReductionRules_Actions` as the `Get-MpPreference` properties ([troubleshooting](https://learn.microsoft.com/en-us/defender-endpoint/troubleshoot-asr-rules)). The mode values 0, 1 and 2 come from a demonstration page, also read as a snippet ([demonstration](https://learn.microsoft.com/en-za/defender-endpoint/defender-endpoint-demonstration-attack-surface-reduction-rules)).
- **Unverified:** the meaning of the action values (from a snippet only); whether a standard account can read the properties without elevation.

### 103. Microsoft Defender health status (`Get-MpComputerStatus`), read-only

- **Status:** Missing. Nothing reads whether Defender's real-time protection is on, how old its signatures are, or whether its service is enabled. Terms `Get-MpComputerStatus`, `MpComputerStatus`, `RealTimeProtection` and `AntivirusSignatureAge` are not found. `DefenderScanService` finds `MpCmdRun.exe` and runs scans only.
- **Fits:** a read-only service beside `DefenderScanService`, shown as facts in the Defender dialog or the System Info dialog. It runs the cmdlet through PowerShell with a fixed argument list, on a background task, and reads the named properties from its output. It shares its route with items 86, 88 and 97, and changes nothing.
- **Seen in:** the Microsoft Learn page for `Get-MpComputerStatus`, updated 14 May 2025. It gives the syntax with `-CimSession` and `-AsJob`, and an example whose properties include `AntivirusEnabled`, `AntivirusSignatureAge`, `RealTimeProtectionEnabled`, `BehaviorMonitorEnabled` and `AMServiceEnabled` ([Get-MpComputerStatus](https://learn.microsoft.com/powershell/module/defender/get-mpcomputerstatus)). The example output is dated 2013, so the property names are taken as the page shows them.
- **Unverified:** the full property list (a forum thread says the cmdlet page shows only a subset, [forum thread](https://techcommunity.microsoft.com/discussions/microsoftdefenderatp/get-mpcomputerstatus-properties-information/4043278)); whether a standard account can read the status without elevation.

### 89. FIPS mode status (Windows policy and the Linux kernel flag), read-only

- **Status:** Missing. Nothing shows whether the operating system runs in FIPS-approved mode, so a user who works under that rule cannot see it in the app. Terms `FipsAlgorithmPolicy`, `AllowOnlyFipsAlgorithms`, `fips_enabled`, `FIPS mode` and `FIPS 140` are not found.
- **Fits:** a read-only status line, shown in Properties or a security status row, with the value read from the Windows policy and, on Linux, from the kernel flag. The app never sets the policy. The page's warning applies: the setting can stop connections to peers that lack the approved algorithms.
- **Seen in:** Microsoft Learn, "System cryptography: Use FIPS compliant algorithms for encryption, hashing, and signing", updated 27 April 2026. The copy read is the Windows 10 page, which also lists Windows 11. The values are Enabled, Disabled and Not defined; the location is Security Options; the page describes the effects on EFS, BitLocker and TLS ([policy](https://learn.microsoft.com/en-us/windows/security/threat-protection/security-policy-settings/system-cryptography-use-fips-compliant-algorithms-for-encryption-hashing-and-signing)).
- **Unverified:** the registry path `Lsa\FipsAlgorithmPolicy\Enabled`, which a third-party guide gives and the Microsoft page does not; the Linux kernel flag (not checked); the `CryptoConfig` property a third-party guide names (not checked).

### 107. macOS FileVault status (`fdesetup status`), read-only

- **Status:** Missing. Nothing reads whether FileVault disk encryption is on. Terms `fdesetup`, `FileVault` and `filevault` are not found.
- **Fits:** a read-only row in the System Info dialog, from a macOS probe beside `MacOsSystemProbes` (`iTerminal.Application/Services/SystemInfo/MacOsSystemProbes.cs`, which reads the battery state with `pmset`). It runs `fdesetup status` through `IExternalProcessRunner` with a fixed argument list, on a background probe, and shows On or Off as a fact. Turning FileVault on or off stays out of scope: Apple's deployment guide says that enabling it with a user name and password is deprecated. The existing `pmset` call starts its process directly; a new call should use `IExternalProcessRunner`.
- **Seen in:** the fdesetup manual page, as mirrored from Apple's man page (a copy dated 2 July 2025, labelled macOS). `status` reports whether FileVault is On or Off; its options are `-extended` (time remaining) and `-verbose`; some status commands run from a non-root session ([fdesetup mirror](https://keith.github.io/xcode-man-pages/fdesetup.8.html)). Apple's deployment guide, dated 17 September 2026, covers FileVault in device management and names no status command ([Apple deployment guide](https://support.apple.com/guide/deployment/dep0a2cb7686/web)).
- **Unverified:** whether the general exit-code table (0, 1, 2 and 28) applies to `status`; whether `status` needs root on current macOS; the mirror is not Apple's own host, so `man fdesetup` on a Mac must be checked before the row is built.

### 108. macOS System Integrity Protection status (`csrutil status`), read-only

- **Status:** Missing. Nothing reads whether System Integrity Protection (SIP) is enabled. Terms `csrutil` and `System Integrity Protection` are not found.
- **Fits:** the same macOS probe as item 107, with a row in the System Info dialog from `csrutil status`, run through `IExternalProcessRunner` with a fixed argument list. The output is shown as a fact. Changing SIP stays out of scope, because the change needs Recovery.
- **Seen in:** Apple Support, "About System Integrity Protection", dated 20 March 2025: SIP limits what software, including root, can change in protected areas such as /System, /usr, /bin, /sbin, /var and Apple's preinstalled apps ([Apple Support](https://support.apple.com/en-us/102149)). The page names no status command. The command `csrutil status` comes from Apple's developer guide on configuring SIP, dated 2015 ([Configuring System Integrity Protection](https://developer.apple.com/library/mac/documentation/Security/Conceptual/System_Integrity_Protection_Guide/ConfiguringSystemIntegrityProtection/ConfiguringSystemIntegrityProtection.html)), and from third-party guides.
- **Unverified:** the exact output text, and whether the status read needs Recovery or root (third-party guides differ, and one CIS-based audit says the change fails from the booted system); whether a current Apple page confirms `csrutil status`.

## Certificates and revocation

### 18. Certificate revocation status (CRL and OCSP)

- **Status:** Partly. `AuthenticodeVerifier` checks revocation for the whole chain on Windows (`WTD_REVOKE_WHOLECHAIN`, `iTerminal.Application/Services/Updates/AuthenticodeVerifier.cs`). `PdfSignatureReader` sets `X509RevocationMode.NoCheck` on purpose, because a viewer must not reach the network (`iTerminal.Application.Formats/Pdf/PdfSignatureReader.cs`, line 298). The certificate reader (`iTerminal.Application.Formats/Certificates/CertificateReader.cs`) names extended key usages such as "OCSP Signing" and builds no chain.
- **Still missing:** a status check for a certificate the user picks (the F3 certificate view, or the TLS inspector of security-tools 3.3), with the responder and distribution addresses read from the certificate, an opt-in request, and a verdict that names its basis: what the responder said, or that it did not answer.
- **Fits:** an address reader in `iTerminal.Application.Formats/Certificates` (a pure parse), and a service in `iTerminal.Application/Services` that runs on a background task. The dialog names the responder before a request is sent (security-tools section 5, rule 8), and the request carries the certificate's serial number and issuer hashes, never the file. A .NET chain built in `Online` mode can wait for the authority, so the check stays off the draw path.
- **Seen in:** RFC 6960, the Online Certificate Status Protocol, a Proposed Standard of June 2013, updated by RFC 8954 and RFC 9654 ([RFC 6960](https://www.rfc-editor.org/info/rfc6960)). `X509RevocationMode` has the values `NoCheck`, `Online` and `Offline`; its remarks warn that an online check can take a long time ([X509RevocationMode](https://learn.microsoft.com/dotnet/api/system.security.cryptography.x509certificates.x509revocationmode)).
- **Not found (for the missing part):** `cRLDistributionPoints`, `authorityInformationAccess`, `ocsp url` and `crl distribution`.
- **Unverified:** RFC 9919, a lightweight OCSP profile dated July 2026 (search snippet only); the responder fields read from a certificate.

### 19. Certificate Transparency inclusion

- **Status:** Missing. A certificate's logging state is not shown. The certificate reader does not look for embedded signed certificate timestamps, and nothing talks to a transparency log. Terms `certificate transparency`, `precertificate`, `signed certificate timestamp`, `transparency log`, `crt.sh` and `\bsct\b` are not found.
- **Fits:** a pure parser in `iTerminal.Application.Formats/Certificates` that lists the timestamps embedded in a certificate and the log IDs they name, read offline; and, as an opt-in step, a query to one log the user chooses, by leaf hash. A log does not answer a question about a domain name: its endpoints take an entry index, a tree size or a leaf hash. A "find every certificate for this domain" feature would therefore fetch entries and filter them on the client, or send the domain to a third-party index, which security-tools section 5 forbids by default. A result says that a log reports the entry, never that the certificate is trustworthy.
- **Seen in:** RFC 9162, Certificate Transparency Version 2.0, Experimental, December 2021, obsoleting RFC 6962. It introduces the `transparency_info` TLS extension in place of `signed_certificate_timestamp`, and its log endpoints sit under `/ct/v2/`. The text names no lookup by domain and says that monitors filter entries on the client ([RFC 9162](https://www.rfc-editor.org/rfc/rfc9162.html)).
- **Unverified:** the layout of the embedded timestamps inside a certificate (the read part of the RFC was not covered); the current list of logs.

### 58. Windows root certificate store listing (read-only)

- **Status:** Missing. Nothing lists the certificates of the machine's or the user's trusted root store. Terms `StoreName`, `X509Store`, `OpenExistingOnly` and `RootStore` are not found. The words "trusted root" appear only in comments of the chain code (`AuthenticodeVerifier`, `Rfc3161`). `CertificateReader` reads one file at a time and builds no chain.
- **Fits:** a read-only list in `iTerminal.Application.Formats/Certificates` for the F3 certificate view, or a Windows row in `WindowsSystemProbes`. It opens the Root store of the current user, and the local machine's store where the process may read it. Each certificate shows its subject, issuer, expiry and a count. The list states what the machine trusts and gives no verdict on any entry. The store is opened read-only, so `Add` and `Remove` are never called. The read is local and sends nothing.
- **Seen in:** the X509Store class reference on Microsoft Learn, whose metadata gives an update of 9 September 2026 and a `ms.date` of 1 July 2025. It names the constructor with a `StoreName` and a `StoreLocation`, the `OpenExistingOnly` flag and the `Certificates` property ([X509Store](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.x509certificates.x509store)).
- **Unverified:** whether a `LocalMachine` read needs an administrator (the page does not say); whether the list includes the roots the operating system supplies (not checked). The Linux equivalent is item 77.
- **Related:** item 18 checks the revocation of a chosen certificate; this item lists the store that such a check would trust.

### 69. X.509 certificate linter (zlint, RFC 5280 and Web PKI rules)

- **Status:** Missing. The certificate view shows the fields of a certificate but reports no rule findings, and `CertificateReader` checks no rule of the profile. Terms `zlint`, `RFC 5280`, `Baseline Requirements` and `lint` are not found; the one `lint` hit is the syntax highlighter, which is not a check.
- **Fits:** either a runtime tool (zlint is a Go program, installed through the GitHub release route of `OllamaRuntimeDependency` if GitHub records a digest for the asset, which was not checked), or a managed subset of its rules in `iTerminal.Application.Formats/Certificates` beside `CertificateReader`, each finding shown with its rule name and the standard it cites. A finding says that the certificate breaks a stated rule, not that it is unsafe or untrusted.
- **Seen in:** the zlint README on GitHub, which gives the Apache-2.0 licence, describes an X.509 certificate linter focused on Web PKI, and names RFC 5280, the CA/Browser Forum Baseline Requirements (version 1.4.8) and the EV guidelines. It also lints PEM certificate revocation lists and needs Go 1.16 or later ([zlint](https://github.com/zmap/zlint)). The release record shows version 3.7.3, published 1 November 2026 ([release API](https://api.github.com/repos/zmap/zlint/releases/latest)).
- **Unverified:** whether GitHub records a digest for zlint's release assets (not checked); the number of rules and their names (not read).

### 76. PKCS #10 certification request reader

- **Status:** Partly. `PkiContainerSummary` (`iTerminal.Application.Formats/Security/PkiContainerSummary.cs`) reads `.csr` requests and lists the subject, the key size, the subject alternative names and the signature algorithm. The F3 viewer reaches it through `FileToTextConverterService`. The class states that it never checks a signature.
- **Still missing:** the check of the request's own signature, as a fact about the file.
- **Fits:** the signature check in the same reader, beside the certificate view. Security-tools 3.4 proposes generating requests, which is a different job.
- **Seen in:** RFC 2986, PKCS #10 version 1.7, Informational, November 2000, updated by RFC 5967. It says a request has three parts: the request information (the subject, the public key and optional attributes), the signature algorithm and the signature ([RFC 2986](https://www.rfc-editor.org/rfc/rfc2986)). RFC 9908, a Standards Track document of January 2026, clarifies the CSR attributes of the EST protocol and does not update or obsolete RFC 2986 ([RFC 9908](https://www.rfc-editor.org/rfc/rfc9908.html)).
- **Unverified:** the content of RFC 5967 (not read). A search for RFC 9909 returned nothing, so no item cites it.

### 77. Linux system trust store listing (p11-kit)

- **Status:** Missing. Item 58 lists the Windows root store only, and nothing lists the anchors or the blocklist of the Linux trust policy. Terms `p11-kit`, `ca-anchors`, `ca-certificates` and `/etc/ssl/certs` are not found.
- **Fits:** a read-only listing beside the certificate code, run as `trust list` with a fixed filter through `IExternalProcessRunner` on a background task, and shown beside item 58's listing. The program comes from the system's package, and "not installed" is shown as a fact. The item does not propose `trust anchor` or `trust extract`, because they change the system's trust store or write files, and would need root and a y/n in the footer.
- **Seen in:** the p11-kit `trust` manual, which lists the subcommands `list`, `extract`, `anchor`, `extract-compat`, `dump` and `check-format`, and the filters `ca-anchors`, `trust-policy`, `blocklist`, `certificates` and PKCS #11 URIs. It says `list` defaults to `trust-policy` and `extract` to `ca-anchors`, and that `extract` will not overwrite a destination without `--overwrite` ([trust](https://p11-glue.github.io/p11-glue/p11-kit/manual/trust.html)). A search summary of the Arch Linux copy of the page says that `anchor` may need root to change the system store ([trust, Arch Linux](https://man.archlinux.org/man/trust.1.en)).
- **Unverified:** the p11-kit version (the manual names none); the distribution paths of the bundles, which the page says differ by distribution.

## Names, DNS and mail

### 12. Look-alike file names

- **Status:** Partly. `FileDisguise` (`iTerminal.Security/FileDisguise.cs`) already finds bidi overrides and other bidi controls, zero-width and other control characters in a name (`DisguiseFindings.HiddenCharacters`), a double extension and a type mismatch. `FileDisguise.Mask` shows the names on the panel, in Properties and in the info strip.
- **Still missing:** no check for characters that look alike across scripts (a Latin letter beside a Cyrillic one, for example), and no check for a name that mixes scripts. Terms `confusable`, `homoglyph`, `homograph`, `mixed script`, `UnicodeScript`, `IdnMapping` and `Punycode` match nothing (the one `skeleton` hit is the loading control).
- **Fits:** a pure function beside `FileDisguise.AnalyzeName` in `iTerminal.Security`, a new `DisguiseFindings` flag, and a line in `FileDisguiseMessage`. Real names are often mixed-script, so the result is a hint with its basis, never a verdict.
- **Seen in:** UTS #39 (Unicode Security Mechanisms), revision 34 (Version 18.0.0), dated 27 August 2026. Section 4 covers whole-script confusables (4.1) and mixed-script confusables (4.2), section 5.1 covers mixed-script detection, and the confusable mappings are published as a data file, `confusables.txt` ([UTS #39](https://www.unicode.org/reports/tr39/)).
- **Unverified:** the licence of the confusables data file (not checked).

### 13. Authentication-Results reader for `.eml` messages

- **Status:** Partly. `AuthenticationResultsReader` (`iTerminal.Application.Formats/Services/AuthenticationResultsReader.cs`) reads the topmost `Authentication-Results` header, and `MimeMessageReader` (the same folder) shows it as one line after the Subject, worded as the receiver's record and not checked here.
- **Still missing:** more than one `Authentication-Results` header; the `reason` and `property=value` pairs; and a `.msg` reader.
- **Fits:** the remaining header forms extend `AuthenticationResultsReader`. The verdict says that the result is the receiver's (security-tools section 5, rule 9). It is not the DNS and e-mail audit of security-tools 3.3, which looks records up.
- **Seen in:** RFC 8601 (Proposed Standard, May 2019, obsoletes RFC 7601). The header's value starts with an authentication service identifier, then an optional version, then `none` or one or more `method=result` entries, each with an optional reason and `property=value` pairs. The registry defines the methods `auth`, `dkim`, `spf`, `iprev`, `vbr`, `dkim-atps`, `dkim-adsp`, `rrvs` and `smime`, and lists `domainkeys` and `sender-id` as deprecated ([RFC 8601](https://www.rfc-editor.org/rfc/rfc8601)).
- **Not found (for the missing part):** `rfc 8601`. The term `dmarc` matches only a comment in `AuthenticationResultsReader`.

### 37. DNSSEC authenticated-data flag in the DNS tool

- **Status:** Missing. The DNS lookup uses `Dns.GetHostEntryAsync` (`iTerminal.Infrastructure/Services/NetworkTools/NetworkToolService.cs`), which returns addresses and no authenticated-data flag. Nothing reads DNSSEC state. Terms `dnssec`, `authenticated data`, `\bAD bit\b` and `DnsQuery` are not found.
- **Fits:** a query path in `NetworkToolService` that sends one DNS query, asking for DNSSEC data, to a resolver the user names, and shows whether that resolver set the flag. The verdict says the flag is the resolver's claim, as RFC 4035 requires for a stub. A check of the chain itself is a separate and larger item.
- **Seen in:** RFC 4035 ([RFC 4035](https://www.rfc-editor.org/rfc/rfc4035.html)), sections 3.2.3 and 4.9.3, read in part. A recursive server sets the flag only when it treats the whole answer as authentic, and a non-validating stub must not rely on it unless it got the answer from a trusted recursive server over a secure channel.
- **Unverified:** the validation procedure in section 5 (not read); the later updates named on the search page (RFC 4470, 6014, 6840, 8198, 9077 and 9520), not read.

### 72. DMARC aggregate report reader (RFC 9990)

- **Status:** Missing. Nothing reads a DMARC aggregate report, the XML file that a receiving mail server sends to a domain owner. The receiver's `Authentication-Results` line (item 13) is the only DMARC-related text the app reads. Terms `aggregate report`, `feedback report`, `policy_published`, `report_metadata`, `rfc 9990` and `rfc 7489` are not found; `dmarc` matches a comment only.
- **Fits:** a pure XML reader in `iTerminal.Application.Formats/Services`, beside `AuthenticationResultsReader`, shown in the F3 text view for an XML file whose root is `feedback` in the DMARC namespace. It lists each record's source address, message count, disposition and the DKIM and SPF results, as the report's own figures. A report is what the receiver says it saw, so the verdict follows the rule of item 13.
- **Seen in:** RFC 9990, "Domain-based Message Authentication, Reporting, and Conformance (DMARC) Aggregate Reporting", published May 2026 as a Standards Track document, which obsoletes RFC 7489. It defines an XML report whose root is `feedback`, with the sections `report_metadata`, `policy_published` and one or more `record` entries, an XML schema in Appendix A and a sample report in Appendix B ([RFC 9990](https://www.rfc-editor.org/rfc/rfc9990.html)).
- **Unverified:** how the reports are packed in mail attachments (compressed or not); the element names below the top-level sections (from the page summary, not the schema).

### 78. MTA-STS policy and SMTP TLS reporting record check

- **Status:** Missing. Nothing reads the `_mta-sts` or `_smtp._tls` TXT records or the policy file. The email-domain audit of security-tools 3.3 reads SPF, DMARC and DKIM only. Terms `mta-sts`, `tls-rpt`, `tlsrpt`, `STSv1` and `_smtp` are not found, and the DNS tool has no TXT query (`TXT` is not found in `NetworkToolService`).
- **Fits:** the DNS tool gains a TXT query, and a service in `iTerminal.Infrastructure/Services/NetworkTools` reads the two records and fetches the policy over HTTPS on a background task. Both are network calls, so the check runs only when the user names the domain, and the dialog says that only the domain name is sent. The verdict gives the policy's mode and says that it is the domain's own statement.
- **Seen in:** RFC 8461, MTA-STS, Standards Track, September 2018: a `_mta-sts` TXT record begins with `v=STSv1` and carries an `id`, and the policy is served at the well-known HTTPS path of `mta-sts.<domain>`. The policy fields are the version, the mode (`enforce`, `testing` or `none`), the allowed MX hosts and `max_age` ([RFC 8461](https://www.rfc-editor.org/rfc/rfc8461.html)). RFC 8460, SMTP TLS Reporting, Standards Track, September 2018: a `_smtp._tls` TXT record begins with `v=TLSRPTv1` and names the report destinations in `rua`, and the reports are JSON ([RFC 8460](https://www.rfc-editor.org/rfc/rfc8460.html)).
- **Unverified:** the meaning of `max_age` and the `id` change rule (summarised, not read in full).

### 79. DANE TLSA record reader

- **Status:** Missing. Nothing queries or decodes a TLSA record, and the DNS tool reads A and PTR records only (security-tools 3.3). Terms `TLSA`, `DANE` and `DNSSEC` (in the DNS tool) are not found.
- **Fits:** a pure decoder in `iConsole` for the four TLSA fields, fed by a DNS query through the DNS tool, and a comparison with the certificate that the TLS endpoint inspector (security-tools 3.3) reads. A TLSA answer is shown only with its DNSSEC status, which item 37 would supply, because DANE depends on DNSSEC.
- **Seen in:** RFC 6698, DANE TLSA, Standards Track, August 2012, which defines the TLSA record and says DANE relies on DNSSEC. Its four fields are the certificate usage (0 to 3), the selector (0 or 1), the matching type (0, 1 or 2) and the certificate association data ([RFC 6698](https://www.rfc-editor.org/rfc/rfc6698.html)). A search result says RFC 7671 updates it with operational guidance ([RFC 7671](https://rfc-editor.org/rfc/rfc7671.html)), which was not fetched.
- **Unverified:** the RFC 7671 update (search result only); the current values of the usage and selector fields (the IANA registry was not read).

### 105. Encrypted Client Hello signal in the HTTPS DNS record

- **Status:** Missing. The DNS lookup asks for addresses and pointers only (`iTerminal.Infrastructure/Services/NetworkTools/NetworkToolService.cs`), so nothing shows whether a host publishes an Encrypted Client Hello configuration. Terms `\bech\b`, `SVCB`, `HTTPS record`, `ECHConfig`, `Encrypted Client Hello`, `RRType` and `DnsRecordType` are not found.
- **Fits:** an HTTPS record query in `NetworkToolService`, read for the `ech` parameter and shown as a fact about the domain's DNS: the record's priority and whether it carries the parameter. A set of records where some carry the parameter and some do not is flagged with the RFC's downgrade warning, as a hint. The verdict says that the record is the domain's own statement, not the result of a connection.
- **Seen in:** RFC 9848, "Bootstrapping TLS Encrypted ClientHello with DNS Service Bindings", a Standards Track document of March 2026. It defines the `ech` SvcParam (key number 5) for SVCB and HTTPS records, requires a client to finish SVCB resolution before it sends a ClientHello, and warns that an RRSet with some records carrying `ech` and some without is open to a downgrade ([RFC 9848](https://www.rfc-editor.org/rfc/rfc9848.html)).
- **Unverified:** the wire layout of SVCB and HTTPS records (RFC 9460, named but not fetched); the layout of the ECH configuration value; whether the .NET resolver can ask for the HTTPS record type, or a raw DNS query is needed.

## SSH

### 40. ssh-audit scan of an SSH server (banner, host key and algorithms)

- **Status:** Missing. Nothing reads a remote SSH server's banner, host key or algorithm list. `NetworkToolService` has a TCP port check and an HTTP headers tool, and no SSH probe. The host keys the app records (`TrustedHostStore`, `iTerminal.Application/Services/TrustedHostStore.cs`) are the client's own trust decisions, which is a different check. Terms `ssh-audit`, `sshaudit`, `SSH-2.0` and `sshd_config` are not found in code; the `sshd_config` hit is in the syntax highlighter.
- **Fits:** a new `NetworkToolKind` beside the port check in `NetworkToolService`, run through `IExternalProcessRunner` with the host and port as separate arguments after `--`. It runs only against a host the user names and confirms, as the other network tools do. The tool is installed through `SystemToolRuntimeDependency` by a package manager; the PyPI and Docker forms are outside the runtime-dependency pattern. Its notes are shown in the tool's own words, never as a verdict on the host (security-tools section 5, rule 9). This is not the service audit of security-tools 3.6, which reads `sshd_config` on the local machine; this item reads a server from outside.
- **Seen in:** the ssh-audit README ([jtesta/ssh-audit](https://github.com/jtesta/ssh-audit)). The project is MIT-licensed. It reads the server banner, host key, key exchange, cipher, MAC and compression algorithms, and reports the weak or legacy ones. Its usage examples pass a host and a port and no credentials. An exit code of 0 means every algorithm is considered secure in the standard audit. The latest dated release on the page is v3.9.0, dated 4 July 2026; the entry above it, v3.9.1-dev, has no date.
- **Unverified:** a Windows build (a search snippet names one on the releases page, not read); the statement that a scan needs no login (inferred from the usage examples, not stated).

### 70. OpenSSH certificate reader (user and host certificates, `-cert.pub`)

- **Status:** Missing. Nothing reads an OpenSSH certificate. `TrustedHostStore` records SSH host keys by their hash, and a certificate's key type (the `-cert-v01@openssh.com` forms) matches nothing. Terms `cert-authority`, `principals`, `ssh-ed25519-cert`, `ssh-rsa-cert` and `-cert.pub` are not found; `valid before` matches only the X.509 status text in `CertificateFormatter`.
- **Fits:** a pure parser in `iTerminal.Security`, beside `OpenPgpSignatureReader`, for a `-cert.pub` file or the certificate in a key line. The F3 view or the info strip shows the key ID, the principals, the validity window and the critical options and extensions as facts. A certificate that is valid by its own dates is not thereby trusted: trust comes from the CA key the user has chosen, which is the rule that publisher signatures already follow. It sits beside the SSH key inspector in security-tools section 3.4.
- **Seen in:** the `ssh-keygen` manual on the OpenBSD site, which describes the `-V` validity syntax (absolute times, relative times, `always` and `forever`, and seconds since the epoch written as a hex number), the `critical:` and `extension:` forms, the named options such as `force-command` and `source-address`, and the named extensions such as `permit-pty` ([ssh-keygen](https://man.openbsd.org/ssh-keygen)). The protocol document `PROTOCOL.certkeys` in the OpenSSH repository has a last commit dated 7 May 2025 ([commit record](https://api.github.com/repos/openssh/openssh-portable/commits?path=PROTOCOL.certkeys&per_page=1)). Its text could not be fetched; the field list comes from search snippets of older mirror copies only.
- **Unverified:** the field order and the binary encoding of a certificate (the protocol text was not read in full, so the snippet field list is only a lead); whether the format changed after the 2025 commit.

### 110. SSH agent loaded identities (`ssh-add -l`, read-only)

- **Status:** Missing. Nothing reads the keys that an SSH agent holds. Terms `ssh-add`, `ssh-agent` and `SSH_AUTH_SOCK` are not found.
- **Fits:** a read-only list in a service in `iTerminal.Application/Services`, run through `IExternalProcessRunner` as `ssh-add -l -E sha256` with a fixed argument list, on a background task, and shown in a dialog or the System Info dialog as one row per key: its type and fingerprint. The list shows fingerprints only; `-L` prints public key material and is not needed. The command changes no key and no agent state. Exit status 2 means the agent could not be reached, and is shown as "no agent" (a fact). The agent socket comes from the environment the app already has; the app does not start an agent.
- **Seen in:** the ssh-add manual page on OpenBSD (footer: OpenBSD-current, 23 December 2026). `-l` lists the fingerprints of the identities the agent holds; `-L` lists their public key parameters; `-E` chooses md5 or sha256 (sha256 by default); exit status 0 is success, 1 means the command failed, and 2 means ssh-add cannot contact the agent ([ssh-add](https://man.openbsd.org/ssh-add)).
- **Unverified:** the output of the Windows OpenSSH agent (not checked).

## Secrets and credentials

### 16. Secret Service key for the password manager on Linux (and the macOS keychain)

- **Status:** Partly. `PasswordManager` seals its generated key and its verifier under the app's Data Protection keys (`IDataProtector`, `iTerminal.Infrastructure/Services/PasswordManager.cs`), which on Windows are protected by the user's DPAPI. Its source comment says that elsewhere the keys are "only as private as the folder they are kept in".
- **Still missing:** no call to the freedesktop Secret Service and no macOS keychain call, so on those systems the key sits in the app's folder. Terms `secret-service`, `libsecret`, `keychain`, `CredentialManager`, `CredRead` and `ProtectedData` match nothing in the code.
- **Fits:** a platform store behind an `I*Service` in `iTerminal.Application/Services`, asked for the key by `PasswordManager`, with a one-time move of an existing folder key into the store and no change to the password database. The key is stored as one item in the user's keyring, labelled with the app's name and a purpose attribute; it is never stored in `Settings`, a URL, a log line or a command line (CLAUDE.md). A Secret Service prompt cannot be answered in a terminal, so the store must refuse and say how to unlock, not wait.
- **Seen in:** the freedesktop Secret Service API, draft version 0.2. Collections and items each hold a secret, lookup attributes and a label. `Unlock` returns the objects it could unlock at once, and may return a prompt for the rest. The specification requires neither a master password nor access control ([specification](https://specifications.freedesktop.org/secret-service/latest-single)).
- **Unverified:** the date of the Secret Service draft (the fetched page is dated 20 November 2026, and a search summary gave 8 April 2026); whether the API can unlock with a known secret without a prompt ([xdg-specs issue 74](https://gitlab.freedesktop.org/xdg/xdg-specs/-/issues/74)); the macOS keychain (the Apple page fetched gave only its title, and no Apple keychain reference was read).

### 30. Constant-time comparison for secret values

- **Status:** Partly. Keys and plaintext buffers are wiped with `CryptographicOperations.ZeroMemory` in `FileEncryptionService` and `PasswordManager`. `CryptographicOperations.FixedTimeEquals` is called once, in `TokenMatches` in `iTerminal.Application/Services/Sharing/FileShareRequestHandler.cs` (line 143), to compare a file-share token.
- **Still missing:** a shared helper. Any future comparison of a one-time code or a MAC would use `SequenceEqual` or `==` unless a helper exists. The password verifier compares a decrypted constant after AES-GCM has authenticated it, so no attacker-supplied value is compared there.
- **Fits:** a helper in `iTerminal.Application/Services`, beside the TOTP check (security-tools 3.4) or a token check in the remote drives.
- **Seen in:** the Microsoft Learn reference for `CryptographicOperations.FixedTimeEquals`, which says the comparison takes time that depends on the lengths and not the values, returns false early only for different lengths, and is fixed-time when both inputs are the same buffer ([FixedTimeEquals](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.cryptographicoperations.fixedtimeequals)). Its sibling `ZeroMemory` is documented on the same class ([ZeroMemory](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.cryptographicoperations.zeromemory)). The Microsoft page on `SecureString` advises against it for new development, so no item proposes it ([SecureString](https://learn.microsoft.com/en-us/dotnet/fundamentals/runtime-libraries/system-security-securestring)).
- **Not found (for the missing part):** `SecureString` (the only text match is `ConvertTo-SecureString` in a PowerShell string).

### 32. Passkey unlock for the password manager

- **Status:** Missing. No WebAuthn, passkey, FIDO or CTAP term appears, and the vault unlocks with the master secret only (`PasswordManager.cs`).
- **Fits:** a second unlock method beside the master secret, which stays as the recovery path, behind an `I*Service` in `iTerminal.Application/Services`. The console app has no browser, so the client side would need a native bridge to a platform authenticator. That bridge was not researched, and this item does not propose sealing the vault key with an authenticator.
- **Seen in:** the W3C Web Authentication Level 3 Recommendation, published 25 August 2026, with six editors listed and a W3C copyright notice. It succeeds Level 2 (2021) and describes an API for web pages, so its text does not describe a console program ([WebAuthn Level 3](https://www.w3.org/TR/webauthn-3/)).
- **Not found:** `webauthn`, `passkey`, `fido`, `ctap` and `authenticator`.
- **Unverified:** that the page has had no substantive change since the 26 May 2026 Candidate Recommendation (search summary); whether an authenticator can derive a key (the PRF or hmac-secret extensions), which was not read.

### 44. Keep key material out of swap and core dumps

- **Status:** Missing. The derived keys and decrypted buffers are zeroed (`CryptographicOperations.ZeroMemory` in `FileEncryptionService` and `PasswordManager`), but nothing locks their pages in RAM or clears the process's dumpable flag. Terms `mlock`, `VirtualLock`, `VirtualAlloc`, `dumpable`, `setrlimit` and `prctl` are not found. The `RLIMIT` text in a Wikipedia URL matches only as a substring.
- **Fits:** a small platform helper in `iTerminal.Application/Services` (not `iConsole`, since it makes platform calls), used by `FileEncryptionService` and `PasswordManager` on the key buffers. On Linux it calls `mlock` through the libc import pattern (`LinkService`). Locking can fail on a limit, so the failure is ignored and zeroing stays the main step. Clearing the dumpable flag affects ptrace and `/proc` for the whole process and is a larger decision for the maintainer. On Windows, `ProtectedMemory` would encrypt a buffer in place with DPAPI, so the key would be decrypted for each use.
- **Seen in:** the mlock(2) page, man-pages 6.19 ([mlock(2)](https://man7.org/linux/man-pages/man2/mlock.2.html)). Locked pages stay in RAM and are not paged to swap; an unprivileged caller is limited by `RLIMIT_MEMLOCK` and needs `CAP_IPC_LOCK`; locks are not inherited by a fork child and are removed by `execve` or exit. The PR_SET_DUMPABLE page, man-pages 6.19 ([PR_SET_DUMPABLE](https://man7.org/linux/man-pages/man2/PR_SET_DUMPABLE.2const.html)): the flag decides whether a signal that dumps core produces a core file and whether `ptrace` can attach; 1 is the normal value and 0 means not dumpable. The .NET ProtectedMemory page, updated 27 May 2026 ([ProtectedMemory](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.protectedmemory)) describes the wrapping of the Windows DPAPI as `Protect` and `Unprotect`.
- **Unverified:** whether `ProtectedMemory` exists in .NET 11 (the fetched page lists .NET Framework versions only); the Windows `VirtualLock` behaviour; whether locked pages are left out of a core dump; the default `RLIMIT_MEMLOCK` on the target systems.

### 45. Clipboard history and cloud-sync exclusion for copied secrets (Windows)

- **Status:** Missing. Windows clipboard history and cloud sync take what the app copies. The text clipboard (`WindowsTextClipboardService` in `iTerminal.Infrastructure/Services/Clipboard/TextClipboardServices.cs`) writes `CF_UNICODETEXT` only, and the file clipboard registers `Preferred DropEffect` only. Nothing copies a password today: no clipboard call exists in `PasswordManager` or its dialogs, so the item matters once a secret copy exists (security-tools 3.4, clipboard auto-clear). Terms `ExcludeClipboard`, `CanIncludeInClipboardHistory`, `CanUploadToCloudClipboard` and `clipboard history` are not found.
- **Fits:** a flag on the Windows text clipboard write, set by the caller for a secret and written as the three registered formats beside the text. The `RegisterClipboardFormat` call is the one `WindowsFileClipboardService` already makes. Linux and macOS: no equivalent is sourced here, so the item is Windows only.
- **Seen in:** Microsoft Learn, Clipboard Formats, updated 15 April 2025 ([Clipboard formats](https://learn.microsoft.com/en-us/windows/win32/dataxchg/clipboard-formats)). Three registered names: `ExcludeClipboardContentFromMonitorProcessing` (any data; keeps every format out of history and sync); `CanIncludeInClipboardHistory` (a DWORD, 0 keeps every format out of history, 1 asks for inclusion); and `CanUploadToCloudClipboard` (a DWORD, 0 keeps every format from sync). The names are obtained with `RegisterClipboardFormat`.
- **Unverified:** how each Windows release treats the three formats (the page names no version); the Linux and macOS equivalents (not sourced).

### 62. KeePass database header inspector (KDBX)

- **Status:** Missing. Nothing recognises a KeePass database or reads its header. Terms `kdbx`, `keepass`, `KdfParameters` and `argon2` are not found. The password manager (security-tools section 2) has its own format and does not read KeePass files.
- **Fits:** a pure header reader in `iTerminal.Security`, beside the OpenPGP packet reader and tested in `iTerminal.Security.Test`, shown for `.kdbx` files in the F3 info strip or the properties dialog. The outer header is stored in plain form, so the reader needs no password. It shows the format version, the cipher, the compression flag and the key derivation function with its named parameters, and it stops there: it never asks for the master key, never decrypts the payload and never lists an entry. Test files are generated by the test itself, never a real database.
- **Seen in:** the KDBX layout page on keepass.info, which describes a signature, a version field, a typed outer header, a SHA-256 and an HMAC-SHA-256 of the header, and an encrypted payload ([KDBX](https://keepass.info/help/kb/kdbx.html)). The page says the header hashes protect integrity, not secrecy. The KDBX 4.1 changes page says 4.1 came with KeePass 2.48 and points to a separate complete specification ([KDBX 4.1](https://keepass.info/help/kb/kdbx_4.1.html)).
- **Unverified:** the header field numbers and byte layout, which were read from the summary of the layout page and must be checked against the full specification; the header format of the older KDBX versions (not read).

### 63. SOPS encrypted-file marker (SOPS)

- **Status:** Missing. Nothing recognises a file encrypted with SOPS. Terms `sops`, `getsops` and `ENC\[` are not found.
- **Fits:** a read-only hint in the F3 info strip for YAML, JSON, ENV and INI files, from a pure detector in `iTerminal.Security`. It reports that the file is SOPS-encrypted and lists the key services named in its metadata (age, PGP and the cloud key services), and never shows a decrypted value. It never decrypts, never calls a key service and never uses a key. The detector needs the metadata block's key name first (see unverified).
- **Seen in:** the SOPS README on GitHub, which gives the MPL-2.0 licence, the file formats (YAML, JSON, ENV, INI and binary) and the key services (age, PGP, AWS KMS, GCP KMS and Azure Key Vault) ([SOPS README](https://raw.githubusercontent.com/getsops/sops/main/README.rst)). The release record shows version v3.13.3, published on 23 July 2026 ([release API](https://api.github.com/repos/getsops/sops/releases/latest)). The docs overview links to its usage pages and does not name the block ([SOPS docs](https://getsops.io/docs/)).
- **Unverified:** the name of the metadata block and its fields (not shown in the pages read); the `ENC[...]` value form (search snippet only).

### 80. Password rules check against NIST SP 800-63B-4

- **Status:** Partly. `StrengthMeter.Rate` (`iConsole/Controls/StrengthMeter.cs`) rates a password from its length and its character classes, with a short built-in list of common words, and `PasswordManagerDialog` shows the rating beside the password fields. The rating never blocks a password.
- **Still missing:** a check against a blocklist of compromised or common values that blocks a password; the minimum of 15 characters for a single-factor secret; and the rule that keeps paste allowed. The rating adds points for mixed character classes, and NIST says a verifier must not require composition rules, so the rating should not be read as NIST guidance. Terms `zxcvbn`, `pwned` and `breach` match nothing; `blocklist` matches only an Azure storage block list, which is unrelated.
- **Fits:** a pure rule function in `iConsole` beside `StrengthMeter`, with its result shown in `PasswordManagerDialog`. A blocklist file in the data folder is the maintainer's choice, and the entries are never sent to a service. Paste stays allowed (item 81).
- **Seen in:** NIST SP 800-63B-4, section 3.1.1 on passwords: a single-factor password of at least 15 characters, 8 when it is one factor of a multi-factor sign-in, a maximum of at least 64 characters, a blocklist that verifiers SHALL check, no composition rules, and paste allowed ([NIST SP 800-63B-4](https://pages.nist.gov/800-63-4/sp800-63b/authenticators)). A search summary dates the final revision July 2025 ([NIST SP 800-63B-4](https://csrc.nist.gov/pubs/sp/800/63/B/4/final)), which the CSRC page did not confirm.
- **Unverified:** the July 2025 date (search summary); the current size of the common-words list.

### 96. Recovery shares for the vault key (SLIP-0039)

- **Status:** Missing. The vault key is sealed under the Data Protection keys, and no code splits a secret into shares. Terms `shamir`, `slip.?0039` and `secret sharing` match nothing. `PasswordManager.cs` already says that when those keys are gone (another user, a wiped profile) the file cannot be opened again, so a lost profile means a lost vault.
- **Fits:** a pure split and combine in `iConsole` with its tests in `iConsole.Test`, a service in `iTerminal.Application` and a dialog in `iTerminal.Presentation.Xaml`. The shares are shown once, and the user writes them down or stores each share where they choose. The app keeps none of them: they never enter `Settings`, the vault table or a log line. This is a new secret channel, so the dialog must say where each share goes, as security-tools section 5, rule 4 requires.
- **Seen in:** the SLIP-0039 specification, final, created 18 December 2017. It splits a secret byte by byte over GF(256), in up to 16 groups with up to 16 members each, adds a three-word checksum to each share, and can encrypt the secret with a passphrase using a Feistel network with PBKDF2-HMAC-SHA256. The specification says a passphrase cannot be checked, so a wrong passphrase still gives a valid-looking secret; the dialog must explain this ([SLIP-0039](https://github.com/satoshilabs/slips/blob/master/slip-0039.md)).
- **Unverified:** a Python reference implementation and its licence, named in search snippets and not read; whether a .NET port exists.

## Terminal output

### 47. Terminal escape neutralisation in displayed file text

- **Status:** Partly. The log view reads the colour and style codes and drops every other control sequence (`AnsiText` in `iConsole/Helper/LogHighlighting.cs`, used by `iConsole/Controls/LogView.cs`). Window titles and notifications are cleaned by `TerminalSequences.Sanitize` (`iConsole/Services/TerminalSequences.cs`), hyperlink targets are percent-encoded (`iConsole/Display/Hyperlinks.cs`), three readers strip control characters from their own text (`ShellLinkReader`, `AuthenticationResultsReader` and `BoundedFileReader`), a paste into the text editor loses them (`iConsole/Controls/Editors/TextEditorControl.cs`), and the name mask flags control characters in file names (`FileDisguise`).
- **Still missing:** nothing removes or shows the escape character in the F3 text viewer or its text model. `iConsole/Model/TextModel.cs` and the viewer controls hold no control-character filter (no match for `IsControl` or `\u001b`). The path from the file on disk to the draw call was not traced, so whether escape bytes reach the output is unverified. If they do, the terminal interprets them, which is the case CWE-150 describes.
- **Fits:** a pure function in `iConsole/Helper`, beside `TerminalSequences.Sanitize`, that gives each control character a visible form, applied when a viewer shows the text. It changes what is drawn and not the bytes on disk, so the editor's save path is unaffected. A test in `iConsole.Test` would cover it.
- **Seen in:** the MITRE entry for escape, meta or control sequences, CWE 5.0 (page dated 28 October 2026). Terminal ANSI codes are its best-known case, its effects run from colour changes to moving the cursor, clearing the screen and fake prompts, and an allowlist of printable characters is the recommended mitigation ([CWE-150](https://cwe.mitre.org/data/definitions/150.html)). The xterm control-sequence reference, updated for patch #411 (23 August 2026): an OSC string ends with BEL or ST, and OSC 52 sets the clipboard or, with a query, reads it. The control can be disabled by the `allowWindowOps` resource ([ctlseqs](https://invisible-island.net/xterm/ctlseqs/ctlseqs.html)). The app writes OSC 52 itself (`iConsole/Services/Osc52TextClipboardService.cs`), so a file's sequence would reach the same clipboard path.
- **Unverified:** the F3 draw path (not traced); the default of `allowWindowOps` (not reached in the fetched text); which terminals honour OSC 52.

### 81. Paste guard for text that reaches a shell

- **Status:** Partly. `TextBox.InsertText` turns line breaks into spaces and keeps only the characters it allows (`iConsole/Controls/TextBox.cs`). `TextEditorControl` keeps line feeds and tabs and drops other control characters (`iConsole/Controls/Editors/TextEditorControl.cs`). Several dialogs collapse a paste to one line with `PasteHelper.SingleLine` (`iTerminal.Infrastructure/Helper/PasteHelper.cs` or its neighbour: use the name `PasteHelper.SingleLine` only).
- **Still missing:** text that the app writes to a shell, or a paste that the child shell receives while the terminal is lent (Ctrl+O), is not checked for line breaks or control characters, and no code turns on bracketed paste mode. The emulator accepts `?2004h` from a child program (`iConsole.Test/Emulation/TerminalEmulatorModesTest.cs`), but no code sends the `ESC [ 200 ~` and `ESC [ 201 ~` markers around a paste. Terms `bracketed`, `2004` and `paste guard` match comments and labels only.
- **Fits:** a pure guard beside `ClipboardKeys.NormalizeLineBreaks` in `iConsole/Helper/`, used on the app's own sends to a shell, after the send path is confirmed. A multi-line paste asks first with a y/n in the footer, as the other confirmations do. For a shell the app does not write to, the host terminal decides, and the item says so.
- **Seen in:** the xterm control sequences document, which defines bracketed paste mode (private mode 2004): `CSI ? 2004 h` turns it on, `CSI ? 2004 l` turns it off, and pasted text is wrapped in `ESC [ 200 ~` and `ESC [ 201 ~` ([ctlseqs](https://invisible-island.net/xterm/ctlseqs/ctlseqs.html)). The page was updated for XTerm Patch 413, dated 1 December 2026 on the page.
- **Unverified:** whether a terminal removes control characters inside a paste, because the xterm page does not say so; the year bracketed paste first appeared, which search results gave as 2002 and 2005.

## Linux sandboxing

### 21. Landlock restriction for a launched program (Linux only)

- **Status:** Partly. The shell session runs under `bwrap`: `iTerminal.Application/Services/Shell/SessionSandboxes.cs` binds the filesystem read-only (`--ro-bind / /`) and can unshare the network (`--unshare-net`). The setting is `TerminalSandbox`, with default `none`. `ProcessContainerSandbox` runs through the MXC SDK. Both are for the shell session only.
- **Still missing:** the Landlock part. No Landlock, `no_new_privs` or `prctl` call exists. The only match is a test that asserts the name `landlock` is refused (`iTerminal.Core.Test/Services/Shell/SessionSandboxSelectionTest.cs`, lines 58 and 79).
- **Fits:** a small helper that the launcher starts through `IExternalProcessRunner`. The helper reads the ABI version and drops the rights the kernel does not know, as the kernel documentation advises. The restriction must be applied in the child before it runs the program: Landlock cannot be removed from the process that applies it, and children inherit it, so applied in iTerminal it would restrict the app itself. The dialog says what the restriction does not stop: the kernel page says `stat` and `chmod` cannot yet be restricted, and that pipes, sockets and namespace files under `/proc` are not restricted directly. Windows and macOS have no equivalent.
- **Seen in:** Landlock, the kernel's userspace documentation, described for kernel 7.4.0-rc3, a development version. It lists ABI versions 1 to 12 (ABI 1 from Linux 5.13), restricts file access, TCP ports (from ABI 4), UDP ports (ABI 10), scopes (ABI 6) and capabilities and namespaces (ABI 12), stacks up to 16 layers and passes the restriction to children ([Landlock](https://docs.kernel.org/userspace-api/landlock.html)).
- **Unverified:** the licence of the kernel documentation; which ABI version a given distribution kernel carries.
- **Waits on:** the opt-in sandbox decision of security-tools section 7.

## Web requests

### 93. RFC 9421 HTTP message signature reader (read-only), then signing

- **Status:** Missing. Nothing reads or writes `Signature-Input` or `Signature` headers. `AwsSignatureV4` (`iTerminal.Infrastructure/Services/Cloud/AwsSignatureV4.cs`) signs S3 requests with a different scheme, and the HAR viewer (`iTerminal.Application.Formats/Har/HarDocumentParser.cs`) shows headers but not signature parameters. Terms `Signature-Input`, `Accept-Signature`, `RFC 9421`, `HttpMessageSign` and `RequestBuilder` are not found. The term `message.?signature` matches only the mail header name `ARC-Message-Signature` in the syntax highlighter.
- **Fits:** a reader in `iTerminal.Application.Formats/Har/`, beside `HarDocumentParser`, that lists for each HAR entry the signature label, the covered components and the parameters. Verification needs a key, which comes from the vault and never from a URL. Signing would follow the request builder of security-tools 3.3.
- **Seen in:** RFC 9421, "HTTP Message Signatures" (February 2024, Proposed Standard): the two header fields, an optional `Accept-Signature` field, components taken from header fields and derived values, the optional parameters `created`, `expires`, `nonce`, `alg`, `keyid` and `tag`, and a recommendation (not a requirement) to include `created` ([RFC 9421](https://www.rfc-editor.org/rfc/rfc9421)).
- **Unverified:** the verification section of the RFC, which the fetch read only in part, so a required parameter there is not ruled out.

## Backup

### 92. restic repository header inspector (read-only)

- **Status:** Missing. Nothing reads a restic repository, so a backup folder shows no format version, no key files and no key-derivation parameters. Terms `restic`, `kopia`, `\bborg\b`, `backup repo` and `pack file` are not found. The word `backup` matches editor and archive code only, and none of that code reads a repository.
- **Fits:** a pure parser in `iTerminal.Application.Formats`, beside the age header reader (item 75). It reads `config` and the JSON files in `keys`, which need no password, and checks that each stored file name equals the lowercase SHA-256 of its content, except `config`. The output is a list of facts in the F3 viewer. It never decrypts.
- **Seen in:** restic documentation, "100 references" (stable): repository formats 1 and 2 (the example uses 2); data is AES-256 in CTR mode with a Poly1305-AES MAC; key files are JSON with scrypt parameters and a salt, and hostname and username are stored in plain text; most file names are the SHA-256 of their content, and `config` is the exception; files are written once ([restic docs](https://restic.readthedocs.io/en/stable/100_references.html)). Release: restic v0.20.0, published 19 November 2026, marked Latest ([releases](https://github.com/restic/restic/releases/latest)).
- **Unverified:** restic's licence (the releases page fetched does not state it); whether format 2 is unchanged in v0.20.0 (the page covers older notes).

## Sanitisation

### 23. Sanitisation category and record for a wipe

- **Status:** Partly. `SecureWipeService` (`iTerminal.Application/Services/Wipe/SecureWipeService.cs`) has `WipePattern.Random`, `ThreePass` (zeros, ones, random, which the comment ties to the DoD 5220.22-M scheme) and `SevenPass`. The wipe dialog states what an overwrite cannot reach (`file-operations.md`).
- **Still missing:** a sanitisation category, in the terms NIST uses, stated for each run; and a record of which method was applied to which path, because the wipe leaves no report.
- **Fits:** a label in the wipe dialog's result (`SecureWipeDialog`), and an optional note in the evidence notebook through `IEvidenceNotebookService.AddTextAsync` (`iTerminal.Application/Services/Evidence/`), which already keeps notes and a SHA-256 per copied file (`panels-and-drives.md`). A note holds the paths and the method name, never the wiped contents.
- **Seen in:** NIST SP 800-88 Revision 2, Guidelines for Media Sanitization, published September 2025 and superseding Revision 1 of 17 December 2014 ([NIST SP 800-88r2](https://csrc.nist.gov/pubs/sp/800/88/r2/final)). The CSRC page defines no categories.
- **Not found (for the missing part):** `800-88`, `degauss`, `crypto erase`, `cryptographic erase` and `media sanitiz`. `purge` matches only the recycle bin's delete for good.
- **Unverified:** the category names Clear, Purge and Destroy, and the statement that degaussing is now a purge technique. Both come from search summaries, because the NIST PDF did not come through as text.

## Detection and testing aids

### 98. EICAR test file writer, to check scanner wiring

- **Status:** Missing. Nothing writes the standard anti-malware test file, so a user cannot check that the Defender scan, or a later ClamAV engine (security-tools 3.2), is connected without a real sample. The term `eicar` matches nothing.
- **Fits:** a command in `iTerminal.Application/Services/Defender/` that writes the test file into a folder the user chooses, after a y/n in the footer. The string is built in code, so the app never downloads a sample, and it never runs the file. The end-to-end suite replaces the scanner with `SandboxServices`, because a real scan would reach the real machine (`CLAUDE.md`, tests rule).
- **Seen in:** the EICAR download page. The standard test file is 68 bytes, with optional trailing whitespace up to 128 bytes in total. Scanners that support it should detect a file that begins with the standard string and is exactly that length. The page warns that scanners may quarantine the file and that the download is at the user's own risk ([EICAR](https://www.eicar.org/download-anti-malware-testfile/)).
- **Unverified:** none beyond the page.

### 100. AIDE integrity check on demand (runtime dependency)

- **Status:** Missing. The file integrity monitor of security-tools 3.7 is a proposal, and no code runs an external integrity checker. The term `\baide\b` matches nothing.
- **Fits:** the runtime-dependency pattern in `runtime-dependencies.md`. A service in `iTerminal.Application` runs an installed `aide` through `IExternalProcessRunner`, using the user's own configuration and database, and shows the count of added, removed and changed entries. The app neither creates nor updates the database unless the user runs the command. An absent program gives a plain message. No job runs it on a timer unless a setting asks for it.
- **Seen in:** the AIDE repository. It describes AIDE as a tool for monitoring file system changes, under GPL-2.0, and its README gives version 0.19. The page shows no release tag or date ([AIDE](https://github.com/aide/aide)). The program is called, not bundled, so the GPL applies to the program only.
- **Unverified:** the release date. A search snippet dates 0.19 to 5 April 2025, which is more than a year old, so the project's activity must be checked before the item is built. The `--check` option and its output format were not read from the manual page.

## Timestamps

### 7. RFC 3161 timestamp check for evidence

- **Status:** Partly. `Rfc3161` (`iTerminal.Application/Services/Timestamps/Rfc3161.cs`) builds and reads the time-stamp request and response, and `ITimestampAuthority.cs` in the same folder sends only the SHA-256 digest to the authority named by the `EvidenceNotebook.TimestampAuthority` setting. `EvidenceNotebookService` checks each stamp with `Rfc3161.IsValidFor` (`iTerminal.Application/Services/Evidence/EvidenceNotebookService.cs`). The stamp is on by default; see the open issue for the maintainer.
- **Still missing:** a check of a token the user supplies from outside the notebook. No other use of `Rfc3161` or `TimeStampResp` was found outside the notebook code.
- **Fits (for the missing token check):** the evidence bundle in security-tools 3.1, as an optional step that checks a token against the bundle's manifest. Parsing a token needs the ASN.1 reader in security-tools 3.5. A request sends data to a time-stamp authority, so it is opt-in and the dialog says what is sent (security-tools section 5, rule 8).
- **Seen in:** RFC 3161, a Proposed Standard from August 2001 updated by RFC 5816, which defines how a client asks a time-stamp authority for a token and how the authority answers ([RFC 3161](https://www.rfc-editor.org/rfc/rfc3161)).
- **Not found (for the missing part):** `TimeStampToken`, `TimeStampResp` used outside the notebook, `tsa certificate`.
- **Unverified:** a search snippet says the authority receives a hash and not the file; this is not verified against the RFC text.

## Suggested order

Ranked by value to iTerminal for the active items. The top of the list is read-only status and detection work that uses existing seams; runtime-installed tools come after the in-process readers.

1. Item 47: neutralise escape sequences in the F3 text viewer (Partly; the change is small and removes a terminal-injection path).
2. Item 81: paste guard and bracketed paste markers on the app's own sends to a shell.
3. Item 104: the audit log read (Linux and macOS, read-only; see the audit items in the auditing group).
4. Item 103: Defender health status (`Get-MpComputerStatus`).
5. Item 86: Defender exclusion check for one path.
6. Item 42: immutable and append-only flags, with the macOS Locked row (mapping unverified).
7. Item 107: FileVault status (`fdesetup status`).
8. Item 108: SIP status (`csrutil status`), once the command is confirmed on a Mac.
9. Item 80: password rule check (blocklist and minimum length) in `iConsole`.
10. Item 82: vulnerability lookups from a local database of advisories (see its group).
11. Item 62: KeePass header inspector (pure reader, no decryption).
12. Item 63: SOPS encrypted-file marker (pure detector, no decryption).
13. Item 95 and item 94: the malware and file-triage readers (pure, read-only).
14. Item 98: EICAR test file writer, to check scanner wiring.
15. Item 110: `ssh-add -l` agent list (read-only, no key material shown).
16. Item 56: Linux audit subsystem status (`auditctl -s`).
17. Item 58: Windows root store listing (read-only).
18. Item 83: Linux file capabilities status (read-only, after the value layout is checked).
19. Item 102 and item 52: signature checks for macOS code and the detached signatures (see the signatures group).
20. Item 51: systemd unit exposure audit (`systemd-analyze security`).
21. Item 71 and item 67: inventory and vulnerability triage (see those groups).
22. Items 33, 39 and 10: signature and provenance readers.
23. Item 7: the token check for a time-stamp token supplied from outside the notebook.
24. The rest of the active items in their groups, in the order they appear above.

## Covered elsewhere

These are the candidates that another document or item already covers, so this document does not add them as new items. The security-tools sections are in `Documentation/security-tools.md`, which another agent maintains.

| Candidate | Covered by |
| --- | --- |
| Windows permissions and persistence review | security-tools 3.6 |
| TLS endpoint inspector and email DNS audit (SPF, DMARC, DKIM) | security-tools 3.3 |
| SSH key inspector, TOTP, clipboard auto-clear, certificate request generation | security-tools 3.4 |
| ClamAV engine behind the scan dialog | security-tools 3.2 |
| File integrity monitor (as a feature, not the AIDE runtime call) | security-tools 3.7 |
| Evidence bundle | security-tools 3.1 |
| ASN.1 reader | security-tools 3.5 |
| Rules on consent, network use and new secret channels | security-tools section 5 (rules 4, 8 and 9) |
| Opt-in sandbox decision | security-tools section 7 |


## Open issue for the maintainer

- **Default-on time-stamp authority.** The notebook stamps each evidence entry by default. The registration of `Rfc3161TimestampAuthority` is in `iTerminal.Composition/iTerminalApplicationBuilderExtension.cs` (line 345). `EvidenceNotebookService.StampAsync` (`iTerminal.Application/Services/Evidence/EvidenceNotebookService.cs`, line 350) checks only that a stamper is registered, and stamps are written at lines 154 and 333. `DefaultAuthority` in `ITimestampAuthority.cs` (line 30) names `https://freetsa.org/tsr`, which is used when the setting is unset. This sends a file digest to a third party by default, and it conflicts with security-tools section 5, rule 8 (opt-in network use, described before it happens). The maintainer should decide whether the default becomes off, or the first use asks for consent.

## Totals

- Highest item number used: 112.
- Active items: 109 (21 Partly, 88 Missing).
- New items added in this run: 107 to 112.

## Verification notes

- Status was checked by a term search of `iConsole/`, `iTerminal.Application/`, `iTerminal.Presentation/` and `iTerminal.Infrastructure/` at commit `61bf425c` on branch `claude/review-agents-file-managers-3d0dee`. Known false matches are noted in the items they affect (for example, `csaf` matching `TCSAFLUSH`).
- Items in the groups Hardening, Certificates and revocation, DNS and mail, SSH, Secrets and credentials, Terminal output, Linux sandboxing, Web requests, Backup, Sanitisation and Detection and testing aids were drafted from the research pass of this run. Their dates and version numbers are as the sources showed them when read. Any date or version that a later reader cannot confirm is marked unverified in its item.

### Surveys after the first pass

#### Survey 2: Kernel and host status, LUKS, Git configuration, CSV export, Windows shadow copies and logging, and PAM lockout

**Topics and basis.** Read-only status of Linux kernel hardening (CPU vulnerability files, the taint flag, the Yama ptrace setting), LUKS status, the Git configuration of a repository before git runs in it, a formula guard for CSV export, Windows shadow-copy and PowerShell logging status, and PAM account lockout. Date: 2027-01-01. Basis: official documentation (kernel.org, man pages, the Git manual, OWASP and Microsoft Learn), not run-time behaviour. Sources that are only a search snippet are marked unverified. Not-found convention: a case-insensitive grep of `*.cs` over `iConsole/`, `iTerminal.Application/`, `iTerminal.Presentation/` and `iTerminal.Infrastructure/`, with `iTerminal.Presentation.Xaml/`, `iTerminal.Security/` and `iTerminal.Application.Formats/` added, on branch `feature/sun-quake-swiss-air-widgets` at commit `56c1c4fc`. The first pass has no survey heading, so it is counted here as Survey 1. Status check: the 30 Not-found lines of the Missing items were searched again, and no status changed. The hits were generic words (`known`, `good`, `hash`) or comments. Security-tools section 2 does not list the Windows BitLocker status that the app already reads (see the covered list).

**Research table for this survey**

| Candidate | Kind | Official link | Version and date | Features | Source of each feature |
| --- | --- | --- | --- | --- | --- |
| Kernel CPU vulnerability status files | Linux kernel documentation | [hw-vuln index](https://docs.kernel.org/admin-guide/hw-vuln/index.html); [Spectre](https://docs.kernel.org/admin-guide/hw-vuln/spectre.html) | Pages show kernel 7.4.0, no date | Per-issue files under one sysfs folder; states Not affected, Vulnerable and Mitigation | Spectre page (file paths and states); index (issue list, no path) |
| Kernel taint flag | Linux kernel documentation | [Tainted kernels](https://docs.kernel.org/admin-guide/tainted-kernels.html) | Page shows kernel 7.4.0, no date | Zero means not tainted; the value is a bit field; bits 0, 9 and 12 named | The page |
| Yama ptrace scope | Linux kernel documentation | [Yama](https://docs.kernel.org/admin-guide/LSM/Yama.html) | Page shows kernel 7.4.0, no date | Values 0 to 3 and their meaning; writing needs CAP_SYS_PTRACE | The page |
| cryptsetup status and dump actions | Man page (cryptsetup, GPL-2.0-or-later, not read) | [cryptsetup(8)](https://man7.org/linux/man-pages/man8/cryptsetup.8.html); [luksDump](https://man7.org/linux/man-pages/man8/cryptsetup-luksDump.8.html) | Page is the 2.9.0-git development snapshot dated 2026-12-13; release 2.8.9 named in a search snippet only (unverified) | `status` takes a mapping name; `luksDump` takes a device; dump actions for LUKS, TCRYPT, BitLocker and OPAL | cryptsetup(8) page; luksDump page (search snippet only) |
| Git sanitised clone and protected configuration | Git manual | [gitsecurityboundary](https://git-scm.com/docs/gitsecurityboundary) | Page shows Git 2.98.0 | `--no-local` clone leaves out configuration and hooks; repository configuration gets no protection | The page; `core.fsmonitor` and `core.hooksPath` from a search snippet only ([SonarSource](https://www.sonarsource.com/blog/securing-developer-tools-git-integrations)) |
| CSV formula injection | OWASP community page (CC BY-SA 4.0) | [CSV Injection](https://community.owasp.org/attacks/CSV_Injection) | Copyright 2026 on the page | Trigger characters; quoting and prefix defences and their limits in Excel | The page |
| vssadmin list shadows | Microsoft Learn command reference | [vssadmin list shadows](https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/vssadmin-list-shadows) | Updated 2026-02-16 | Syntax with `/for` and `/shadow`; no parameter lists every copy | The page (privilege and output not read) |
| PowerShell script block logging | Microsoft Learn | [about_Logging_Windows](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.core/about/about_logging_windows) | PowerShell 7.6 page, updated 2026-01-19 | Event 4104 in `PowerShellCore/Operational`; policy value `EnableScriptBlockLogging`; Protected Event Logging; credentials can be logged | The page; Windows PowerShell 5.1 log name from a search snippet of [about_Logging](https://learn.microsoft.com/powershell/module/microsoft.powershell.core/about/about_logging) (unverified) |
| PAM account lockout | Linux-PAM man page | [pam_faillock(8)](https://man7.org/linux/man-pages/man8/pam_faillock.8.html); [faillock.conf(5)](https://man7.org/linux/man-pages/man5/faillock.conf.5.html) | Linux-PAM 1.7.4; faillock.conf(5) from a search snippet only | `deny`, `unlock_time`, `dir` and `silent`; default tally folder `/run/faillock` | pam_faillock(8) page; faillock.conf(5) (search snippet, defaults not read) |

**Kernel status (Linux)**

**113. CPU vulnerability mitigation status (Linux, read-only)**

- **Status:** Missing. No code reads the per-issue CPU vulnerability files.
- **Fits:** a file read in `LinuxSystemProbes` (`iTerminal.Application/Services/SystemInfo/LinuxSystemProbes.cs`), beside the other kernel reads, shown as a list of issue and state in the System Info dialog. It runs on a probe task, never on a key handler. The row states what the kernel reports, and is not a verdict on the machine.
- **Seen in:** the kernel's Spectre page, which names `/sys/devices/system/cpu/vulnerabilities/spectre_v1` and `spectre_v2` and the states Not affected, Vulnerable and Mitigation, with the method named ([Spectre](https://docs.kernel.org/admin-guide/hw-vuln/spectre.html)). The index lists the issues covered, for kernel 7.4.0 ([index](https://docs.kernel.org/admin-guide/hw-vuln/index.html)).
- **Not found:** `cpu/vulnerabilities`, `mitigation`, `meltdown`. The `spectre` hits are doc comments in three iConsole controls (`LiveTable`, `Sparkline` and `ProgressGroup`) that name a third-party library.
- **Unverified:** the file names of the other issues (only the Spectre files were read); whether a standard account can read them.

**114. Kernel taint flag (Linux, read-only)**

- **Status:** Missing. No code reads `/proc/sys/kernel/tainted`.
- **Fits:** a read in `LinuxSystemProbes`, shown as the number and the names of the bits set, with no verdict. A taint shows that a proprietary or out-of-tree module is loaded, or that the kernel has logged a warning.
- **Seen in:** the kernel's tainted-kernels page, for kernel 7.4.0. Zero means not tainted; any other value is a bit field, with bit 0 for a proprietary module, bit 12 for an out-of-tree module and bit 9 for a kernel warning ([Tainted kernels](https://docs.kernel.org/admin-guide/tainted-kernels.html)).
- **Not found:** `tainted`, `kernel/tainted`.
- **Unverified:** the bit table for kernels older than the page's own version; the decoder script the page names (not read).

**115. Yama ptrace restriction status (Linux, read-only)**

- **Status:** Missing. No code reads `/proc/sys/kernel/yama/ptrace_scope`.
- **Fits:** a read in `LinuxSystemProbes` of the value 0 to 3, with its meaning as a fact, and "not present" when the file is missing. The app never writes it, because writing needs CAP_SYS_PTRACE.
- **Seen in:** the Yama documentation, kernel 7.4.0. Value 0 is the classic rule, 1 limits attaching to descendants unless a process names a debugger, 2 is admin only, and 3 turns ptrace off and cannot be changed once set ([Yama](https://docs.kernel.org/admin-guide/LSM/Yama.html)).
- **Not found:** `yama`, `ptrace_scope`, `\bptrace\b`.
- **Unverified:** the kernel version that added value 3 (the page does not say); whether the file exists on systems without Yama.

**Encryption**

**116. LUKS and dm-crypt status (Linux, read-only)**

- **Status:** Missing. Nothing reads an open LUKS or dm-crypt mapping or a LUKS header.
- **Fits:** a read-only row in the disk manager (Alt+F9) or in `LinuxSystemProbes`, run through `IExternalProcessRunner` with a fixed argument list: `cryptsetup status <name>` for a mapping, the name taken from the mappings the system lists. A header dump (`luksDump`) needs a device path and reads key-slot data, so it stays out of this item. If the program is absent the row says so; nothing is installed, which follows the pattern in `runtime-dependencies.md`.
- **Seen in:** the cryptsetup(8) page, the 2.9.0-git development snapshot dated 2026-12-13. `status` takes a device-mapper name and not a device path; `luksDump` takes a device and dumps the header ([cryptsetup(8)](https://man7.org/linux/man-pages/man8/cryptsetup.8.html)). The `luksDump` page is a search snippet only ([luksDump](https://man7.org/linux/man-pages/man8/cryptsetup-luksDump.8.html)).
- **Not found:** `luks`, `cryptsetup`, `dm-crypt`, `dmsetup`.
- **Unverified:** whether `status` and `luksDump` need root (the page read does not say); the output layout of `status`; the release 2.8.9 date, which comes from a search snippet.

**Git**

**117. Git configuration check before git runs in a repository (Git)**

- **Status:** Missing. The app runs `git` in the folder it is given, and passes no `-c` configuration option. `GitService` (`iTerminal.Infrastructure/Services/Git/GitService.cs`) calls git for `rev-parse`, `show`, `log`, `remote` and other subcommands with none.
- **Fits:** a pure parser of the repository's `.git/config` text in `iTerminal.Application`, beside `GitDriveService`, that lists the settings which make git run a program (`core.fsmonitor`, `core.hooksPath` and the filter drivers) as facts. It runs before the Git client or the `git://` drive reads a repository the user has just opened. A second part passes `-c core.fsmonitor=false` on the app's own git calls, so a repository's setting cannot run from a status read; the change is the maintainer's to accept.
- **Seen in:** the Git security-boundary manual, Git 2.98.0 as the page shows. A clone made with `--no-local` copies the objects without the configuration and the hooks, and repository-local configuration gets no protection from Git ([gitsecurityboundary](https://git-scm.com/docs/gitsecurityboundary)). The page does not name `core.fsmonitor` or `core.hooksPath`; a search snippet names them for `git status` ([SonarSource](https://www.sonarsource.com/blog/securing-developer-tools-git-integrations)).
- **Not found:** `hooksPath`, `fsmonitor`, `no-local`, `safe.directory`, `.git/hooks`.
- **Unverified:** that `core.fsmonitor` runs on `git status` and that `core.hooksPath` changes hook lookup (from the search snippet, the git-config(1) page was not read); the protected-configuration list in git-config(1).

**Export**

**118. CSV formula guard on CSV export (Partly)**

- **Status:** Partly. `CsvExport` quotes a field that holds a comma, a double quote or a line break, and doubles its double quotes (`iTerminal.Application.Formats/Csv/CsvExport.cs`, `NeedsQuotes` and `Quote`).
- **Still missing:** a guard for a field that starts with `=`, `+`, `-`, `@`, a tab, a carriage return or a line feed, which a spreadsheet can read as a formula. Not found: `csv injection`, `formula injection`, `EscapeCsv`, `CsvEscape`. The `formula` hits are in the office editor and the unit converter, not the CSV writer.
- **Fits:** `CsvExport.Quote`, or one step in `TableExport` (`iTerminal.Application.Formats/Csv/`). The choice between a prefix character and a tab inside the quotes is the maintainer's, because the OWASP page says neither is fully reliable when Excel re-saves the file.
- **Seen in:** the OWASP CSV Injection page, copyright 2026, licence CC BY-SA 4.0. It lists the trigger characters and the defences, and it names their limits ([CSV Injection](https://community.owasp.org/attacks/CSV_Injection)).
- **Unverified:** the character list of the OWASP ASVS control, which a secondary summary gives as slightly different; not read from the standard.

**Windows**

**119. Volume shadow copy status (Windows, read-only)**

- **Status:** Missing. Nothing lists the volume shadow copies of a drive. The one hit, a comment in `SecureWipeService`, is not a feature.
- **Fits:** a read-only line in `WindowsSystemProbes`, or in the drive row of the disk manager (Alt+F9), run through `IExternalProcessRunner` as `vssadmin list shadows /for=<drive>` with the drive letter checked first. It shows the text the command prints. The app never creates or deletes a copy.
- **Seen in:** the Microsoft Learn page for `vssadmin list shadows`, updated 2026-02-16. It gives the syntax with `/for` and `/shadow`, and says that the command without parameters lists every copy on the computer ([vssadmin list shadows](https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/vssadmin-list-shadows)).
- **Not found:** `vssadmin`, `shadow copy`, `ShadowCopy`.
- **Unverified:** whether a standard account can run the command (the page read gives syntax only); the output layout.

**120. PowerShell script block logging policy status (Windows, read-only)**

- **Status:** Missing. Nothing reads the PowerShell logging policy.
- **Fits:** a read-only row in the system security status, beside the Defender health item (103). It reads the policy value from the registry, never writes it, and shows Enabled, Not configured or an unreadable value, with the event log where events go. The row says that enabling the setting records script contents, which can include credentials.
- **Seen in:** Microsoft Learn, "about_Logging_Windows", the PowerShell 7.6 page, updated 2026-01-19. It gives event 4104 in `PowerShellCore/Operational`, the value `EnableScriptBlockLogging` under the PowerShellCore policy key, and Protected Event Logging, and it warns that logged content can hold credentials ([about_Logging_Windows](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.core/about/about_logging_windows)).
- **Not found:** `ScriptBlock`, `4104`, `PowerShellCore`.
- **Unverified:** the Windows PowerShell 5.1 policy path and log name (`Microsoft-Windows-PowerShell/Operational`), which come from a search snippet of [about_Logging](https://learn.microsoft.com/powershell/module/microsoft.powershell.core/about/about_logging) and were not read; whether a standard account can read the key.

**Accounts and PAM**

**121. PAM account lockout status (Linux, read-only)**

- **Status:** Missing. Nothing reads the lockout settings of the PAM stack.
- **Fits:** a read-only part of the Linux account review (security-tools 3.6), or of `LinuxSystemProbes`, that reads `/etc/security/faillock.conf` and the PAM files under `/etc/pam.d/` as text and shows the deny count, the unlock time and the tally folder as facts. The app never edits them.
- **Seen in:** the pam_faillock(8) page, Linux-PAM 1.7.4 ([pam_faillock](https://man7.org/linux/man-pages/man8/pam_faillock.8.html)). It names `deny`, `unlock_time`, `dir` and `silent`, and says that the default tally folder `/run/faillock` is cleared at reboot. It also warns that without `silent` a lock before sign-in can show whether an account exists. The settings file `faillock.conf(5)` is the preferred place for them ([faillock.conf](https://man7.org/linux/man-pages/man5/faillock.conf.5.html), search snippet).
- **Not found:** `faillock`, `pam_`, `login.defs`, `pwquality`, `/etc/security`.
- **Unverified:** the default values of `deny` and `unlock_time` (the pam_faillock page gives none, and faillock.conf(5) was not read); the PAM file layout of each distribution.

**Suggested order (new items only)**

1. Item 118: the CSV formula guard (Partly; a small change in the exporter, with the choice left to the maintainer).
2. Item 117: the Git configuration check and the `-c core.fsmonitor=false` option on the app's own git calls (covers every repository the user opens).
3. Item 120: PowerShell script block logging status (one registry read).
4. Item 119: shadow copy status (one fixed command).
5. Item 113: CPU vulnerability status (file reads).
6. Item 114: kernel taint flag (one file read).
7. Item 115: Yama ptrace status (one file read).
8. Item 116: LUKS status (an external program, so after the reads).
9. Item 121: PAM lockout status (best placed with the account review of security-tools 3.6).

**Covered elsewhere (candidates already in the app or in another item)**

| Candidate | Covered by |
| --- | --- |
| Windows BitLocker status | Built, no item: `GetBitLockerStatusAsync` in `iTerminal.Application/Services/Drives/DriveActionsService.cs`, with `BitLockerState` in `IDriveActionsService.cs`. Security-tools section 2 does not list it (for the maintainer). |
| Bidirectional and hidden characters in names | Item 12 (Partly) |
| Sigstore bundle found but not checked | Item 38 |
| OpenPGP version 6 packet reading | Built: `OpenPgpSignatureReader` (`iTerminal.Security/OpenPgp/`), no item |
| Grype as an image scanner | Item 14 (Trivy) |
| Kernel integrity measurement and module lockdown status | Items 41 and 35 |

**Candidates considered and skipped**

- Suricata and Zeek over a saved capture: not researched this pass; capture detail is in security-tools 3.3.
- rkhunter and chkrootkit: not researched; the upstream activity was not checked, so neither is added.
- SVG script and external references: not researched this pass.
- Bidirectional control characters in file content: overlaps item 12, which covers names only; a later pass can extend item 12.
- Syft: not researched (unchanged from the first pass).

**Totals for this survey**

- New items: 113 to 121 (8 Missing, 1 Partly).
- Active items after this survey: 118 (22 Partly, 96 Missing).
- Items whose status changed: none.
- Unverified items: 113, 114, 115, 116, 117, 118, 119, 120 and 121 each name their unverified points; none is fully verified on a run-time basis.
