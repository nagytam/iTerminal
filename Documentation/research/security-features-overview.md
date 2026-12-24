# Security features overview for iTerminal

> Historical record, written before the XAML migration. `iTerminal.Core` has since been split into `iTerminal.Domain`, `iTerminal.Application`, `iTerminal.Infrastructure` and `iTerminal.Presentation`; `iTerminal.Presentation.Dialogs` became `iTerminal.Presentation.Xaml`, and the end-to-end suite `iTerminal.Test` became `iTerminal.Xaml.Test`. The findings keep the names of that time.

This document collects security features and tools that could suit iTerminal, a dual-pane file manager and terminal. It is a research record, not a plan. Each item has one current status: Missing (not built), Partly (some of it is built, the rest is listed), or Built. The prior record of what iTerminal already has, and of the features proposed before this document, is `Documentation/security-tools.md`. This document does not repeat it; it cites its sections as "security-tools N.N".

## What iTerminal already has

The capabilities in security-tools.md section 2 were checked by file existence on branch `docs/research-overviews` at commit `41d889b2` on 2026-11-20. Every path below exists, and no status change was found.

- Checksums and hash manifests: `iTerminal.Core/Services/Checksums/ChecksumService.cs`, `iTerminal.Core/Dialogs/HashManifestDialog.cs`.
- Publisher signatures: `iTerminal.Core/Services/Signing/SignatureService.cs`.
- File encryption: `iTerminal.Core/Services/Encryption/FileEncryptionService.cs`.
- Hash reputation: `iTerminal.Core/Services/Reputation/HashReputation.cs`.
- Malware scan: `iTerminal.Core/Services/Defender/DefenderScanService.cs`.
- Secure wipe: `iTerminal.Core/Services/Wipe/SecureWipeService.cs`.
- Password manager and host trust: `iTerminal.Core/Services/PasswordManager.cs`, `iTerminal.Core/Services/TrustedHostStore.cs`.
- Executable analysis: `iTerminal.Core/Services/Executables/` (PE, ELF and Mach-O analysers).
- Alternate data streams: `iTerminal.Core/Services/Streams/StreamAttributeService.cs`.
- Elevation: `iTerminal.Core/Services/Elevation/ElevationService.cs`.
- Certificates and hex view: `iConsole/Certificates/`, `iConsole/Controls/HexViewer.cs`.
- Duplicates and file disguise: `iTerminal.Core/Services/Duplicates/`, `iTerminal.Core/Services/Security/FileDisguiseChecker.cs`.
- Metadata strip and binary diff: `iTerminal.Core/Dialogs/StripMetadataDialog.cs`, `iTerminal.Core/Dialogs/BinaryDiffView.cs`.
- AI panel tools: `iTerminal.Core/AI/AiPanelTools.cs`.

## Proposed features

There are 32 items. Each appears once, under its group, with its latest status. Item numbers are the numbers given when the item was first surveyed and are not renumbered. Where an item's evidence or status changed after a later pull, the latest status is the one shown, and the earlier text is kept only where it still gives a fact.

### Integrity

#### 1. BLAKE3 digest

- **Status:** Missing. `ChecksumAlgorithm` has MD5, SHA-1, SHA-256 and SHA-512 only (`iTerminal.Core/Services/Checksums/ChecksumService.cs`). `ChecksumAlgorithm` and `IncrementalHash` are present, as the fit line shows.
- **Fits:** `ChecksumService` (the enum, `Algorithms`, `NameOf`), and the algorithm lists in `ChecksumDialog` and `HashManifestDialog`. The .NET 11 namespace has no BLAKE3 type, so a package or a port is needed, which is the maintainer's choice. A BLAKE3 manifest would not verify with `sha256sum`, so the manifest format needs its own algorithm name.
- **Sources:** BLAKE3 README, which names a public-domain (CC0 1.0) or Apache-2.0 licence and points to the design paper and the C2SP specification ([BLAKE3](https://github.com/BLAKE3-team/BLAKE3)). Latest release 1.8.7, dated 20 August ([releases](https://github.com/BLAKE3-team/BLAKE3/releases)).
- **Size:** not estimated in the survey. Effort note: a small change to the checksum enum, once a maintained implementation is chosen.
- **Not found:** `blake`, `blake3`.
- **Unverified:** the year of BLAKE3 release 1.8.7 (the fetched page shows no year).

#### 17. Known-good file set (NIST NSRL RDS)

- **Status:** Missing. Nothing holds a set of known file hashes, so no file can be marked as a catalogued, unmodified file.
- **Fits:** a read-only lookup over the hashes that `ChecksumService` already computes, used by `HashManifestDialog` (verify) and `DuplicateFinderService` to label a row as in the set. It must never be labelled "safe": the NIST page says some entries are malicious tools, so a hit means the bytes match a catalogued file and nothing more. The set is large, so it would be an on-demand data pack following the Whisper pattern in `runtime-dependencies.md` (a pinned URL, with the size and SHA-256 checked by `VerifiedDownload`), once its terms allow it.
- **Sources:** NIST NSRL page, updated 31 July 2026. The Reference Data Set holds file fingerprints of known, traceable software, some of it malicious, and no hash values of illicit data ([NSRL](https://www.nist.gov/itl/csd/secure-systems-and-applications/national-software-reference-library-nsrl)).
- **Size:** not estimated in the survey. Effort note: waits on the NSRL terms.
- **Not found:** `nsrl`, `known-good`, `known good`.
- **Unverified:** the NSRL licence and terms (the page links a redistribution policy and a distribution schedule that were not read), the release signature, and the hash algorithms. A search summary says each release is digitally signed and that releases come quarterly (unverified).

#### 24. fs-verity status of a file (Linux only)

- **Status:** Missing. Nothing reads the fs-verity state of a file, and no `FS_IOC_` call exists.
- **Fits:** a read-only row in `PropertiesDialog` (Ctrl+F12), read by `FS_IOC_MEASURE_VERITY` through the libc import pattern that `LinkService` and `FreedesktopTrash` already use, on a background task like the other property reads. The row says "not enabled", or shows the digest and its algorithm. That is a fact about the disk, not a verdict on the file. Enabling verity writes a tree to the disk and can take a long time on a large file, so it would need a separate y/n in the footer, or stay out.
- **Sources:** the kernel's fs-verity documentation, described for kernel 7.4.0-rc3. `FS_IOC_MEASURE_VERITY` returns the digest in constant time; `FS_IOC_READ_VERITY_METADATA` has been available since Linux 5.12; ext4 and f2fs are supported from 5.4 and btrfs from 5.15. Without signatures the feature detects accidental corruption only, and authenticity needs a separate check ([fs-verity](https://docs.kernel.org/filesystems/fsverity.html)).
- **Size:** not estimated in the survey. Effort note: a read-only Linux row through a libc call the app already makes elsewhere.
- **Not found:** `fs-verity`, `fsverity`, `merkle`, `FS_IOC_`, `\bverity\b`. The libc import pattern appears in five files, so the P/Invoke route is established.
- **Unverified:** the ioctl numbers and the structure layouts, which the page did not give; whether the ext4 requirement has changed in later kernels.

#### 27. TUF signed metadata for self-update

- **Status:** Partly. A self-update downloads the release's `.msi` or portable archive, checks it against the `sha256` digest GitHub records, and checks its Authenticode signature (`iTerminal.Core/Services/Updates/UpdateService.cs` and `AuthenticodeVerifier.cs`; runtime-dependencies.md, Self-update).
- **Missing:** signed metadata for the release, signed by a key separate from the GitHub account, with expiry times, version numbers and a rollback check, so that one compromised account cannot change a file and its digest together.
- **Fits:** an `IUpdateMetadataVerifier` in `iTerminal.Core/Services/Updates`, run by the update check before a download, with the trusted root key carried in the installer and never in `Settings` or a URL. Systems other than Windows get only a notice today (runtime-dependencies.md), so the first effect is on Windows.
- **Sources:** the TUF specification, version 1.0.37, last modified 8 October 2026. It names four top-level roles (root, targets, snapshot and timestamp) and an optional mirrors role, and states no licence on the fetched page ([TUF specification](https://theupdateframework.github.io/specification/latest/)).
- **Size:** not estimated in the survey. Effort note: the largest trust decision in survey 4, needing a key bootstrap and rollback rules.
- **Not found:** `\btuf\b`, `update framework`, `root.json`, `targets.json`, `snapshot.json`, `timestamp.json`.
- **Unverified:** the role description of the timestamp key as an online key re-signed on a schedule (search summary only).

#### 28. Fuzzy hash for near-duplicate files

- **Status:** Missing. Duplicates are found by size and then by exact SHA-256 only (`iTerminal.Core/Services/Duplicates/DuplicateFinderService.cs`), so a file that differs by a few bytes from another is never reported as related.
- **Fits:** a pure digest and difference function in `iConsole` (a folder beside `iTerminal.Security`), and a "similar" mode in `DuplicateFinderService` that shows the score with the threshold it used. It must not feed `ChecksumService`, whose results are exact. The score is a hint about two files and never proof that they share an origin or that either is harmful. The class `FuzzyMatcher` in `iConsole/Helper` is a text-completion matcher and is not this.
- **Sources:** the TLSH repository ([trendmicro/tlsh](https://github.com/trendmicro/tlsh)). Its LICENSE file grants a choice of Apache License 2.0 or BSD 3-Clause ([LICENSE](https://raw.githubusercontent.com/trendmicro/tlsh/master/LICENSE)). The README says a digest needs at least 50 bytes, begins with `T1` and is compared with a difference score in which 0 means almost identical.
- **Size:** not estimated in the survey. Effort note: a pure function, after a licence choice between Apache-2.0 and BSD-3-Clause and a test corpus.
- **Not found:** `tlsh`, `ssdeep`, `sdhash`, `fuzzy hash`, `locality sensitive`.
- **Unverified:** the TLSH release date (the page lists tag 5.0.2 with a date that reads "10/07/2026", which can be read two ways and has no release section); a NuGet package `Tlsh.net` named by a search result, whose licence and upkeep are unverified; ssdeep was not checked, because the search returned nothing on it.

### Encryption

#### 2. Argon2id key derivation for `.enc` files

- **Status:** Missing. The file format has one key derivation id (`KdfPbkdf2Sha256 = 1`), and the reader refuses any other id as unsupported (`FileEncryptionService`, header byte 6, and the format table in file-operations.md).
- **Fits:** `FileEncryptionService`. A header that names a memory cost would need the same bounds as the iteration count (`MinIterations`, `MaxIterations`), or a hostile file could exhaust memory.
- **Sources:** RFC 9106 (Informational, September 2021), which recommends Argon2id when the threat model is unknown, gives two parameter sets with four lanes (one pass with 2 GiB, or three passes with 64 MiB), and recommends a 128-bit salt ([RFC 9106](https://www.rfc-editor.org/rfc/rfc9106)). The .NET 11 namespace lists `Rfc2898DeriveBytes` and no Argon2 type, so a package is needed ([System.Security.Cryptography](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography?view=net-11.0)). Konscious.Security.Cryptography.Argon2 1.3.1 is MIT-licensed and implements Argon2d, Argon2i and Argon2id; its last release is dated 19 June 2024, more than a year before this survey, so its upkeep must be checked before adoption ([NuGet](https://www.nuget.org/packages/Konscious.Security.Cryptography.Argon2)). A NuGet package is shipped, not downloaded, so it does not follow the runtime-dependency pattern.
- **Size:** not estimated in the survey. Effort note: needs a package and bounds in the header.
- **Not found:** `argon`, `scrypt`. `kdf` and `pbkdf2` match `FileEncryptionService`, which uses PBKDF2 only.
- **Related:** Argon2 verification of stored hashes is security-tools 3.5. This item is a different use, a key for files, and is not a duplicate.

#### 29. Encrypted folder drive (Cryptomator-style vault)

- **Status:** Missing. Encryption works per file (`FileEncryptionService`, one `.enc` beside each file), so an encrypted folder cannot be browsed as a folder and no folder vault exists.
- **Fits:** a new URL scheme, following the checklist in panels-and-drives.md (the `Container` constant, a `Url` branch, a `ContentModelService.AddContentModel` case, a DI registration, `FolderUrlValidationModel.SupportedSchemes` and the Places page). The vault passphrase comes from a password-manager entry, never from a URL, and the vault's key material and configuration sit in files inside the vault folder, not in `Settings`.
- **Sources:** the Cryptomator security documentation, which describes file contents encrypted with AES-GCM in 32 KiB chunks, file names encrypted with AES-SIV using the parent directory's ID as associated data, and a configuration file named `vault.cryptomator`. The page names no format version and states no licence ([Cryptomator vault](https://docs.cryptomator.org/security/vault/)).
- **Size:** not estimated in the survey. Effort note: a new drive scheme and format, so a large change.
- **Not found:** `cryptomator`, `masterkey`, `vault.cryptomator`, `\bSIV\b`, `vault://`, `gocryptfs`, `encfs`.
- **Unverified:** Cryptomator format 8 and its introduction in Cryptomator 1.6.0 (19 October 2021), both from a search summary; the Cryptomator licence was not checked.

### Signatures and provenance

#### 3. ML-DSA signatures

- **Status:** Built. The in-process `.sig` format (`iTerminal-signature-v1 <rsa|ecdsa|mldsa> <base64>`) takes ML-DSA (FIPS 204) keys. `SignatureService` (`iTerminal.Application/Services/Signing/SignatureService.cs`) signs the file's SHA-256 digest as the ML-DSA message with an empty context, and verifies it with `MLDsa.VerifyData`. The key kind is read from the PKCS#8 algorithm OID (`DetectKeyKind`), not by probing. Where the platform lacks ML-DSA, the verdict is "could not check" and signing fails with a fixed English message naming ML-DSA; no other algorithm is substituted. Any other algorithm name is still reported as "could not check".
- **Fits (as built):** `SignatureService` (`DetectKeyKind`, `SignMlDsa`, `VerifyMlDsa`, and the `mldsa` arm of `VerifyPemAsync`), tested in `iTerminal.Core.Test/Services/Signing/SignatureServiceTest.cs`. The verdict is about the signature and the key the user supplies, not about trust.
- **Sources:** the MLDsa class reference, which states that the algorithm is specified by FIPS 204, that `IsSupported` depends on the platform, and that the class imports and exports PEM keys, signs and verifies data ([MLDsa](https://learn.microsoft.com/dotnet/api/system.security.cryptography.mldsa)). The fetched page shows no experimental note.
- **Size:** one more algorithm in the in-process format, using the platform API already in .NET 11. No dependency was added.
- **Not found (before this change):** `mldsa`, `ml-dsa`, `fips 204`, `post-quantum`, `pqc`, `mlkem`, `slhdsa`.
- **Unverified:** the build of `iTerminal.Application` reported no SYSLIB5006 warning on the ML-DSA calls, so no pragma was added. Whether .NET 11 marks the class experimental is not confirmed beyond that build result.

#### 6. C2PA content credentials viewer

- **Status:** Missing. There is no manifest reader. The word "manifest" in the code refers to hash manifests only.
- **Fits:** a read-only viewer for the image types the reader supports, placed in `iConsole` if a managed reader exists, or in `iTerminal.Core/Services` for a native one. The reference implementation is Rust. A .NET build would call its C interface, which is a native library: shipped, or installed on demand under the runtime-dependency pattern if downloaded. That choice is the maintainer's. A verdict must say that a signature is valid for its issuer; whether to trust the issuer is the user's decision.
- **Sources:** the c2pa-rs README, dual-licensed MIT or Apache-2.0, which names version 2.4 of the C2PA specification and says the library reads and validates manifests as well as signing them ([c2pa-rs](https://github.com/contentauth/c2pa-rs)). The most recent release on the page is the C interface, c2pa-c-ffi v0.92.2, published 16 November (2026, per the release notes on the page) ([releases](https://github.com/contentauth/c2pa-rs/releases)).
- **Size:** not estimated in the survey. Effort note: needs a native-library decision.
- **Not found:** `c2pa`, `jumbf`, `content credential`, `provenance`.
- **Unverified:** a Rust crate version of 0.90.17 (search snippet); the image types the reader supports (the README does not list them, so check before building).

#### 9. in-toto attestation check

- **Status:** Missing. Nothing reads an attestation (a `Statement` with its `subject` digests and `predicateType`), and no subject digest is compared with a file.
- **Fits:** a pure JSON reader in `iConsole` for the statement, a subject check in `iTerminal.Core/Services/Checksums` that uses `ChecksumService` for the file's SHA-256, and an F3 viewer that recognises a statement by its `_type` field rather than by file name. A matching digest says the file is the one the statement names, and nothing about whether the builder is trusted; the verdict has to say so (security-tools section 5, rule 9). Checking the signature on the envelope is a separate step that needs a decision on the verifier.
- **Sources:** the in-toto Attestation Framework repository, which describes a format specification with maintainer-vetted predicates, says the project is still under development, and names language bindings for Go, Python, Rust and Java ([in-toto/attestation](https://github.com/in-toto/attestation)). Its latest release is v1.2.0, marked Latest ([releases](https://github.com/in-toto/attestation/releases)); the release notes for v1.1.0 give the statement type `https://in-toto.io/Statement/v1`. A search snippet says SLSA provenance is one of the in-toto predicate types ([SLSA blog](https://slsa.dev/blog/2023/05/in-toto-and-slsa)).
- **Size:** not estimated in the survey. Effort note: a new parser and a digest check; the format is still under development.
- **Not found:** `in-toto`, `intoto`, `slsa`, `attestation`, `provenance`. `cosign` and `sigstore` match only the publisher-signature code, which reports sigstore files as not checked.
- **Unverified:** the year of in-toto v1.2.0 (no year on the fetched page); the repository licence (the page names none); the SLSA predicate link (search snippet).

#### 10. Git commit and tag signature status

- **Status:** Partly (built in the pull that added `GitSignature`). `%G?` is read in the git client's log and in the `git://` drive's commit entries, and a signed commit shows its letter (`[G]` in the client, a phrase in the drive's Detail). The signer name (`%GS`) is now read too (2026-11-26 change): the commit entries of the `git://` drive name the signer in their Detail, and `GitCommit.Signer` carries it. Still missing: tag signatures, the key (`%GK`), and a check that gpg or ssh verification costs little on a 100-commit log. The earlier note: the history of the `git://` drive read `%H`, `%h`, `%ct` and `%s` (`iTerminal.Core/Services/Git/GitDriveService.cs`, the `log` format near line 142; the HEAD line near line 94 reads `%H`, `%ct` and `%s`). The `GitCommit` record of the git client's log (`iTerminal.Core/Model/Git/GitCommit.cs`) holds a short hash, subject, author and relative date with no signature field. A signed commit therefore looks like any other.
- **Fits:** the format string in `GitDriveService` (adding `%G?` and `%GS`), a field on `iTerminal.Core/Model/Git/GitCommit.cs`, and the history listing of the `git://` drive. A letter `G` says the signature checks against a key in the user's keyring; it does not say the key is trusted, which is the rule the publisher-signature check already follows.
- **Sources:** the git pretty-formats manual, which documents Git 2.54.0 and says the text is unchanged through 2.56.1 ([pretty-formats](https://git-scm.com/docs/pretty-formats)). `%G?` prints one letter: G good, B bad, U good with unknown validity, X good but expired, Y good made by an expired key, R good made by a revoked key, E cannot be checked, N no signature. `%GS` prints the signer's name, `%GK` the signing key, `%GF` its fingerprint, `%GT` the trust level and `%GG` the raw output of the verifier.
- **Size:** not estimated in the survey. Effort note: one format string and a model field, with no new dependency.
- **Not found:** `show-signature`, `%G?`, `verify-commit`, `verify-tag`, `gitsign`, `gpgsig`, `commit signature`, `signature status`.
- **Unverified:** whether git runs the verifier once for each signed commit (a cost on a 100-commit listing), and whether SSH-signed commits give the same letters.

#### 11. PDF signature inspector

- **Status:** Partly. Commit `64c93224` (#692, "Show embedded PDF signatures and their verification in the F3 viewer") adds `iConsole/Pdf/PdfSignatureReader.cs`, which finds the `/ByteRange` and signature dictionaries, checks whether the signed bytes still match, and checks the signer's chain with revocation off (`NoCheck`). The F3 viewer shows a "Digital signatures" section (`iConsole/Dialogs/FileViewerDialog.cs`).
- **Still missing:** the PAdES profile, the revocation check and the signer's trust decision, as the file-operations write-up states.
- **Earlier state:** at commit `fcc5640e` nothing in `iConsole/` or `iTerminal.Core/` read a PDF signature dictionary, its byte range or its signer. The first step only lists what is there. A listed signature is a fact about the file, never a verdict that it is valid.
- **Sources:** ETSI EN 319 142-1, the PAdES part 1 (baseline), which the search results give as version 1.2.1 dated 2024 ([ETSI EN 319 142-1](https://www.etsi.org/deliver/etsi_en/319100_319199/31914201/01.02.01_60/en_31914201v010201p.pdf)). The Adobe copy of the PDF 1.7 reference was over the fetch size limit and was not read (no link recorded).
- **Size:** not estimated in the survey. Effort note: waits on a readable copy of the PAdES text.
- **Not found (at commit `fcc5640e`):** `/ByteRange`, `/Sig`, `pades`, `xades`, `PdfSignature`, `digital signature`. The one `pades` hit is inside the word "Spades" in a game. `/ByteRange` now matches `PdfSignatureReader`.
- **Unverified:** every PAdES detail, because the fetched PDF could not be read as text. A search snippet says the signature dictionary holds `Filter`, `SubFilter`, `ByteRange` and `Contents`, and that the byte range covers the file except the signature value (unverified).

#### 22. OpenPGP signature packet reader

- **Status:** Built. `iTerminal.Security/OpenPgp/OpenPgpSignatureReader.cs` reads the first signature packet of a detached signature, armored or binary, for versions 3, 4 and 6: version, signature type, public-key and hash algorithms, creation time, and the issuer fingerprint or key ID. `SignatureService` reads the file once before gpg runs and puts the packet on the gpg verdict (`SignatureVerdict.Packet`); `SignatureDialog` shows it as two facts lines under the gpg verdict. Parser tests use a gpg 2.4.9 v4 signature and hand-built v3 and v6 packets.
- **Left out on purpose:** key lookup, cryptographic verification, trust decisions, and cleartext-signed messages. gpg's verdict is still the only check; the packet line is a fact about the file, and the keyring rule of publisher signatures still applies (file-operations.md). A version 6 signature carrying an Issuer Key ID subpacket has it ignored and flagged.
- **Sources:** RFC 9580, OpenPGP, a Proposed Standard of July 2024, which obsoletes RFC 4880, 5581 and 6637. Its section 5.2.3 sets the layout of version 4 and version 6 signature packets: the version, the signature type, the algorithm IDs, the hashed and unhashed subpackets (with 4-octet lengths in version 6), a salt in version 6 and the algorithm values. The packet tags are in a registry table in section 5 ([RFC 9580](https://www.rfc-editor.org/rfc/rfc9580.html)).
- **Size:** not estimated in the survey. Effort note: a pure parser that names the signer without gpg.
- **Not found:** `rfc 9580`, `rfc 4880`, `signature packet`, `packet tag`, `OpenPgpPacket`. `openpgp` matches only labels and comments.
- **Resolved on the 70fe8ad5 pass:** a version 6 signer is named by the issuer fingerprint (subpacket 33, which RFC 9580 section 5.2.3.35 says should be in every signature). The Issuer Key ID subpacket (16) must not appear in a version 6 signature (section 5.2.3.12), taken from the RFC's text as summarised, not read verbatim. The signature packet is tag 2, confirmed by the parser's tests against gpg output.

### Inventory

#### 4. CycloneDX SBOM reader

- **Status:** Missing as a reader. Nothing reads `bom.json`, `*.cdx.json` or `bom.xml`. Commit `4ad0edba` (#717) adds a writer, not a reader: `iTerminal.Core/Services/Dotnet/DotnetSolutionService.cs` (`GenerateSbom`, which writes `bomFormat` "CycloneDX" as XML or JSON), `iTerminal.Core/Model/Dotnet/SbomResult.cs`, and the S key of the solution viewer. The writer's output gives a reader test data.
- **Fits:** a parser in `iConsole` for the JSON and XML forms, an F3 viewer for those file names, and the component list as an input to the package check in security-tools 3.6.
- **Sources:** the CycloneDX overview, which names JSON, XML and Protocol Buffers as its formats and gives version 1.7 ([overview](https://cyclonedx.org/specification/overview/)); version 1.7 was released on 21 October 2025 ([announcement](https://cyclonedx.org/news/cyclonedx-v1.7-released)); the latest tag on the specification repository is 1.7.2, dated 17 September ([releases](https://github.com/CycloneDX/specification/releases/latest)).
- **Size:** not estimated in the survey. Effort note: a pure parser, and its component list feeds the package check in security-tools 3.6.
- **Not found (at commits before `4ad0edba`):** `cyclonedx`, `sbom`, `spdx`, `purl`, `.cdx`. At `4ad0edba` the term `cyclonedx` matches the writer.
- **Unverified:** the year of CycloneDX tag 1.7.2 (no year on the fetched page), and the licence of the specification (none named on the fetched pages). SPDX was not checked.

#### 26. OpenVEX statement reader

- **Status:** Missing. Nothing reads a VEX document, so a package or image report cannot say whether a listed vulnerability affects the product.
- **Fits:** a JSON reader in `iConsole` beside the CycloneDX reader (item 4), showing for each statement its product, vulnerability and status, with the author named. A statement is the publisher's claim, not a finding by iTerminal, and the verdict must say so (security-tools section 5, rule 9).
- **Sources:** the OpenVEX specification repository, which says the specification is a draft, is licensed CC0-1.0, uses the JSON-LD context `https://openvex.dev/ns/v0.2.0` and shows the status `fixed` in its example ([openvex/spec](https://github.com/openvex/spec)). The page shows no release tag.
- **Size:** not estimated in the survey. Effort note: a pure parser beside the CycloneDX reader, with the same test corpus idea.
- **Not found:** `openvex`, `\bvex\b`, `exploitability`, `csaf`.
- **Unverified:** the other status values (for example `not_affected`), because the status list was not reached; a search summary says the Go library go-vex v0.2.5 implements v0.2.0, and that Trivy and Grype accept OpenVEX files (both unverified).

### Triage

#### 5. Windows shortcut (.lnk) inspector

- **Status:** Partly (built in the pull that added `iTerminal.Application.Formats/Services/ShellLinkReader.cs`). F3 shows the target, relative path, arguments, working folder, description and icon of a `.lnk` file as text, with hints and no launching. Still missing: the info-strip line, decoding of the target ID list, and the extra-data blocks. The earlier note: there was no shell-link reader. `.lnk` appears only in the Windows run-as list (`ElevationService.WindowsRunAsExtensions`, `iTerminal.Core/Services/Elevation/ElevationService.cs`). Enter on a `.lnk` file goes to the system's default program (file-operations.md), so the target of a shortcut is seen only by running it. Commit `265f9aee` adds `Test/FileTypes/example.lnk`, a sample file and not a parser.
- **Fits:** a binary parser in `iConsole` (header, link target ID list, link info and string data), an F3 viewer, and an info-strip line. The parser reads the target, arguments and working folder as text and never resolves, follows or launches them.
- **Sources:** MS-SHLLINK, the Shell Link Binary File Format, last updated 21 November 2025 ([introduction](https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-shllink/99e8d0e5-5bc6-4aed-af37-da7f584f832a)). Its structures are a header, an optional target ID list, optional link info, optional string data and extra data ([structures](https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-shllink/747629b3-b5be-452a-8101-b9a2ec49978c)). The string data holds a name, a relative path, a working folder, command-line arguments and an icon location ([StringData](https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-shllink/17b69472-0f34-4bcf-b290-eccdb8de224b)).
- **Size:** not estimated in the survey. Effort note: a pure parser, reachable from F3, and it shows a target without running it.
- **Not found (at commit `41d889b2`):** `shelllink`, `IShellLink`. The term `.lnk` matches only the run-as list.

### Auditing

#### 7. RFC 3161 timestamp check for evidence

- **Status:** Partly. Commit `f283477a` (#703) stamps each evidence entry. `iTerminal.Core/Services/Timestamps/Rfc3161.cs` builds and reads the request and the response. `iTerminal.Core/Services/Timestamps/ITimestampAuthority.cs` sends only the SHA-256 digest to the authority named by the `EvidenceNotebook.TimestampAuthority` setting. `iTerminal.Core/Services/Evidence/EvidenceNotebookService.cs` checks each stamp with `Rfc3161.IsValidFor` (about line 237). The stamp is on by default; see the open issue for the maintainer below.
- **Still missing:** a check of a token the user supplies from outside the notebook, since no other use of `Rfc3161` or `TimeStampResp` was found.
- **Earlier state:** at commits `41d889b2` to `3ba7401f` there was no time-stamp request and no token check. "Timestamp" meant a file, quote or log time in the code.
- **Fits (for the missing token check):** the evidence bundle in security-tools 3.1, as an optional step that checks a token against the bundle's manifest. Parsing a token needs the ASN.1 reader in security-tools 3.5. A request sends data to a time-stamp authority, so it is opt-in and the dialog says what is sent (security-tools section 5, rule 8).
- **Sources:** RFC 3161, a Proposed Standard from August 2001 updated by RFC 5816, which defines how a client asks a time-stamp authority for a token and how the authority answers ([RFC 3161](https://www.rfc-editor.org/rfc/rfc3161)).
- **Size:** not estimated in the survey. Effort note (survey 1): needs an opt-in network call and the ASN.1 reader.
- **Not found (at the earlier commits):** `rfc 3161`, `time-stamp authority`, `tsa`.
- **Unverified:** a search snippet says the authority receives a hash and not the file; this is not verified against the RFC text.

#### 18. Certificate revocation status (CRL and OCSP)

- **Status:** Partly. `AuthenticodeVerifier` checks revocation for the whole chain on Windows (`WTD_REVOKE_WHOLECHAIN`, `iTerminal.Core/Services/Updates/AuthenticodeVerifier.cs`). `PdfSignatureReader` sets `X509RevocationMode.NoCheck` on purpose, because a viewer must not reach the network (`iConsole/Pdf/PdfSignatureReader.cs`, line 295). The certificate reader (`iConsole/Certificates/CertificateReader.cs`) names extended key usages, such as "OCSP Signing", and builds no chain.
- **Missing:** a status check for a certificate the user picks (the F3 certificate view, or the TLS inspector in security-tools 3.3), with the responder and distribution addresses read from the certificate, an opt-in request, and a verdict that names its basis: what the responder said, or that it did not answer.
- **Fits:** an address reader in `iConsole/Certificates` (a pure parse), and a service in `iTerminal.Core/Services` that runs on a background task. The dialog names the responder before a request is sent, as security-tools section 5 rule 8 requires, and the request carries the certificate's serial number and issuer hashes, never the file. A .NET chain built in `Online` mode can wait for the authority, so the check stays off the draw path.
- **Sources:** RFC 6960, the Online Certificate Status Protocol, a Proposed Standard of June 2013, updated by RFC 8954 and RFC 9654 ([RFC 6960](https://www.rfc-editor.org/info/rfc6960)). `X509RevocationMode` has the values `NoCheck`, `Online` and `Offline`, and its remarks warn that an online check can take a long time while the authority is contacted ([X509RevocationMode](https://learn.microsoft.com/dotnet/api/system.security.cryptography.x509certificates.x509revocationmode)).
- **Size:** not estimated in the survey. Effort note: an opt-in network call, built on the viewer's certificate reader.
- **Not found:** `cRLDistributionPoints`, `authorityInformationAccess`, `ocsp url`, `crl distribution`. The words `OCSP` and `revocation` match only the label "OCSP Signing", the Authenticode verifier, the PDF reader and a comment.
- **Unverified:** RFC 9919, a lightweight OCSP profile, and its date of July 2026 (search snippet only, not fetched); the responder fields read from a certificate.
- **Related:** Authenticode revocation for publisher updates is present (`AuthenticodeVerifier`); this item covers the other certificates.

### Detection

#### 8. Sigma rules over event logs

- **Status:** Missing. There is no event-log reader and no rule matcher.
- **Fits:** a rule evaluator in `iConsole` (field matching, modifiers and the `condition` expression), fed by the Windows event log viewer and the authentication log summary in security-tools 3.7. It runs as a background task, and a rule hit is shown as a hint with its rule name, never as a verdict (security-tools section 5, rule 9).
- **Sources:** the sigma-specification repository, which holds the rules specification (`specification/sigma-rules-specification.md`), a JSON schema for rules, and appendices for modifiers, tags and the taxonomy of field names and log sources ([sigma-specification](https://github.com/SigmaHQ/sigma-specification)). The latest release is v2.1.0, dated 12 September ([releases](https://github.com/SigmaHQ/sigma-specification/releases)).
- **Size:** not estimated in the survey. Effort note: depends on the event-log reader in security-tools 3.7.
- **Not found:** `sigma`, `EventLog`, `EventRecord`, `winevt`, `journalctl`, `auth.log`. Four test files match the broader pattern through paths such as `/var/log`; none is a reader of an event log.
- **Unverified:** the year of Sigma specification v2.1.0 (no year on the fetched page); the licences of the specification and the rules (the fetched pages name none; a search snippet says the specification is public domain and the rules are under DRL 1.1).

### Names and mail

#### 12. Look-alike file names

- **Status:** Partly. `iTerminal.Security/FileDisguise.cs` already finds bidi overrides and other bidi controls, zero-width and other control characters in a name (`DisguiseFindings.HiddenCharacters`), a double extension and a type mismatch. `FileDisguise.Mask` shows the names on the panel, in Properties and in the info strip.
- **Missing:** no check for characters that look alike across scripts (a Latin letter beside a Cyrillic one, for example), and no check for a name that mixes scripts.
- **Fits:** a pure function beside `FileDisguise.AnalyzeName` in `iTerminal.Security`, a new `DisguiseFindings` flag, and a line in `FileDisguiseMessage`. Real names are often mixed-script, so the result is a hint with its basis, never a verdict.
- **Sources:** UTS #39 (Unicode Security Mechanisms), revision 34 (Version 18.0.0), dated 27 August 2026. Section 4 covers whole-script confusables (4.1) and mixed-script confusables (4.2), section 5.1 covers mixed-script detection, and the confusable mappings are published as a data file, `confusables.txt` ([UTS #39](https://www.unicode.org/reports/tr39/)).
- **Size:** not estimated in the survey. Effort note: extends an existing pure check.
- **Not found:** `confusable`, `homoglyph`, `homograph`, `mixed script`, `UnicodeScript`, `IdnMapping`, `Punycode`, `skeleton` (the only hit is the loading-placeholder control `Skeleton`). `NormalizationForm` is used only by the encryption passphrase.
- **Unverified:** the licence of the confusables data file (not checked).
- **Note:** item 12 was not re-checked in the latest pull.

#### 13. Authentication-Results reader for `.eml` messages

- **Status:** Built for the topmost header (`iTerminal.Application.Formats/Services/AuthenticationResultsReader.cs`, shown by `MimeMessageReader` as one line after the Subject, worded as the receiver's record and not checked here). Still missing: more than one `Authentication-Results` header, the `reason` and `property=value` pairs, and the `.msg` reader. The earlier note: `MimeMessageReader` reads an e-mail's addresses, date, subject, body and attachment names, decoding encoded words, base64, quoted-printable and the declared charset, and the F3 text view uses it.
- **Missing:** nothing reads the `Authentication-Results` header that a receiving server writes with the checks it made, and nothing summarises the SPF, DKIM and DMARC results it records.
- **Fits:** a pure parser in `iConsole/Services` that reuses the header reading of `MimeMessageReader`, shown in the F3 view of an `.eml`. It is not the DNS and e-mail audit in security-tools 3.3, which looks records up; this reads what the receiver recorded, so the verdict must say that the result is the receiver's (security-tools section 5, rule 9).
- **Sources:** RFC 8601 (Proposed Standard, May 2019, obsoletes RFC 7601). The header is `Authentication-Results`; its value starts with an authentication service identifier, then an optional version, then `none` or one or more `method=result` entries, each with an optional reason and `property=value` pairs. The registry defines the methods `auth`, `dkim`, `spf`, `iprev`, `vbr`, `dkim-atps`, `dkim-adsp`, `rrvs` and `smime`, and lists `domainkeys` and `sender-id` as deprecated ([RFC 8601](https://www.rfc-editor.org/rfc/rfc8601)).
- **Size:** not estimated in the survey. Effort note: a pure parser beside the existing `.eml` reader.
- **Not found:** `authentication-results`, `dkim`, `dmarc`, `spf`, `rfc 8601`, `rfc 5322`. `mime` matches only the existing reader and the HAR viewer.

### Scanning

#### 14. Container image vulnerability scan (Trivy, on demand)

- **Status:** Missing. The docker drive lists containers with `docker ps` (its format includes the image name, `iTerminal.Core/Services/Docker/DockerDriveService.cs`, line 50), and nothing scans an image or looks at a vulnerability database.
- **Fits:** an `IImageScanService` in `iTerminal.Core/Services/Docker`, run through `IExternalProcessRunner` on a background task, started from a container row on the `docker://` drive with the image name from its `Image` column, and a `TrivyRuntimeDependency`. The runtime-dependency pattern applies: a GitHub release asset checked against the digest GitHub records, as `OllamaRuntimeDependency` does, or the package-manager form, `SystemToolRuntimeDependency`; the maintainer chooses. A database update is a network call, so it is opt-in, and the dialog states what is sent before the first run. This overlaps the package check in security-tools 3.6 (OSV); whether one tool serves both is the maintainer's choice.
- **Sources:** the Trivy repository, licence Apache-2.0; its scan targets are container images, filesystems, remote Git repositories, virtual machine images and Kubernetes ([aquasecurity/trivy](https://github.com/aquasecurity/trivy)). The latest release is v0.76.2, marked Latest, published 5 November ([releases](https://github.com/aquasecurity/trivy/releases/latest)).
- **Size:** not estimated in the survey. Effort note: a runtime dependency and a network database; the maintainer picks the tool.
- **Not found:** `trivy`, `grype`, `syft`, `image scan`, `vulnerab`.
- **Unverified:** the year of Trivy v0.76.2 (the fetched page shows no year, and its footer reads 2026); whether the scan works offline with a downloaded database, and what a database update sends (neither the README nor the trivy.dev home page says, and the documentation was not reached).

#### 25. SARIF results reader

- **Status:** Missing. Nothing reads or writes the SARIF format, so the findings of a scanner (the secret scanner in security-tools 3.4, the image scan in item 14) have no shared shape to read.
- **Fits:** a JSON reader in `iConsole` for the `runs` and `results` (rule ID, level, message and locations), an F3 viewer for `*.sarif` and `*.sarif.json`, and a Markdown export through the shared report writer in security-tools 3.9. A result is one tool's finding and is shown in that tool's words, never as a verdict. The reader follows the errata's rules: a region needs a line, character or byte offset, and a relative location has no leading slash.
- **Sources:** the SARIF 2.1.0 Errata 01 (OASIS, 28 August 2023), which lists the corrections to the 2.1.0 standard and says the errata do not change its conformance requirements ([errata 01](https://docs.oasis-open.org/sarif/sarif/v2.1.0/errata01/sarif-v2.1.0-errata01.html)). The OASIS standard approval date and the IANA media type `application/sarif+json` come from a search summary ([IANA media types](https://www.iana.org/assignments/media-types/application/sarif+json)).
- **Size:** not estimated in the survey. Effort note: a pure parser that the secret scanner and the image scan can share.
- **Not found:** `sarif`, `ruleId`, `static analysis result`.
- **Unverified:** the OASIS approval date (27 March 2020, search summary); the IANA media type entry; the licence of the errata (the page names OASIS's copyright and IPR policy and no licence for implementers).

### Hardening

#### 15. Windows application control status (App Control for Business and AppLocker)

- **Status:** Missing. Nothing reads whether an App Control policy or an AppLocker policy is applied on the machine.
- **Fits:** a read-only report, Windows only, beside the Windows permissions audit in security-tools 3.6, with "no policy found" stated as a fact and never as a verdict on the machine's security. It changes nothing.
- **Sources:** the Microsoft Learn page "App Control and AppLocker Overview", last updated 29 March 2026. App Control for Business controls which drivers and applications may run on a Windows client, applies to the whole computer, and is designed as a security feature under the MSRC servicing criteria. The page says AppLocker does not meet those criteria, and that customers who can use App Control should use it rather than AppLocker. It links a feature-availability page by Windows version ([overview](https://learn.microsoft.com/en-us/windows/security/application-security/application-control/app-control-for-business/appcontrol-and-applocker-overview)).
- **Size:** not estimated in the survey. Effort note: read-only and Windows only.
- **Not found:** `applocker`, `wdac`, `selinux`, `apparmor`, `smart app control`, `code integrity`.
- **Unverified:** where the applied state is read from (no registry key or command was checked). The Linux equivalents, SELinux and AppArmor, were not checked in item 15; they are covered by item 31.

#### 31. Linux access-control status (SELinux and AppArmor), read-only

- **Status:** Missing. Nothing reads the SELinux mode or the AppArmor state.
- **Fits:** a read-only line in the Linux part of Properties or in the Unix permissions audit (security-tools 3.6), stated as the system's state, with "not installed" or "needs root" given as facts and never as a verdict on the machine. A tool run goes through `IExternalProcessRunner` with a fixed argument list, as the origin read does (file-operations.md), and never through a shell.
- **Sources:** the libselinux `security_getenforce` page, which returns 0 for permissive, 1 for enforcing and -1 on error, and is declared in `<selinux/selinux.h>`. It does not name the file it reads ([security_getenforce(3)](https://www.man7.org/linux/man-pages/man3/security_getenforce.3.html)). The AppArmor `aa-status` man page (version 3.1) says it needs root to read the loaded policy, and gives exit code 0 for enabled with a policy loaded, 1 for not enabled, 2 for enabled with no policy, 3 for missing control files, 4 for insufficient privilege and 42 for an internal error. It also has an `--enabled` option ([aa-status](https://apparmor.net/man/3.1/aa-status)).
- **Size:** not estimated in the survey. Effort note: read-only and small, with a fixed process call.
- **Not found:** `selinux`, `apparmor`, `getenforce`, `aa-status`, `libselinux`, `/sys/fs/selinux`.
- **Unverified:** the `/sys/fs/selinux/status` path (search summary only), and the behaviour on other distributions (not checked).

### Linux sandboxing

#### 21. Landlock restriction for a launched program (Linux only)

- **Status:** Partly. Commit `e5e95062` (#712) runs the shell session under `bwrap`. `iTerminal.Core/Services/Shell/SessionSandboxes.cs` binds the filesystem read-only (`--ro-bind / /`) and can unshare the network (`--unshare-net`), and the setting is `TerminalSandbox`, with default `none`. Commit `b3c33ef4` (#716) adds `ProcessContainerSandbox`, which runs through the MXC SDK. The same change makes the opt-in sandbox in security-tools 3.2 partly present, for the shell session only.
- **Still missing:** the Landlock part. The Landlock, `no_new_privs` and `prctl` terms are still not found, so the Landlock part of item 21 stands.
- **Earlier state:** at commit `3ba7401f` there was no Landlock, `no_new_privs`, `prctl`, bubblewrap or firejail call. The only program starts were the file launcher, the command line and the run-as path (file-operations.md).
- **Fits:** a small helper that the launcher starts through `IExternalProcessRunner`. The helper reads the ABI version and drops the rights the kernel does not know, as the kernel documentation advises. The restriction must be applied in the child before it runs the program: Landlock cannot be removed from the process that applies it, and children inherit it, so applied in iTerminal it would restrict the app itself. The dialog says what the restriction does not stop: the kernel page says `stat` and `chmod` cannot yet be restricted, and that pipes, sockets and namespace files under `/proc` are not restricted directly. Windows and macOS have no equivalent in this item.
- **Sources:** Landlock, the kernel's userspace documentation, described for kernel 7.4.0-rc3, a development version. It lists ABI versions 1 to 12 (ABI 1 from Linux 5.13), restricts file access, TCP ports (from ABI 4), UDP ports (ABI 10), scopes (ABI 6) and capabilities and namespaces (ABI 12), stacks up to 16 layers and passes the restriction to children ([Landlock](https://docs.kernel.org/userspace-api/landlock.html)).
- **Size:** not estimated in the survey. Effort note: the largest item in survey 3, Linux only, and it waits for the opt-in sandbox decision in security-tools section 7.
- **Not found (at commit `3ba7401f`):** `landlock`, `no_new_privs`, `prctl`, `bubblewrap`, `firejail`. `bubblewrap` now matches `SessionSandboxes`. `sandbox` matches only test seams and comments.
- **Unverified:** the licence of the kernel documentation, and which ABI version a given distribution kernel carries.

### Sanitisation

#### 23. Sanitisation category and record for a wipe

- **Status:** Partly. `SecureWipeService` has `WipePattern.Random`, `ThreePass` (zeros, ones, random, which the comment ties to the DoD 5220.22-M scheme) and `SevenPass` (`iTerminal.Core/Services/Wipe/SecureWipeService.cs`, lines 7 to 16). The wipe dialog states what an overwrite cannot reach (file-operations.md).
- **Missing:** a sanitisation category, in the terms NIST uses, stated for each run; and a record of which method was applied to which path, because the wipe leaves no report.
- **Fits:** a label in the wipe dialog's result (`SecureWipeDialog`), and an optional note in the evidence notebook through `IEvidenceNotebookService.AddTextAsync` (`iTerminal.Core/Services/Evidence/`), which already keeps notes and a SHA-256 per copied file (panels-and-drives.md). A note holds the paths and the method name, never the wiped contents.
- **Sources:** NIST SP 800-88 Revision 2, Guidelines for Media Sanitization, published September 2025 and superseding Revision 1 of 17 December 2014 ([NIST SP 800-88r2](https://csrc.nist.gov/pubs/sp/800/88/r2/final)). The CSRC page defines no categories.
- **Size:** not estimated in the survey. Effort note: reuses the wipe service and the evidence notebook, once the NIST categories are read from the PDF.
- **Not found:** `800-88`, `degauss`, `crypto erase`, `cryptographic erase`, `media sanitiz`. `purge` matches only the recycle bin's delete for good.
- **Unverified:** the category names Clear, Purge and Destroy, and the statement that degaussing is now a purge technique. Both come from search summaries, because the NIST PDF did not come through as text.

### Revocation and transparency

#### 19. Certificate Transparency inclusion

- **Status:** Missing. A certificate's logging state is not shown. The certificate reader does not look for embedded signed certificate timestamps, and nothing talks to a transparency log.
- **Fits:** a pure parser in `iConsole/Certificates` that lists the timestamps embedded in a certificate and the log IDs they name, read offline; and, as an opt-in step, a query to one log the user chooses, by leaf hash. A log does not answer a question about a domain name: its endpoints take an entry index, a tree size or a leaf hash. A "find every certificate for this domain" feature would therefore fetch entries and filter them on the client, or send the domain to a third-party index, which the rules in security-tools section 5 forbid by default. A result says that a log reports the entry, never that the certificate is trustworthy.
- **Sources:** RFC 9162, Certificate Transparency Version 2.0, Experimental, December 2021, obsoleting RFC 6962. It introduces the `transparency_info` TLS extension in place of `signed_certificate_timestamp`, and its log endpoints sit under `/ct/v2/` (`get-sth`, `get-proof-by-hash`, `get-entries` and others). The text names no lookup by domain, and says that monitors filter entries on the client ([RFC 9162](https://www.rfc-editor.org/rfc/rfc9162.html)).
- **Size:** not estimated in the survey. Effort note: an offline parse first; log queries wait for a decision on what they send.
- **Not found:** `certificate transparency`, `precertificate`, `signed certificate timestamp`, `transparency log`, `crt.sh`, `\bsct\b`.
- **Unverified:** the layout of the embedded timestamps inside a certificate, which the read part of the RFC did not cover; the current list of logs.

### Secrets

#### 16. Secret Service key for the password manager on Linux

- **Status:** Partly. `PasswordManager` seals its generated key and its verifier under the app's Data Protection keys, which on Windows are protected by the user's DPAPI. Its source comment says that elsewhere the keys are "only as private as the folder they are kept in" (`iTerminal.Core/Services/PasswordManager.cs`, `KeyProtector`).
- **Missing:** no call to the freedesktop Secret Service or to a macOS keychain, so on those systems the key sits in the app's folder.
- **Fits:** a platform store behind an `I*Service` in `iTerminal.Core`, asked for the key by `PasswordManager`, with a one-time move of an existing folder key into the store and no change to `passwords.sqlite`. Where the secret goes: the key is stored as one item in the user's keyring, labelled with the app's name and a purpose attribute; never in `Settings`, a URL, a log line or a command line (CLAUDE.md, credentials). A Secret Service prompt cannot be answered in a terminal, so the store must refuse and say how to unlock, not wait.
- **Sources:** the freedesktop Secret Service API, draft version 0.2. Collections and items each hold a secret, lookup attributes and a label. `Unlock` returns the objects it could unlock at once, and may return a prompt for the rest. The specification requires neither a master password nor access control ([specification](https://specifications.freedesktop.org/secret-service/latest-single)).
- **Size:** not estimated in the survey. Effort note: changes where a key lives, so it needs a migration and a Linux test host.
- **Not found:** `secret-service`, `libsecret`, `secret service`, `keychain`, `CredentialManager`, `CredRead`, `ProtectedData`. `keyring` matches only gpg's keyring in the signature checks.
- **Unverified:** the date of the Secret Service draft (the fetched page is dated 20 November 2026, and a search summary gave 8 April 2026 for the latest draft, so the date is unresolved); the status of an open issue that the API cannot unlock with a known secret without a prompt ([xdg-specs issue 74](https://gitlab.freedesktop.org/xdg/xdg-specs/-/issues/74)), which is unverified; the macOS keychain, which was not verified because the fetched Apple page gave only its title.

#### 30. Constant-time comparison for secret values

- **Status:** Partly. Keys and plaintext buffers are wiped with `CryptographicOperations.ZeroMemory` in `FileEncryptionService` and `PasswordManager` (for example `PasswordManager.cs`, around lines 113, 192 and 211).
- **Missing:** no `CryptographicOperations.FixedTimeEquals` call exists, so a future comparison of a token, a one-time code or a MAC would use `SequenceEqual` or `==`. The one comparison near a secret today is the password manager's verifier, which compares a decrypted constant after AES-GCM has authenticated it (`PasswordManager.cs`, lines 190 and 209), so no attacker-supplied value is compared.
- **Fits:** a helper beside a TOTP check (security-tools 3.4) or a token check in the remote drives, in `iTerminal.Core/Services`.
- **Sources:** the Microsoft Learn reference for `CryptographicOperations.FixedTimeEquals`, which says the comparison takes time that depends on the lengths and not the values, returns false early only for different lengths, and is fixed-time when both inputs are the same buffer; dated 1 July 2025, updated 1 July 2026, no obsolete notice ([FixedTimeEquals](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.cryptographicoperations.fixedtimeequals)). Its sibling `ZeroMemory` is documented on the same class, and its remarks say it guards against optimisations that could drop writes, none of which is planned for .NET ([ZeroMemory](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.cryptographicoperations.zeromemory)). The Microsoft page on `SecureString` advises against it for new development, so no item proposes it ([SecureString](https://learn.microsoft.com/en-us/dotnet/fundamentals/runtime-libraries/system-security-securestring)).
- **Size:** not estimated in the survey. Effort note: a small helper, needed once a token or code is compared.
- **Not found:** `FixedTimeEquals`, `SecureString` (the only text match is `ConvertTo-SecureString` in `WindowsUserGroupService.cs`, a PowerShell string).

### Authentication

#### 32. Passkey unlock for the password manager

- **Status:** Missing. No WebAuthn, passkey, FIDO or CTAP term appears, and the vault unlocks with the master secret only (the sealed key and the verifier in `PasswordManager.cs`).
- **Fits:** a second unlock method beside the master secret, which stays as the recovery path, behind an `I*Service` in `iTerminal.Core/Services`. The console app has no browser, so the client side would need a native bridge to a platform authenticator. That bridge was not researched, and this item does not propose sealing the vault key with an authenticator.
- **Sources:** the W3C Web Authentication Level 3 Recommendation, published 25 August 2026, with six editors listed and a W3C copyright notice. It succeeds Level 2 (2021) and describes an API for web pages, so its text does not describe a console program ([WebAuthn Level 3](https://www.w3.org/TR/webauthn-3/); the first part of the text was read).
- **Size:** not estimated in the survey. Effort note: needs a native authenticator bridge, so research comes first.
- **Not found:** `webauthn`, `passkey`, `fido`, `ctap`, `authenticator`.
- **Unverified:** that the page has had no substantive change since the 26 May 2026 Candidate Recommendation (search summary); whether an authenticator can derive a key (the PRF or hmac-secret extensions), which was not read.

### Headers

#### 20. HTTP security-header grade

- **Status:** Built (2026-11-26 change). The HTTP headers tool (`NetworkToolService.HttpHeadersAsync`, `iTerminal.Core/Services/NetworkTools/NetworkToolService.cs`) sends a HEAD request, writes every response header it receives, and then writes the grade from `SecurityHeaderGrader` (`iTerminal.Security/Headers/SecurityHeaderGrader.cs`).
- **Scope of the grader (built):** a grader over those headers. For each recommended header (Strict-Transport-Security, Content-Security-Policy, X-Content-Type-Options, Referrer-Policy, the cross-origin policies and Permissions-Policy) it would say present, absent or weak; and it would flag Server and X-Powered-By as headers to remove, and Expect-CT and Public-Key-Pins as deprecated.
- **Fits:** a pure function in `iConsole` over the header lines the tool already holds, shown in the same dialog. A result is a hint about one response, never a verdict on the site. Its HSTS line states the cost as well: a long max-age that the certificate cannot back locks users out.
- **Sources:** the OWASP HTTP Headers Cheat Sheet, which lists the recommended headers, the headers to remove, the deprecated ones and the HSTS guidance; the page carries no date ([HTTP Headers Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/HTTP_Headers_Cheat_Sheet.html)). RFC 6797, HTTP Strict Transport Security, Proposed Standard, November 2012 ([RFC 6797](https://www.rfc-editor.org/info/rfc6797)). Content Security Policy Level 3, a W3C Working Draft dated 27 October 2026, not yet a Recommendation ([CSP Level 3](https://www.w3.org/TR/CSP3/)).
- **Size:** not estimated in the survey. Effort note: a pure function over headers the tool already reads.
- **Not found:** `strict-transport-security`, `content-security-policy`, `x-content-type-options`, `x-frame-options`, `hsts`.
- **Related:** Expect-CT and Public-Key-Pins are deprecated, so they appear only as hints here.

## Suggested order

The surveys ranked their own items, and the rankings are not merged into one list. Each list is in the order its survey gave, with the reason it gave.

### Survey 1 ranking

1. Shortcut (.lnk) inspector (item 5): a pure parser, reachable from F3, and it shows a target without running it.
2. CycloneDX SBOM reader (item 4): a pure parser, and its component list feeds the package check in security-tools 3.6.
3. BLAKE3 digest (item 1): a small change to the checksum enum, once a maintained implementation is chosen.
4. ML-DSA signatures (item 3): built.
5. Argon2id key derivation (item 2): needs a package and bounds in the header.
6. C2PA content credentials viewer (item 6): needs a native-library decision.
7. RFC 3161 timestamp check (item 7): needs an opt-in network call and the ASN.1 reader.
8. Sigma rules over event logs (item 8): depends on the event-log reader in security-tools 3.7.

### Survey 2 ranking

1. Git commit signature status (item 10): one format string and a model field, with no new dependency.
2. Authentication-Results reader (item 13): a pure parser beside the existing `.eml` reader.
3. Look-alike file names (item 12): extends an existing pure check.
4. Application control status (item 15): read-only and Windows only.
5. in-toto attestation check (item 9): a new parser and a digest check. The format is still under development.
6. Known-good file set (item 17): waits on the NSRL terms.
7. Container image scan (item 14): a runtime dependency and a network database. The maintainer picks the tool.
8. Secret Service key (item 16): changes where a key lives, so it needs a migration and a Linux test host.
9. PDF signature inspector (item 11): waits on a readable copy of the PAdES text.

### Survey 3 ranking

1. HTTP security-header grade (item 20): a pure function over headers the tool already reads.
2. OpenPGP signature packet reader (item 22): a pure parser that names the signer without gpg.
3. Certificate revocation status (item 18): an opt-in network call, built on the viewer's certificate reader.
4. fs-verity status (item 24): a read-only Linux row through a libc call the app already makes elsewhere.
5. Sanitisation category and record (item 23): reuses the wipe service and the evidence notebook, once the NIST categories are read from the PDF.
6. Certificate Transparency inclusion (item 19): an offline parse first; log queries wait for a decision on what they send.
7. Landlock restriction (item 21): the largest item, Linux only, and it waits for the opt-in sandbox decision in security-tools section 7.

### Survey 4 ranking

1. SARIF results reader (item 25): a pure parser that the secret scanner and the image scan can share.
2. OpenVEX statement reader (item 26): a pure parser beside the CycloneDX reader (item 4), with the same test corpus idea.
3. Linux access-control status (item 31): read-only and small, with a fixed process call.
4. Constant-time comparison (item 30): a small helper, needed once a token or code is compared.
5. Fuzzy hash (item 28): a pure function, after a licence choice between Apache-2.0 and BSD-3-Clause and a test corpus.
6. TUF signed metadata (item 27): the largest trust decision here, needing a key bootstrap and rollback rules.
7. Folder vault (item 29): a new drive scheme and format, so a large change.
8. Passkey unlock (item 32): needs a native authenticator bridge, so research comes first.

## Considered and not added

- Certificate Transparency log search: now item 19.
- HTTP security-header grader: now item 20.
- Kernel sandboxes such as Landlock: now item 21.
- Encrypted folder drive (a Cryptomator-style vault): not in survey 2 as a numbered item; researched in survey 4 as item 29.
- WebAuthn, passkeys and FIDO2 for the vault: now item 32. A platform authenticator bridge is not researched.
- ML-KEM: not researched. It belongs with item 3.
- Sigstore Rekor transparency log lookup: not researched. The `.bundle` format is in security-tools section 2, and item 6 covers a different format.
- Expect-CT and Public-Key-Pins: deprecated, so they appear only as hints in item 20.
- ssdeep: not checked, because the search returned nothing on it. TLSH (item 28) is the candidate.
- SecureString: advised against by its documentation, so it is not proposed.
- Other SARIF producers and consumers: not surveyed. The format is the only fixed point in item 25.

## Already covered (no new item)

- YARA rule scanning: security-tools 3.2. A newer YARA implementation was not checked.
- ClamAV behind the malware-scan interface: security-tools 3.2.
- Package vulnerability check through OSV: security-tools 3.6. Item 14 is a scanner over images and may be merged with it.
- age interop: security-tools section 4 and 3.4.
- TOTP, breached-password check, SSH key inspector, JWT decoder, secret scanner: security-tools 3.4. Item 25 gives the secret scanner a format.
- Argon2 verification of stored hashes: security-tools 3.5. Item 2 is a different use.
- Windows event log viewer and authentication log summary: security-tools 3.7. Item 8 depends on them.
- TLS endpoint inspector and certificate expiry watch: security-tools 3.3. Item 18 adds revocation to the same inspector.
- DNS, SPF, DKIM and DMARC record checks: security-tools 3.3. Item 13 reads the receiver's recorded result instead.
- Windows permissions audit: security-tools 3.6. Item 15 is a different control.
- Publisher signatures with sigstore `.bundle` files and cosign files: security-tools section 2 (Have), reported as not checked. Item 6 is a different format.
- Hash manifests: security-tools section 2 (Have).
- SPDX SBOM reader: item 4 records that SPDX was not checked there.
- Git and tag signatures: item 10. Item 27 is a different trust chain for updates.
- Authenticode revocation of update files: present (`AuthenticodeVerifier`). Item 18 covers other certificates.
- Shell-session sandbox (bubblewrap): item 21 and security-tools 3.2.
- Binary hardening flags (RELRO, BIND_NOW, the PE DLL characteristics): security-tools section 2 (Executable analysis), `iTerminal.Core/Services/Executables/ElfAnalyzer.cs`.
- Evidence bundle: security-tools 3.1. Partly present through the evidence notebook (`iTerminal.Core/Services/Evidence/`, `evidence://`), which keeps a SHA-256 per entry, a verify command and a read-only drive. security-tools.md is read-only, so its section 3.1 is out of date and the maintainer should update it.
- Lynis and other Linux hardening audits: security-tools 3.6 (Unix permissions audit and benchmark-style report). Not researched in survey 3.
- gitleaks and other secret scanners: security-tools 3.4. Not researched in survey 3.
- OSV package check and Trivy image scan: security-tools 3.6 and item 14.
- Bidi and hidden-character file names: present in `FileDisguise`. Item 12 extends it.

## Sources surveyed

- Survey 1, 2026-11-20. Topics: hash functions, key derivation, signatures, shortcut files, provenance, timestamps and event-log rules. Items 1 to 8. Basis: official documentation (standards, project repositories and release pages, and vendor documentation), not run-time behaviour.
- Survey 2, 2026-11-20. Topics: attestations, git and PDF signatures, look-alike names, mail authentication results, image scanning, application control, keystores and known-file sets. Items 9 to 17. Same basis.
- Survey 3, 2026-11-20. Topics: certificate revocation and transparency, header grading, Linux sandboxing and file integrity, OpenPGP packets and media sanitisation. Items 18 to 24. Basis: RFCs, a W3C draft, the Linux kernel documentation, a NIST publication page, Microsoft Learn and the OWASP cheat sheet.
- Survey 4, 2026-11-20. Topics: source-format standards, fuzzy hashes, VEX statements, signed update metadata, folder vaults, constant-time comparison, Linux access-control status and passkeys. Items 25 to 32. Basis: the OASIS SARIF errata, the OpenVEX and TUF specification repositories, the TLSH repository and its licence file, the Cryptomator security documentation, Microsoft Learn API references, the libselinux and AppArmor man pages and the W3C Web Authentication Level 3 Recommendation.

Each survey's "Not found" entries are case-insensitive greps of `iConsole/` and `iTerminal.Core/` (`*.cs`) at the commit named in its item.

## Consolidated

Consolidated on 2026-11-20 from the four surveys and their status blocks. Status changes applied:

- Item 7 (RFC 3161 time stamp check): Missing to Partly. Commit `f283477a` (#703) stamps evidence entries.
- Item 11 (PDF signature inspector): Missing to Partly. Commit `64c93224` (#692) adds `PdfSignatureReader`.
- Item 21 (Landlock, bubblewrap and firejail): Missing to Partly. Commit `e5e95062` (#712) adds the bwrap shell sandbox. The Landlock part is still missing.
- Item 4 (CycloneDX): still Missing as a reader. Commit `4ad0edba` (#717) adds a writer.
- Item 5 (.lnk inspector): still Missing. Commit `265f9aee` adds a sample file only.
- Item 22 (OpenPGP signature packet reader): Partly to Built. This change adds `iTerminal.Security/OpenPgp/OpenPgpSignatureReader.cs`, shows the first packet of a gpg signature in `SignatureDialog` (`SignatureVerdict.Packet`), and records the facts in file-operations.md. Key lookup and trust stay out of scope by design.
- Items 1, 2, 3, 6, 8, 9, 10, 13 to 20 and 23 to 24 were re-checked against the source on the 70fe8ad5 pass (key terms grepped in `iConsole/` and `iTerminal.Core/`) and still match. Item 12 was not re-checked in the latest pull. Item 21 was checked on the same pass: the Landlock part is still missing, and the bwrap and MXC sandboxes are for the shell session only.

Totals: 32 items. Partly: 5, 7, 10, 11, 12, 16, 18, 20, 21, 23, 27, 30 (12 items). Built: 13, 22 (2 items). Missing: the other 18. (Updated for the pull that added the .lnk reader, the git signature letter and the Authentication-Results line; the earlier count was Partly 11, Built 1, Missing 20.)

## Open issue for the maintainer

The RFC 3161 time stamp is on by default, which conflicts with the opt-in rule in security-tools.md section 5, rule 8 ("No default network use. Each outside call is opt-in, described before it is made, and limited to the minimum data").

- `iTerminal.Core/Application/iTerminalApplicationBuilderExtension.cs` (line 381) registers `Rfc3161TimestampAuthority` as the `ITimestampAuthority` singleton, with no setting check.
- `iTerminal.Core/Services/Evidence/EvidenceNotebookService.cs` calls `StampAsync` for each entry (lines 153 and 332), and `StampAsync` (line 349) calls the authority whenever one is registered. There is no opt-in check and no dialog that describes the request before it is sent.
- `iTerminal.Core/Services/Timestamps/ITimestampAuthority.cs` uses `DefaultAuthority = "https://freetsa.org/tsr"` when the `EvidenceNotebook.TimestampAuthority` setting has never been set. An empty setting turns stamping off, which is the only off switch found. Only the SHA-256 digest is sent, as the code comment says.

The source matches the claim. The registration is in `iTerminal.Core/Application/`, not `iTerminal/`. Nothing in the source, the tests or the dialogs gates the call on opt-in. This section records the finding only; the source and `Documentation/security-tools.md` were not changed.

## Later surveys

### Survey 5: SSH-signed files, installed-file verification, boot state, SPDX, DNSSEC status and Sigstore bundles

Surveyed on 2026-11-21 on branch `fix-application-lifetime` at commit `38ed0b4b`. Topics: SSH signatures, the SPDX document format, installed-file verification, kernel lockdown and Secure Boot, the DNSSEC authenticated-data flag and Sigstore bundles. Basis: official documentation (the OpenSSH `PROTOCOL.sshsig` file, the SPDX specification and releases page, the rpm and debsums manual pages, the kernel lockdown man page, RFC 4035, the Sigstore bundle page and the OpenSCAP project page), not run-time behaviour. "Not found" means a case-insensitive grep of `iConsole/`, `iTerminal.Core/` and `iTerminal.Application.Formats/` (the widened scope is needed because commit `84415ff3` moved the format readers into `iTerminal.Application.Formats/`). The sections of this survey sit under `## Later surveys` so that the heading levels stay in order.

**Signatures**

33. **SSHSIG signature check (`ssh-keygen -Y`).**
    - Missing: no verifier reads a file armoured as `-----BEGIN SSH SIGNATURE-----`. `PublisherSignatureService.PickTool` names gpg, minisign and Sigstore, and reads the head of a `.sig` file only to tell this program's own format from the others.
    - Fits: a new `PublisherTool` value chosen in `PickTool` by the armour line, run through `IExternalProcessRunner` with a fixed argument list, and checked against an allowed-signers file the user names. The key is never taken from beside the signed file, as the keyring rule in file-operations.md already requires. A check that does not identify the signer must say so in its verdict.
    - Seen in: OpenSSH `PROTOCOL.sshsig`, revision 1.5 as read on GitHub, with the OpenBSD tag dated 10 October 2026 ([PROTOCOL.sshsig](https://github.com/openssh/openssh-portable/blob/master/PROTOCOL.sshsig)). It defines the armour lines, a blob that starts with the magic `SSHSIG`, a version that a verifier must reject when newer than it supports, the signer's key, a namespace, a reserved field, a hash name (sha256 or sha512 only) and a signature. The signed data is a wrapper of the magic, namespace, reserved field, hash name and message hash.
    - Not found: `sshsig`, `SSH SIGNATURE`, `allowed_signers`, `ssh-keygen`.
    - Unverified: the `ssh-keygen -Y verify` arguments and the `check-novalidate` variant (from a search summary; the man page was not read); how a `.sig` in this format is reported today (not run).

34. **SPDX document reader.**
    - Missing: nothing reads an SPDX document. Item 4 records that SPDX was not checked, and this item is the SPDX side of the same reader.
    - Fits: a parser in `iTerminal.Application.Formats` beside the CycloneDX reader of item 4, giving the component list to the package check in security-tools 3.6. The reader must read the version first, because SPDX 2.x and 3.x are different models.
    - Seen in: the SPDX 3.0.1 specification introduction, which describes SPDX as a data exchange format and lists the model's profiles (Core, Software, Security, Licensing, Dataset, AI, Build, Lite and Extension) ([SPDX 3.0.1](https://spdx.github.io/spdx-spec/v3.0.1/front/introduction)). The releases page marks 3.0.1 as Latest (17 December, year not shown), lists v3.1-RC1 as a pre-release (24 January, year not shown) and dates 2.3 to 3 November ([releases](https://github.com/spdx/spdx-spec/releases)).
    - Not found: `spdx`, `SPDXID`, `spdxVersion`.
    - Unverified: the serialisations (the page names none; JSON-LD comes from a search summary); the years of the 3.0.1 and v3.1-RC1 releases; whether 3.1 is final, since only the pre-release is on the page.

**Hardening**

35. **Kernel lockdown and Secure Boot state (Linux, read-only).**
    - Missing: nothing reads whether the kernel is in lockdown or whether Secure Boot is on. `lockdown` matches only the iOS device lockdown in `iTerminal.Core/Services/IPhoneDeviceService.cs`.
    - Fits: a read-only line beside the SELinux and AppArmor status of item 31, stated as the system's state, with "not available" given as a fact. A Secure Boot tool, if one is used, runs through `IExternalProcessRunner` with a fixed argument list and never through a shell.
    - Seen in: the `kernel_lockdown(7)` man page, man-pages 6.19 ([kernel_lockdown(7)](https://man7.org/linux/man-pages/man7/kernel_lockdown.7.html)). Lockdown was added in Linux 5.4, needs `CONFIG_SECURITY_LOCKDOWN_LSM` and `lockdown` in the `lsm=` parameter, blocks `/dev/mem`, `/dev/kmem`, `/dev/kcore`, BPF and kprobes, and requires modules to be validly signed.
    - Not found: `lockdown` (the one hit is the iOS device service), `secureboot`, `secure_boot`, `mokutil`.
    - Unverified: the names of the integrity and confidentiality modes and the sysfs file that shows the active one (a search summary only, since the fetched man page does not describe them); the Secure Boot command (`mokutil` not checked); the Windows Secure Boot and TPM state (not researched).

36. **Installed-file verification against the package record (`rpm --verify`, `debsums`).**
    - Missing: nothing compares an installed file with the package that owns it. `md5sums` matches only a comment on the hash-manifest file names in `iTerminal.Core/Services/Checksums/HashManifest.cs`.
    - Fits: a read-only action on a package in `PackageManagerDialog` (Alt+F8), run through `PackageManagerProcess`, and a line in Properties (Ctrl+F12) for a file that a package owns. The output lists each changed attribute as a fact. A changed file is not a verdict of compromise, so the dialog should point to the file-integrity monitor of security-tools 3.7 for that purpose.
    - Seen in: the debsums manual page, from the Ubuntu 22.04 copy of debsums 3.0.2 ([debsums(1)](https://manpages.ubuntu.com/manpages/jammy/man1/debsums.1.html)). It checks installed files against `/var/lib/dpkg/info/*.md5sums`, has the options `-c`, `-s`, `-l` and `-a`, returns exit codes 0 to 3 and 255, and calls its value as a security tool limited. The rpm manual, rpm 6.1.0 dated 20 August 2026 ([rpm(8)](https://rpm.org/docs/latest/man/rpm.8)), says verify compares size, digest, mode, file type, owner, group, time and capabilities with the database, prints one character per test and prints a question mark when a test could not run.
    - Not found: `debsums`, `rpm -V`, `rpm --verify`, `dpkg -V`, `md5sums` (the one hit is a comment).
    - Unverified: the `rpm -Vp` form for a package file (the page does not document it); whether `dpkg --verify` is available to the apt service (not checked).

**Network**

37. **DNSSEC authenticated-data flag in the DNS tool.**
    - Missing: the DNS lookup uses `Dns.GetHostEntryAsync` (`iTerminal.Core/Services/NetworkTools/NetworkToolService.cs`, lines 144, 165 and 408), which returns addresses and no authenticated-data flag. Nothing reads DNSSEC state.
    - Fits: a query path in `NetworkToolService` that sends one DNS query, which asks for DNSSEC data, to a resolver the user names, and shows whether that resolver set the flag. The verdict must say that the flag is the resolver's claim, as RFC 4035 requires for a stub. A check of the chain itself is a separate and larger item.
    - Seen in: RFC 4035 ([RFC 4035](https://www.rfc-editor.org/rfc/rfc4035.html)), sections 3.2.3 and 4.9.3, read in part. A recursive server sets the flag only when it treats the whole answer as authentic, and a non-validating stub must not rely on it unless it got the answer from a trusted recursive server over a secure channel.
    - Not found: `dnssec`, `authenticated data`, `\bAD bit\b`, `DnsQuery`.
    - Unverified: the validation procedure in section 5 (not read); the later updates named on the search page (RFC 4470, 6014, 6840, 8198, 9077 and 9520), not read.

**Signatures (Sigstore)**

38. **Sigstore bundle check (offline).**
    - Missing: a `.bundle` file is routed to `PublisherTool.Sigstore` in `PublisherSignatureService.PickTool`, and `VerifyOneAsync` returns `Unchecked` for that tool. Nothing reads a bundle's certificate, log entry or timestamp. security-tools section 2 lists `.bundle` as checked with gpg or minisign, which the code does not do, so that row needs a correction by the maintainer.
    - Fits: a verifier in `iTerminal.Core/Services/Checksums` behind the existing Sigstore branch, which compares the bundle's signed digest with the file's SHA-256. The trusted roots and the expected signer identity come from a file the user sets, never from the bundle itself or from a URL, and a verdict names the identity that matched.
    - Seen in: the Sigstore bundle format page, version 0.3.2 dated 14 January 2025 ([bundle](https://docs.sigstore.dev/about/bundle/)). The verification material holds a certificate or key hint, log entries and RFC 3161 timestamps. The content is a message signature or one DSSE envelope signature. A log entry holds an inclusion promise or an inclusion proof with a checkpoint, and the page describes no offline procedure.
    - Not found: `rekor`, `fulcio`, `inclusion proof`. The words `sigstore` and `cosign` match only the Unchecked branch and its label in `iTerminal.Core/Services/Checksums/PublisherSignatureService.cs` and `iTerminal.Core/Dialogs/ChecksumDialog.cs`.
    - Unverified: whether an offline check is possible (the page gives no procedure; the protobuf schema and the checkpoint rules come from search summaries); the Rekor v2 and cosign version notes (search summary only).

**Suggested order**

These are the new items only, ranked by value to iTerminal.

1. SSHSIG check (33): one fixed process call and a file the user already owns, so it is small.
2. Installed-file verification (36): read-only, and it reuses the package-manager dialog.
3. Kernel lockdown and Secure Boot state (35): read-only, one status line beside item 31.
4. SPDX reader (34): a pure parser beside item 4.
5. DNSSEC flag in the DNS tool (37): needs a DNS query path and an honest label.
6. Sigstore bundle check (38): needs a trust-root decision, and the source gives no offline procedure.

**Already covered, or considered and not added**

- OpenSCAP: a tool option for the benchmark-style report in security-tools 3.6, so no new item. The project page names the LGPL-2.1 licence, `oscap` subcommands for XCCDF, OVAL and SCAP source streams, and says Windows support has been void since 1 February 2022. It shows no release section; a Debian package name for 1.4.3 comes from a search summary and is unverified.
- LUKS (Linux) and FileVault (macOS) encryption status: not added. The search did not confirm a read-only status command, and the cryptsetup `luksDump` page was not read in full. Windows BitLocker is read by the disk manager (file-operations.md, drive actions), so the Windows part is present.
- signify (OpenBSD): not researched. A second `.sig` tool would fit `PublisherTool`, so it is a candidate for a later pass.
- Lynis: not researched in this pass; security-tools 3.6 covers the audit it does.
- ML-KEM: item 3. Rekor transparency log lookup: items 19 and 38.
- gitleaks: security-tools 3.4. YARA (including newer versions), ClamAV: security-tools 3.2. osv-scanner and Trivy: security-tools 3.6 and item 14.
- Windows Secure Boot and TPM state: not researched; the Windows part of item 35 is unverified.

#### Status after the pull of 2026-11-21

- Item 30 (constant-time comparison): still Partly, but its "Missing" text is out of date. `CryptographicOperations.FixedTimeEquals` is now called once, in `TokenMatches` in `iTerminal.Core/Services/Sharing/FileShareRequestHandler.cs` (line 145, from commit `91d554b4`, #731), to compare a share token. No shared helper exists.
- Items 11 and 18, and the ElfAnalyzer path in the binary-hardening line of "Already covered": paths moved by commit `84415ff3` (#802). `PdfSignatureReader` is now `iTerminal.Application.Formats/Pdf/PdfSignatureReader.cs`, `CertificateReader` is `iTerminal.Application.Formats/Certificates/CertificateReader.cs`, and `ElfAnalyzer` is `iTerminal.Application.Formats/Executables/ElfAnalyzer.cs`. Status unchanged.
- Item 13: the `.eml` reader is now `iTerminal.Application.Formats/Services/MimeMessageReader.cs`. Status unchanged (Partly); no `Authentication-Results` term matches.
- Item 7: still Partly. The open issue (default-on RFC 3161 stamping) still matches the source: the registration is in `iTerminal.Core/Application/iTerminalApplicationBuilderExtension.cs` (line 381), the default authority is `https://freetsa.org/tsr` in `ITimestampAuthority.cs`, and `EvidenceNotebookService.cs` stamps at lines 153 and 332, with no opt-in check.
- Items 10 and 12 were re-checked by term sweep: item 10 (`%G?`, `%GS`, `verify-commit`) still Missing, and item 12 (confusable, homoglyph, mixed-script) still Partly with the mixed-script part missing. Item 12 was not re-checked in the last pull.
- Items 1, 2, 3, 4, 5, 6, 8, 9, 14, 15, 16, 17, 19, 20, 21, 24, 25, 26, 27, 28, 29, 31 and 32 were re-checked by term sweep and still match: no term of their "Not found" lists is in the source. Item 4 is still a writer only, item 5 still has no shell-link reader, and item 21 still has no Landlock call.
- Totals after this survey: 38 items. Partly: 11 (7, 11, 12, 13, 16, 18, 20, 21, 23, 27, 30). Built: 1 (22). Missing: 26.

### Survey 6: signed checksum lists, SSH server audit, kernel and file attribute status, locked memory, clipboard history and journal sealing

Surveyed on 2026-11-22 on branch `docs/research-security-survey-6` at commit `b9b81269`. Topics: a second signed-checksum tool, a remote SSH server audit, the Linux integrity measurement list, Linux file attributes, Windows platform security state, locked and non-dumpable process memory, Windows clipboard history exclusion and journal sealing. Basis: official documentation (the OpenBSD and kernel documentation, the man-pages, systemd and e2fsprogs man pages, Microsoft Learn and the ssh-audit repository README), not run-time behaviour. "Not found" means a case-insensitive grep of `iConsole/`, `iTerminal.Core/` and `iTerminal.Application.Formats/` (`*.cs`) on that branch and commit. A term sweep of items 1 to 38 found no status change. The unbounded term `scrypt` matches `IsCrypted` in the archive services; the word-bounded `\bscrypt\b` finds nothing, so item 2 stands.

**Signatures**

39. **signify check for signed checksum lists.**
    - Missing: `PublisherSignatureService.PickTool` names gpg, minisign and Sigstore only (`PublisherTool` in `iTerminal.Core/Services/Checksums/PublisherSignatureService.cs`). Nothing runs `signify` on a signed `SHA256` list.
    - Fits: a new `PublisherTool` value chosen in `PickTool` from the signature file's form, run through `IExternalProcessRunner` with a fixed argument list (`-C`, `-p`, `-x`, then the file). The public key comes from a key file the user names, never from beside the signed file, as the keyring rule in file-operations.md requires. The tool is installed through `SystemToolRuntimeDependency`, as `RarRuntimeDependency` is (runtime-dependencies.md).
    - Seen in: the OpenBSD signify man page, dated 16 July 2026 by its footer ([signify](https://man.openbsd.org/signify)). `-C` verifies a signed list and then each file it names; `-V` verifies a message against its signature; `-p` names the public key; `-x` names the signature file; exit status 0 means success. The portable project repeats the `-C` usage, is ISC-licensed and shows no release ([aperezdc/signify](https://github.com/aperezdc/signify)).
    - Not found: `signify`.
    - Unverified: the Debian and Ubuntu package name `signify-openbsd` (from a search summary, [signify-openbsd](https://manpages.debian.org/signify-openbsd)); the latest release of the portable project, which its page does not show; the verifier's arguments, read on the man page and not run.

**Network**

40. **ssh-audit scan of an SSH server's banner, host key and algorithms.**
    - Missing: nothing reads a remote SSH server's banner, host key or algorithm list. `NetworkToolService` has a TCP port check (`PortCheckAsync`) and an HTTP headers tool, and no SSH probe. The host keys the app records (`TrustedHostStore`) are the client's own trust decisions, a different check.
    - Fits: a new `NetworkToolKind` beside the port check in `iTerminal.Core/Services/NetworkTools/NetworkToolService.cs`, run through `IExternalProcessRunner` with the host and port as separate arguments after `--`. It runs only against a host the user names and confirms, as the other network tools do. The tool is installed through `SystemToolRuntimeDependency` by a package manager; the PyPI and Docker forms are outside the runtime-dependency pattern. Its notes are shown in the tool's own words, never as a verdict on the host (security-tools section 5, rule 9). This is not security-tools 3.6's service audit, which reads `sshd_config` on the local machine; this item reads a server from outside.
    - Seen in: the ssh-audit README ([jtesta/ssh-audit](https://github.com/jtesta/ssh-audit)). The project is MIT-licensed. It reads the server banner, host key, key exchange, cipher, MAC and compression algorithms, and reports the weak or legacy ones. Its usage examples pass a host and a port and no credentials. An exit code of 0 means every algorithm is considered secure in the standard audit. The latest dated release on the page is v3.9.0, dated 4 July 2026; the entry above it, v3.9.1-dev, has no date.
    - Not found: `ssh-audit`, `sshaudit`, `SSH-2.0`, `sshd_config`.
    - Unverified: a Windows build (a search snippet names one on the releases page, not read); the statement that a scan needs no login (inferred from the usage examples, not stated).

**Integrity**

41. **IMA measurement list status (Linux, read-only).**
    - Missing: nothing reads whether the kernel's Integrity Measurement Architecture is active or how many measurements it holds. No `securityfs` or `/sys/kernel/security` path is read; `LinuxSystemProbes` reads `/proc` and the `/sys` block, display and power paths.
    - Fits: a read-only probe in `iTerminal.Core/Services/SystemInfo/LinuxSystemProbes.cs`, shown in the System Info dialog and reported as a fact: present, not present, or needs a privilege. It runs on a background probe, as the other probes do.
    - Seen in: the kernel's IMA export and delete page, marked kernel 7.4.0-rc3 ([IMA measurements export and delete](https://docs.kernel.org/security/IMA-export-delete.html)). The measurements are exposed through `securityfs` in a binary and an ASCII interface; with `CONFIG_IMA_STAGING`, staged copies get a `_staged` suffix. Writes need root and `CAP_SYS_ADMIN`. The kernel security index links the template page ([kernel security index](https://docs.kernel.org/security/index.html)).
    - Not found: `securityfs`, `/sys/kernel/security`, `runtime_measurements`.
    - Unverified: the file name `ascii_runtime_measurements` under `/sys/kernel/security/ima/` (from a secondary wiki, [Gentoo IMA wiki](https://wiki.gentoo.org/wiki/Integrity_Measurement_Architecture)); whether reading the list needs root (the page states only the write rights); the line format (not described on the page).

42. **Immutable and append-only file flags (Linux, read-only).**
    - Missing: Properties (Ctrl+F12) shows the permission bits and, on Windows, the attributes, but not the Linux `immutable` and `append-only` flags. A file with the immutable flag cannot be opened for writing, deleted or renamed, so a wipe or a delete of it fails. Nothing reads these flags, so the app cannot name the flag as the reason.
    - Fits: two read-only rows in `PropertiesDialog`, in its Linux part beside the permission bits, read on a background task as the origin read is (`OriginTask`, file-operations.md). Two ways to read them: the `FS_IOC_GETFLAGS` ioctl through a libc import, the pattern `LinkService` already uses, or `lsattr -d --` through `IExternalProcessRunner` with a fixed argument list. A file system without flags gives a fact, not an error. The secure wipe can name the flag when an overwrite is refused (`SecureWipeService`).
    - Seen in: the chattr(1) man page, e2fsprogs 1.47.4, March 2025 ([chattr](https://www.man7.org/linux/man-pages/man1/chattr.1.html)). `a` lets a file be opened only for appending; `i` stops changes, deletion, renaming, linking and opening for writing. Only the superuser or a process with `CAP_LINUX_IMMUTABLE` can set or clear either. `lsattr` shows flags that `chattr` cannot change, and not every flag works on every file system; the page points to btrfs, ext4 and XFS for the details. The ioctl and its flag values are in ioctl_iflags(2), named by a search summary ([ioctl_iflags(2)](https://manpages.ubuntu.com/manpages/focal/man2/ioctl_iflags.2.html)).
    - Not found: `chattr`, `lsattr`, `FS_IOC`, `FS_IMMUTABLE`, `IOC_GETFLAGS`, `ioctl`.
    - Unverified: the flag values and ioctl numbers (not read on the fetched pages); the behaviour on file systems other than ext4 (not checked); whether `lsattr` is installed on the target systems (not checked).

**Hardening**

43. **Windows platform security state (Secure Boot, virtualization-based security, Credential Guard), read-only.**
    - Missing: nothing reads whether Secure Boot, virtualization-based security (VBS) or Credential Guard is on. The only WMI calls in the source read printers, the operating system and the computer name (`PrintService`, `SystemSettingsService`).
    - Fits: a read-only probe in `iTerminal.Core/Services/SystemInfo/WindowsSystemProbes.cs`, shown in the System Info dialog. It runs as a `Get-CimInstance` call through PowerShell, as `PrintService` and `SystemSettingsService` already do. Each fact is shown as on, off, or "needs an administrator" when the call is refused (the Secure Boot check needs one). Nothing on the machine is changed.
    - Seen in: the Credential Guard page on Microsoft Learn, updated 17 November 2026 ([Credential Guard](https://learn.microsoft.com/en-us/windows/security/identity-protection/credential-guard/)). Credential Guard relies on VBS and requires Secure Boot; TPM and UEFI lock are recommended; on Windows 11 22H2 and later it is enabled by default on eligible domain-joined devices that are not domain controllers. The Learn page for `Confirm-SecureBootUEFI` ([Confirm-SecureBootUEFI](https://learn.microsoft.com/en-us/powershell/module/secureboot/confirm-securebootuefi)) returns True or False, reports "not supported" on a BIOS computer, and needs administrator mode.
    - Not found: `DeviceGuard`, `SecureBoot`, `Win32_Tpm`, `credential guard`, `Confirm-SecureBootUEFI`.
    - Unverified: the properties of the `Win32_DeviceGuard` class and their codes. Its Learn page was not reached (the fetch returned not found), and a Microsoft Q&A thread ([Q&A](https://learn.microsoft.com/en-us/answers/questions/951827/use-get-ciminstance-to-get-win32-deviceguard)) and community pages give different codes for `SecurityServicesRunning`, so the class page must be read before a probe is written. Whether a given machine meets the default-enablement rules was not checked.

44. **Keep key material out of swap and core dumps.**
    - Missing: the derived keys and decrypted buffers are zeroed (`CryptographicOperations.ZeroMemory` in `FileEncryptionService` and `PasswordManager`), but nothing locks their pages in RAM or clears the process's dumpable flag. `ProtectedData` and the Data Protection keys appear in `PasswordManager`, which seals its stored keys; that is item 16, not this one.
    - Fits: a small platform helper in `iTerminal.Core/Services` (not `iConsole`, since it makes platform calls), used by `FileEncryptionService` and `PasswordManager` on the key buffers. On Linux it calls `mlock` through the libc import pattern (`LinkService`). Locking can fail on a limit, so the failure is ignored and zeroing stays the main step. Clearing the dumpable flag affects ptrace and `/proc` for the whole process and is a larger decision for the maintainer. On Windows, `ProtectedMemory` would encrypt a buffer in place with DPAPI, so the key would be decrypted for each use.
    - Seen in: the mlock(2) page, man-pages 6.19 ([mlock(2)](https://man7.org/linux/man-pages/man2/mlock.2.html)). Locked pages stay in RAM and are not paged to swap; an unprivileged caller is limited by `RLIMIT_MEMLOCK` and needs `CAP_IPC_LOCK`; locks are not inherited by a fork child and are removed by `execve` or exit. The PR_SET_DUMPABLE page, man-pages 6.19 ([PR_SET_DUMPABLE](https://man7.org/linux/man-pages/man2/PR_SET_DUMPABLE.2const.html)). The flag decides whether a signal that dumps core produces a core file and whether `ptrace` can attach; 1 is the normal value and 0 means not dumpable; it first appeared in Linux 2.3.20. The .NET ProtectedMemory page, updated 27 May 2026 ([ProtectedMemory](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.protectedmemory)). The class wraps the Windows DPAPI as `Protect` and `Unprotect`, which work in place with a scope value.
    - Not found: `mlock`, `VirtualLock`, `VirtualAlloc`, `dumpable`, `setrlimit`, `prctl`. The `srlimit` text in a Wikipedia URL matches `RLIMIT` only as a substring and is not a limit call.
    - Unverified: whether `ProtectedMemory` exists in .NET 11 (the fetched page lists .NET Framework versions only); the Windows `VirtualLock` behaviour (not read); whether locked pages are left out of a core dump (the mlock page does not say); the default `RLIMIT_MEMLOCK` on the target systems.

45. **Clipboard history and cloud-sync exclusion for copied secrets (Windows).**
    - Missing: Windows clipboard history and cloud sync take what the app copies. The text clipboard (`WindowsTextClipboardService` in `iTerminal.Core/Services/Clipboard/TextClipboardServices.cs`) writes `CF_UNICODETEXT` only, and the file clipboard registers `Preferred DropEffect` only. Nothing copies a password today: no clipboard call exists in `PasswordManager` or its dialogs, so the item matters once a secret copy exists (security-tools 3.4, clipboard auto-clear).
    - Fits: a flag on the Windows text clipboard write, set by the caller for a secret and written as the three registered formats beside the text. The `RegisterClipboardFormat` call is the one `WindowsFileClipboardService` already makes. Linux and macOS: no equivalent is sourced here, so the item is Windows only.
    - Seen in: Microsoft Learn, Clipboard Formats, updated 15 April 2025 ([Clipboard formats](https://learn.microsoft.com/en-us/windows/win32/dataxchg/clipboard-formats)). Three registered names: `ExcludeClipboardContentFromMonitorProcessing` (any data; keeps every format out of history and sync); `CanIncludeInClipboardHistory` (a DWORD, 0 keeps every format out of history, 1 asks for inclusion); and `CanUploadToCloudClipboard` (a DWORD, 0 keeps every format from sync). The names are obtained with `RegisterClipboardFormat`.
    - Not found: `ExcludeClipboard`, `CanIncludeInClipboardHistory`, `CanUploadToCloudClipboard`, `clipboard history`.
    - Unverified: how each Windows release treats the three formats (the page names no version); the Linux and macOS equivalents (not sourced).

**Auditing**

46. **Journal sealing check (systemd Forward Secure Sealing, Linux).**
    - Missing: nothing runs `journalctl --verify`, and nothing reads whether journal sealing is set up.
    - Fits: a read-only check in `iTerminal.Core/Services`, beside the authentication log summary (security-tools 3.7) and item 8, run through `IExternalProcessRunner` with fixed arguments: `journalctl --verify`, with `--verify-key` only when the user names the key. A set-up journal is a fact. A failed or missing check is shown as a result, never as a verdict that the machine was tampered with. A system without systemd gets "not available".
    - Seen in: the journalctl(1) man page, systemd 262~devel, fetched from upstream on 4 August 2026 ([journalctl](https://man7.org/linux/man-pages/man1/journalctl.1.html)). `--setup-keys` makes a sealing key that stays on the host and a verification key to keep elsewhere; `--verify` checks a journal for internal consistency and checks the seal when a verification key is given; `--verify-key` names that key; `--interval` sets how often the sealing key changes, 15 minutes by default. The version is a development build, not a release.
    - Not found: `journalctl`, `systemd-journal`, `verify-key`, `forward secure sealing`.
    - Unverified: what `--verify` reports (the page does not say whether it prints PASS, FAIL or missing tags); a secondary note that a plain verify can fail on an archive with no corruption (Ghaf documentation, not read in full); a search summary names a paper that reports weaknesses in journald's sealing, which was not read, so sealing is tamper evidence and not a guarantee.

**Suggested order**

These are the new items only, ranked by value to iTerminal.

1. Immutable and append-only flags (42): read-only and small, and it explains a wipe or delete that fails.
2. signify check (39): one fixed process call and a key the user names.
3. Key material out of swap and core dumps (44): best effort, and it limits what a process dump holds.
4. Windows platform security state (43): read-only, one block in the System Info dialog.
5. ssh-audit scan (40): needs a confirmed target and a runtime install.
6. Clipboard exclusion (45): small, but it waits for a secret copy to exist.
7. Journal sealing check (46): useful only where sealing is set up.
8. IMA measurement status (41): the least certain of the set, since the read privilege and the line format are unverified.

**Already covered, or considered and not added**

- Mark of the Web: partly present. `FileOriginService` reads `Zone.Identifier`, the `user.xdg.*` attributes and `com.apple.quarantine`, and Properties (Ctrl+F) shows and removes the mark (file-operations.md). The info-strip flag and the launch gate of security-tools 3.2 are still missing. security-tools.md is read-only, so section 2 and 3.2 are for the maintainer to update.
- Lynis and other Linux hardening audits: security-tools 3.6, no new item.
- gitleaks and other secret scanners: security-tools 3.4.
- LUKS and FileVault status: survey 5, not added.
- SLH-DSA (FIPS 205) signatures: another algorithm for item 3; not searched in this survey.
- PKCS#11 and smart-card signing: considered; not searched in this survey.
- diffoscope: binary comparison is present (`BinaryDiffView`); not researched.
- Active vulnerability scanners and intercepting proxies: declined under the stance in security-tools section 1 (exploitation and interception).
- `sshd_config` audit: security-tools 3.6; item 40 is the remote check.
- Argon2: item 2. The scrypt substring hit is noted above.
- Key storage on disk: item 16. Item 44 covers pages in RAM, a different risk.

Totals after this survey: 46 items. Partly: 11 (7, 11, 12, 13, 16, 18, 20, 21, 23, 27, 30). Built: 1 (22). Missing: 34.

### Survey 7: terminal escape sequences in file text, STIX indicators, PKCS #11 tokens, macOS code signing, systemd unit exposure, RPM package signatures and archive comparison

Surveyed on 2026-11-24 on branch `fix/build-warnings-3` at commit `c5c693b3`. Topics: the escape-sequence weakness and the terminal controls it reaches, a threat-indicator format, hardware-token signing, the macOS code-signature and Gatekeeper checks, the systemd sandboxing audit, the RPM package signature check and a structured comparison of archives and binaries. Basis: official documentation (the MITRE CWE entry, the xterm control-sequence reference, the OASIS STIX 2.1 and PKCS #11 specifications, Apple's archived code-signing guide and its Gatekeeper page, the systemd-analyze and rpmkeys manual pages and the diffoscope project page), not run-time behaviour. Where a fetched page was cut off or did not load, the item says so and the claim is marked unverified. "Not found" means a case-insensitive grep of `iConsole/`, `iTerminal.Application.Formats/`, `iTerminal.Core/` and `iTerminal.Security/` (`*.cs`) on that branch and commit. `iTerminal.Security/` is added to the scope because CLAUDE.md names it and commit `4f1d9b53` moved the file-security code there.

**Display**

47. **Terminal escape neutralisation in displayed file text.**
    - Present in part: the log view reads the colour and style codes and drops every other control sequence (`AnsiText` in `iConsole/Helper/LogHighlighting.cs`, used by `iConsole/Controls/LogView.cs`). Window titles and notifications are cleaned by `TerminalSequences.Sanitize` (`iConsole/Services/TerminalSequences.cs`), hyperlink targets are percent-encoded (`iConsole/Display/Hyperlinks.cs`), extracted document text loses its control characters (`iTerminal.Core/Documents/DocumentTextLimits.cs`), a paste into the text editor loses them (`iConsole/Controls/Editors/TextEditorControl.cs`), and the name mask flags control characters in file names (`iTerminal.Security/FileDisguise.cs`).
    - Missing: nothing removes or shows the escape character in the F3 text viewer or its text model. `iConsole/Model/TextModel.cs` and the `TextViewerControl` files hold no control-character filter. The path from the file on disk to the draw call was not traced, so whether escape bytes reach the output is unverified. If they do, the terminal interprets them, which is the case CWE-150 describes.
    - Fits: a pure function in `iConsole/Helper`, beside `TerminalSequences.Sanitize`, that gives each control character a visible form, applied when a viewer shows the text. It changes what is drawn and not the bytes on disk, so the editor's save path is unaffected. A test in `iConsole.Test` would cover it.
    - Seen in: the MITRE entry for escape, meta or control sequences, CWE 5.0 (page dated 28 October 2026). Terminal ANSI codes are its best-known case, its effects run from colour changes to moving the cursor, clearing the screen and fake prompts, and an allowlist of printable characters is the recommended mitigation ([CWE-150](https://cwe.mitre.org/data/definitions/150.html)). The xterm control-sequence reference, updated for patch #411 (23 August 2026): an OSC string ends with BEL or ST, and OSC 52 sets the clipboard or, with a query, reads it. The control can be disabled by the `allowWindowOps` resource ([ctlseqs](https://invisible-island.net/xterm/ctlseqs/ctlseqs.html)). The app writes OSC 52 itself (`iConsole/Services/Osc52TextClipboardService.cs`), so a file's sequence would reach the same clipboard path.
    - Not found: `ansi injection`, and `IsControl` or `\u001b` in `iConsole/Model/TextModel.cs` and `iConsole/Controls/Viewers/`. The term `strip.*escape` matches three files, none of them a viewer.
    - Unverified: the F3 draw path (not traced); the default of `allowWindowOps` (not reached in the fetched text); which terminals honour OSC 52.

**Detection**

48. **STIX 2.1 indicator reader.**
    - Missing: nothing reads a STIX bundle, so a list of shared indicators cannot be matched against the SHA-256 of a file.
    - Fits: a parser in `iTerminal.Application.Formats`, beside the CycloneDX, SPDX and SARIF readers (items 4, 34 and 25), that reads the indicator objects and the `hashes` of file observables. The file's digest comes from `ChecksumService`, and a hit is shown as a hint that names the indicator and its source, never as a verdict. A TAXII feed would be a network call and is outside this item.
    - Seen in: the STIX 2.1 specification, an OASIS Standard incorporating draft 01 of Errata 01, dated 2 April 2025. Indicators are STIX domain objects, bundles wrap objects, and a file's hashes are a table keyed by the algorithm name, with SHA-256 recommended ([STIX 2.1](https://docs.oasis-open.org/cti/stix/v2.1/stix-v2.1.html)). The copyright is OASIS Open's, with copying allowed when the notices are kept.
    - Not found: `stix`, `indicator of compromise`, `threat intel`, `taxii`, `misp`, `\bioc\b`. The word `indicator` matches only UI controls (`StepIndicator`, `ReadOnlyIndicator`).
    - Unverified: the file-object section (the fetched text stopped before it, so an MD5 key was not seen); the approval of STIX 2.1 as an OASIS Standard on 10 June 2021, from a search summary ([OASIS](https://www.oasis-open.org/?p=7287)); whether a STIX 2.2 is in progress (not stated in the text read).

**Signatures**

49. **PKCS #11 signing with a key that stays on a token.**
    - Present in part: Windows Authenticode signing selects a certificate from `Cert:\CurrentUser\My` by thumbprint (`iTerminal.Core/Services/Signing/SignatureService.cs`, lines 238 to 270), so a certificate that the Windows store holds can sign. Whether a smart-card certificate appears there was not tested (unverified). PEM signing reads a key file the user names.
    - Missing: no PKCS #11 module is loaded, and no path exists on Linux or macOS. A key that cannot leave a hardware token therefore cannot sign for the in-process `.sig` format or for a publisher check, and the PIN is not handled anywhere.
    - Fits: an `I*Service` in `iTerminal.Core/Services/Signing` that loads a module the user names (not shipped), opens a session, asks for the PIN through the password prompt and holds it in memory only, and signs the SHA-256 of the file with the token's key. The result has the shape the verifier already checks. A module installed on demand follows the runtime-dependency pattern (runtime-dependencies.md); a module the user installed does not need it.
    - Seen in: the PKCS #11 Base Specification Version 3.0, an OASIS Standard dated 15 June 2020. It defines `C_Sign` and `C_Verify`, the user types for login and the private-key object ([PKCS #11 3.0](https://docs.oasis-open.org/pkcs11/pkcs11-base/v3.0/pkcs11-base-v3.0.html)). The copyright notice allows copying with the notices kept, under the RF on RAND Terms mode.
    - Not found: `pkcs11`, `C_Sign`, `CKA_`, `smart card`, `SmartCard`, `\bpiv\b`, `hardware token`. The word `pkcs` matches only the PKCS #1, #7 and #12 uses in `SignatureService`, `Rfc3161`, `AuthenticodeCertificates`, `PdfSignatureReader` and `TlsCertificateFactory`.
    - Unverified: the status of version 3.2. The committee specification 01 PDF did not read as text, and the search summary gives a public review in 2025 and no Standard status ([PKCS #11 3.2 CS01](https://docs.oasis-open.org/pkcs11/pkcs11-spec/v3.2/cs01/pkcs11-spec-v3.2-cs01.pdf)). The Windows store's handling of token certificates was not tested.

50. **macOS code signature and Gatekeeper status (read-only).**
    - Present in part: the Mach-O reader sets `Signed` when the code-signature load command is present (`iTerminal.Application.Formats/Executables/MachOAnalyzer.cs`, line 154), and the analysis result carries that flag. `FileOriginService` reads the `com.apple.quarantine` value, which Properties shows (file-operations.md, Mark of the Web).
    - Missing: no check that a bundle's or a binary's signature is valid, and no Gatekeeper assessment. The presence flag is a fact about the file, not a valid signature. The word-bounded `\bcodesign\b` and `spctl` are not found.
    - Fits: a macOS-only, read-only check in `iTerminal.Core/Services`, run through `IExternalProcessRunner` with a fixed argument list (a `codesign` verify call, then `spctl` for an app bundle), on a background task, with a row in Properties beside the quarantine row. The row shows the tool's own words and names the tool.
    - Seen in: Apple's archived Code Signing Guide, the section on examining a code signature. It gives `codesign -v` as the check, a deep option that extends it to nested code, and what a successful check reports ([Code Signing Guide](https://developer.apple.com/library/archive/documentation/Security/Conceptual/CodeSigningGuide/Procedures/Procedures.html)); the guide is dated 2016. Apple's Gatekeeper page, published 19 December 2024, says downloaded software needs a Developer ID signature or an App Store origin, notarization and no alteration since signing ([Gatekeeper](https://support.apple.com/guide/security/gatekeeper-and-runtime-protection-sec5599b66df/web)).
    - Not found: `\bcodesign\b`, `spctl`, `gatekeeper`, `notariz`. The code-signature load command is read as the number 0x1D, not by name.
    - Unverified: the current `codesign` and `spctl` options, because the official man pages did not load. The `--strict` option comes from an unofficial mirror of the man page dated 2011 ([codesign mirror](https://keith.github.io/xcode-man-pages/codesign.1.html)). Whether `spctl --assess` needs an app bundle is from a secondary summary.

**Hardening**

51. **systemd unit exposure audit (`systemd-analyze security`, Linux, read-only).**
    - Missing: nothing reads unit files, and no `systemd-analyze` or `systemctl` call exists. The persistence review in security-tools 3.6 lists unit files but not their sandboxing settings.
    - Fits: a Linux row or page in the persistence review (security-tools 3.6), with one `IExternalProcessRunner` call and a fixed argument list, run on a background task. It shows each unit's exposure value as the tool prints it. The value estimates how little the unit restricts itself; a high value is not a claim that the service is vulnerable.
    - Seen in: the systemd-analyze man page for systemd 262. The `security` verb estimates an exposure value from 0.0 to 10.0 for the settings systemd enforces, and a high value means little sandboxing. The page says that a high value does not prove a weakness and that protections inside a service's own code are not counted. `--offline` reads unit files without PID 1, and `--json` gives the table in machine form ([systemd-analyze](https://www.freedesktop.org/software/systemd/man/latest/systemd-analyze.html)).
    - Not found: `systemd-analyze`, `systemctl`, `NoNewPrivileges`, `ProtectSystem`, `/etc/systemd`, `list-units`.
    - Unverified: the rating labels (MEDIUM, EXPOSED and UNSAFE are from a search summary; the fetched page names only OK, as an example); whether system units need root (not stated on the page).

52. **RPM package signature check (`rpmkeys --checksig`).**
    - Missing: nothing checks the digests and signatures of a `.rpm` file. The package-manager dialog (`iTerminal.Core/Dialogs/PackageManager/`) holds no `rpm` term. Item 36 is a different check, installed files against the package database.
    - Fits: a read-only action on a `.rpm` file, from Properties (Ctrl+F12) or the package dialog, through the runner the package dialog already uses, with a fixed argument list. The keys come from the RPM database, which the user fills with the import command, and never from beside the package, as file-operations.md requires for publisher keys. The verdict is rpm's own OK or NOT OK, with its per-class letters. No local equivalent for `.deb` files was found in the sources read, so this item does not cover them.
    - Seen in: the rpmkeys(8) page for RPM 6.1.0, dated 20 August 2026. `--checksig` checks the digests and signatures in a package file. Each class prints in lower case when it passes and in upper case when it fails, and the package gets OK or NOT OK. An expired signature or one with a legacy algorithm is ignored unless no trusted signature remains. `--import` takes ASCII-armoured keys, and `--verbose` lists each check with a result such as OK, NOKEY or BAD ([rpmkeys](https://rpm.org/docs/6.1.x/man/rpmkeys.8)).
    - Not found: `rpmkeys`, `rpm -K`, `debsig`, `dpkg-sig`. The term `checksig` matches only method names with `CheckSignature` in the timestamp and PDF readers, not an rpm call.
    - Unverified: the exact argument form (not run); the default `%_pkgverify_level` macro (not read); the rpm licence (not read).

**Integrity**

53. **Structured comparison of archives and binaries (diffoscope).**
    - Present in part: a byte-level comparison (`iTerminal.Core/Dialogs/BinaryDiffView.cs`), a text diff (`iTerminal.Core/Dialogs/FileDiffDialog.cs`) and a folder comparison by name, size and date (`CompareFoldersDialog`). Security-tools 3.7 proposes a folder comparison by hash.
    - Missing: nothing unpacks an archive to compare its members, and nothing converts a binary (ELF, PE, class file or PDF) into readable form before comparing. The compare dialogs hold no archive reader (`ZipArchive` is not found in `FileDiffDialog.cs`, `CompareFoldersDialog.cs` or `BinaryDiffView.cs`).
    - Fits: a comparison service in `iTerminal.Application.Formats` for the in-app readers, or a diffoscope call installed on demand through `SystemToolRuntimeDependency`, as `RarRuntimeDependency` is (runtime-dependencies.md). Either shows its result in `FileDiffDialog`. Unpacking an archive is the risky part. It runs out of process with a time limit, uses the archive safety checks of security-tools 3.2 (paths that leave the folder and size ceilings), and never runs or opens what it unpacks.
    - Seen in: the diffoscope project page, latest release 339 dated 13 November 2026, licensed GPL-3.0-or-later. It unpacks archives recursively (ZIP, tar, ar, cpio, RPM, ISO 9660 and compressed streams), converts binary formats (ELF, PE32, Java class files and WebAssembly among them), and is developed under the Reproducible Builds effort ([diffoscope](https://diffoscope.org/)).
    - Not found: `diffoscope`, `reproducible`, `ArchiveCompare`.
    - Unverified: the full format list (taken from the page summary, not the documentation); availability in winget and Homebrew (not checked; distribution packages appear in search results only); the GPL licence means the tool is run as a separate program and never linked, which the maintainer should confirm against the project's policy.

**Suggested order**

These are the new items only, ranked by value to iTerminal.

1. Terminal escape neutralisation (47): it closes a path from a file to the terminal, and it is a pure function with a viewer change.
2. systemd unit exposure audit (51): read-only, one call, and it fits the persistence review.
3. RPM package signature check (52): read-only, and it reuses the package dialog.
4. macOS code signature and Gatekeeper status (50): read-only and macOS only, and it extends the Mach-O flag.
5. STIX indicator reader (48): a pure parser, but it needs an indicator source the user chooses.
6. diffoscope comparison (53): useful, but it unpacks untrusted archives and adds a runtime dependency.
7. PKCS #11 signing (49): the largest, with a native module, PIN handling and a platform split.

**Already covered, or considered and not added**

- YARA and ClamAV: security-tools 3.2. Lynis: security-tools 3.6. gitleaks: security-tools 3.4. OSV-scanner: security-tools 3.6.
- SLH-DSA and ML-KEM: item 3. Sigstore Rekor transparency log: items 19 and 38.
- journalctl sealing: item 46. `rpm --verify` and `debsums` for installed files: item 36. signify: item 39.
- Executable analysis of PE, ELF and Mach-O: security-tools section 2 (Have). Authenticode checks of updates: present (`AuthenticodeVerifier`).
- Git signature letters: item 10. Windows certificate-store signing: partly present, item 49.
- A hardware-key passkey signing extension: found in a search result only, not read. Item 32 covers passkeys.
- Windows trusted root store audit: not researched in this survey.
- Linux audit rule status (auditd): not researched in this survey.
- Debian `.deb` signature check: no local check found in the sources read, so not added.
- Google Tink hardware-token support: the search returned nothing, so not added.

#### Status after the pull of 2026-11-24

- Items 1 to 46 were re-checked by a term sweep of the terms in each "Not found" list, on commit `c5c693b3`. No status change was found. Items 4, 13, 21 and 30 were checked by hand: item 4 is still a writer (`iTerminal.Core/Dialogs/Dotnet/SolutionViewerDialog.cs`, `iTerminal.Core/Model/Dotnet/SbomResult.cs`); item 21 still has no Landlock, `no_new_privs` or `prctl` call, and the bubblewrap code is in `SessionSandboxes.cs` and `ProcessContainerSandbox.cs`; item 30 still has its one `FixedTimeEquals` call (`FileShareRequestHandler.cs`); item 13's reader is `iTerminal.Application.Formats/Services/AuthenticationResultsReader.cs`.
- Item 10 is still Partly: `iTerminal.Core/Model/Git/GitSignature.cs` reads `%G?`, and `%GS` is not found. Item 12 is still Partly: `iTerminal.Security/FileDisguise.cs` holds no script or confusable term.
- Text correction to item 44: the survey 6 text says `ProtectedData` appears in `PasswordManager`. It does not. The file uses `Microsoft.AspNetCore.DataProtection` (`IDataProtector`, `iTerminal.Core/Services/PasswordManager.cs`, lines 5, 225 and 387), and no `ProtectedData` type is referenced. Item 44 stays Missing.
- The open issue on default-on RFC 3161 stamping still matches the source. The registration is at `iTerminal.Core/Application/iTerminalApplicationBuilderExtension.cs` line 377 (it was line 381), and `StampAsync` in `EvidenceNotebookService.cs` still checks only that a stamper is registered.
- Path change: `iTerminal.Core/Services/Executables/ElfAnalyzer.cs` no longer exists; the analyser is `iTerminal.Application.Formats/Executables/ElfAnalyzer.cs`, as survey 5 recorded.
- Totals were recounted from the status lines. Survey 5's consolidation listed 11 Partly and left out items 5 and 10, whose own status lines say Partly. Item 13's status line reads "Built for the topmost header", and its status block says Partly, so it is counted as Partly here. Before this survey: Partly 13 (5, 7, 10, 11, 12, 13, 16, 18, 20, 21, 23, 27, 30), Built 1 (22), Missing 32.
- Totals after this survey: 53 items. Partly: 17 (5, 7, 10, 11, 12, 13, 16, 18, 20, 21, 23, 27, 30, 47, 49, 50, 53). Built: 1 (22). Missing: 35.

### Survey 8: Linux audit and TPM state, executable capability reports, a learned file-type detector and the Windows trust store, with a refresh against main

Surveyed on 2026-11-26 on main at commit `54128d5f`. The checkout was on the branch `docs/compare-console-refresh-2026-11-26`, which points at the same commit. Topics: the Linux audit subsystem and TPM measurement state, a capability report for executables, a learned content-type detector and a listing of the Windows root certificate store. The survey also re-checks the gaps of surveys 1 to 7 against the five commits since `c5c693b3`. Basis: official documentation (the auditctl man page, the tpm2-tools manual, the Microsoft Learn X509Store reference and the project pages of capa, Magika and YARA-X), not run-time behaviour. "Not found" means a case-insensitive grep of `iConsole/`, `iTerminal.Application.Formats/`, `iTerminal.Core/` and `iTerminal.Security/` (`*.cs`) at that commit.

**Integrity**

54. **Capability report for executables (capa).**
    - Missing: nothing lists the capabilities of a PE, ELF, .NET module or shellcode file. The executable analysers in `iTerminal.Application.Formats/Executables/` (`ExecutableAnalyzer`, `PeAnalyzer`, `ElfAnalyzer`, `MachOAnalyzer`) report structure, headers and flags, not rule-based capabilities.
    - Fits: a report beside the executable analysis, shown in the F3 executable view. It runs as an external process through `IExternalProcessRunner` with a fixed argument list, on a background task, and its output is shown in the tool's own words. The tool is a standalone binary from its GitHub release, so it follows the `OllamaRuntimeDependency` contract in runtime-dependencies.md: the download is checked against the digest GitHub records, and an asset without one is refused. The rules come from a second repository, which must be pinned in the same way. The pip route is outside the pattern. A capability is a rule match on the file, never a verdict that the file is harmful (security-tools section 5, rule 9).
    - Seen in: the capa README on GitHub, which gives the Apache-2.0 licence, the targets (PE and ELF files, .NET modules and shellcode), the MITRE tables of its output, the `-vv` evidence view, the standalone binaries that need no install, and a warning that packed or obfuscated samples give incomplete results ([capa](https://github.com/mandiant/capa)). The rules are in the separate `mandiant/capa-rules` repository, named by the README.
    - Size: not estimated in the survey. Effort note: a runtime dependency and a second pinned download for the rules.
    - Not found: `\bcapa\b`, `att&ck`, `attack technique`. The word `mitre` matches only unrelated text (in the to-do and file-preview code).
    - Unverified: the latest release tag and its date (the fetched page's Releases section was empty); whether release assets carry the GitHub digest that the contract needs; whether the standalone binary reads a file without executing it (the README says static analysis, and the claim was not tested).

55. **Learned content-type detection (Magika).**
    - Missing: file types come from the name, the magic bytes that `FileDisguiseChecker` reads and the mismatch rules in `iTerminal.Security/FileDisguise.cs`. Nothing uses a learned model, so a file with no known signature, such as a script or a source file without a shebang, gets no second opinion. Terms: `magika`, `libmagic` (both not found).
    - Fits: a second opinion in `iTerminal.Security/FileDisguise.cs`, reported as one line beside the existing type mismatch in `FileDisguiseMessage`, and never replacing it. The model runs as an external process through `IExternalProcessRunner`, or as a binary installed on demand under the `OllamaRuntimeDependency` contract, since the project publishes prebuilt binaries on GitHub Releases. The pip, npm and cargo forms are outside the pattern. The line names the model's label and its score, and a low score is a fact about the model, not about the file.
    - Seen in: the Magika README on GitHub, which gives the Apache-2.0 licence, the output (label, group, MIME type, extensions, a text flag and a score), the install forms and a model of a few megabytes ([magika](https://github.com/google/magika)). The Google Open Source blog announced Magika 1.0 in November 2025, from its headline only ([Magika 1.0](https://opensource.googleblog.com/2025/11/announcing-magika-10-now-faster-smarter.html)).
    - Size: not estimated in the survey. Effort note: a process call and a release-binary download, with a test corpus of mixed files.
    - Not found: `magika`, `libmagic`, and `file type detect` on the MIME `Content-Type` readers only (`MimeMessageReader` and `MimeParser`, which are not file-type detectors).
    - Unverified: the current release version (the fetched page showed only the 2.0 release candidates, `2.0.0rc0` and later); whether the model ships inside the package (the page did not say); the content of the 1.0 announcement (headline only); the research paper's count of 113 content types, from a search summary ([arXiv 2409.13768](https://arxiv.org/abs/2409.13768)).

**Hardening**

56. **Linux audit subsystem status (`auditctl -s`, read-only).**
    - Missing: nothing reads whether the kernel audit subsystem is enabled, whether the audit daemon runs, or how many records were lost. Terms: `auditctl`, `auditd`, `audit subsystem`, `CAP_AUDIT` (all not found). Item 8 and item 46 read logs, not the audit state.
    - Fits: a row in `LinuxSystemProbes` (`iTerminal.Core/Services/SystemInfo/LinuxSystemProbes.cs`), shown in the System Info dialog. It runs `auditctl -s` through `IExternalProcessRunner` with a fixed argument list, on a background probe. Each field is shown as a fact: enabled, failure mode, daemon process ID, backlog and lost records. "Not installed" and "needs root" are given as facts. Nothing is changed.
    - Seen in: the auditctl(8) man page of the Linux audit project, dated September 2023 with an HTML copy fetched in 2026 ([auditctl(8)](https://www.man7.org/linux/man-pages/man8/auditctl.8.html)). The `-s` option reports the in-kernel settings: enabled (0 off, 1 on, 2 locked until reboot), failure mode, process ID of the daemon (0 when none runs), rate limit, backlog limit, lost records and the queued backlog. `-i` with `-s` turns the numbers into words.
    - Size: not estimated in the survey. Effort note: one read-only probe and a fixed process call.
    - Not found: `auditctl`, `auditd`, `audit subsystem`, `CAP_AUDIT`.
    - Unverified: whether `-s` needs root (the page does not say, and search results show it run with `sudo`); the exit code of `-s` (not given on the page).

57. **TPM 2.0 measured-boot values (`tpm2_pcrread`, read-only).**
    - Missing: nothing reads a TPM or its platform configuration registers, so the measured-boot state of a Linux machine is not shown. Terms: `tpm2`, `tss2`, `pcrread`, `measured boot` (not found). The word `pcr` is not found as a whole word. Item 43 covers Secure Boot and TPM on Windows, and item 35 covers Secure Boot and lockdown on Linux.
    - Fits: a read-only block in `LinuxSystemProbes`, beside item 56, shown in the System Info dialog. It calls `tpm2_pcrread` through `IExternalProcessRunner` with a fixed argument list (a hash bank and a PCR list). The values are facts, and no expected value is shipped: a comparison with a value the user supplies is a separate step the user asks for. The tool is installed through the system's package manager by `SystemToolRuntimeDependency`, and an absent tool is shown as "not installed".
    - Seen in: the tpm2_pcrread(1) manual of tpm2-tools, stable documentation with no version shown. With no arguments it prints every PCR and bank, and a bank and PCR list narrows the output. Its default output is YAML, `-o` writes the binary values, and one dump can hold about 24 PCRs on most TPMs ([tpm2_pcrread](https://tpm2-tools.readthedocs.io/en/stable/man/tpm2_pcrread.1/)).
    - Size: not estimated in the survey. Effort note: a read-only probe that depends on a system tool and a TPM.
    - Not found: `tpm2`, `tss2`, `pcrread`, `measured boot`, `\bpcr\b`.
    - Unverified: the default TCTI device and the access rights needed (the page does not say; a search summary names `/dev/tpm0`, unverified); how PCRs are extended during boot (not sourced); whether the kernel exposes the values another way, which was not checked.

58. **Windows root certificate store listing (read-only).**
    - Missing: nothing lists the certificates of the machine's or the user's trusted root store. Terms: `StoreName`, `X509Store`, `OpenExistingOnly` (not found). The word `trusted root` appears only in comments of the chain code (`AuthenticodeVerifier`, `Rfc3161`). `CertificateReader` in `iTerminal.Application.Formats/Certificates/` reads one file at a time and builds no chain.
    - Fits: a read-only list in `iTerminal.Application.Formats/Certificates` for the F3 certificate view, or a Windows row in `WindowsSystemProbes`. It opens the Root store of the current user, and the local machine's store where the process may read it. Each certificate shows its subject, issuer, expiry and a count. The list states what the machine trusts and gives no verdict on any entry. The store is opened read-only, so `Add` and `Remove` are never called. The read is local and sends nothing.
    - Seen in: the X509Store class reference on Microsoft Learn, whose metadata gives an update of 9 September 2026 and a `ms.date` of 1 July 2025. It names the constructor with a `StoreName` and a `StoreLocation`, the `OpenExistingOnly` flag, and the `Certificates` property, and its example enumerates the standard stores ([X509Store](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.x509certificates.x509store)).
    - Size: not estimated in the survey. Effort note: a Windows-only list through a framework class, with a read-only test on a fixed store.
    - Not found: `StoreName`, `X509Store`, `OpenExistingOnly`, `RootStore`.
    - Unverified: whether a `LocalMachine` read needs an administrator (the page does not say); the Linux equivalent, which this item does not cover; whether the list includes the roots the operating system supplies (not checked).
    - Related: item 18 checks the revocation of a chosen certificate; this item lists the store that such a check would trust.

**Suggested order**

These are the new items only, ranked by value to iTerminal.

1. Linux audit subsystem status (56): one read-only probe and a fixed process call, and it shows whether any audit runs.
2. Windows root store listing (58): read-only and local, through a framework class.
3. Capability report (54): a release binary under the Ollama contract, and a useful addition to the executable analysis.
4. Learned content-type detection (55): a second opinion, which needs an install decision and a version check first.
5. TPM measured-boot values (57): read-only, but it needs a system tool and a TPM, and gives no verdict without a reference.

**Already covered, or considered and not added**

- YARA-X: security-tools 3.2 says a newer YARA was not checked. This survey found the YARA-X release page marking v1.25.0 as Latest (the year is not shown on the page, so it is unverified). Classic YARA is covered by security-tools 3.2, so no new item.
- Windows event-log hunting with Sigma rules (Hayabusa and Chainsaw): not researched in this survey; they overlap item 8.
- Secure Boot and TPM state on Windows: item 43. Secure Boot and lockdown on Linux: item 35.
- Executable analysis of PE, ELF and Mach-O: security-tools section 2 (Have), with item 54 adding a capability report.

#### Status after the pull of 2026-11-26

- No item changed status. Five commits follow `c5c693b3`: `54128d5f` (find in `iConsole/Controls/LogView.cs`), `a2ac89ad` (encrypted Office files, `iTerminal.Core/Documents/Extractors/OfficeTextExtractor.cs`), `a08c9370` (the password manager on Ctrl+Shift+X, `iTerminal.Core/Commands/PasswordManagerDialogCommand.cs`), `ce876097` (documentation) and `feb26d03` (a merge). None closes a gap in this document: `a2ac89ad` reports an encrypted Office file and adds no control, and no item in this document covers that file state; `a08c9370` moves a key chord, which no item names; `54128d5f` does not change the escape handling of item 47, which stays Partly.
- Items 4, 5, 7, 10, 11, 12, 13, 16, 18, 21, 22, 30, 35, 42 and 47 were checked by hand against the cited paths and terms. Item 4 is still a writer (`iTerminal.Core/Services/Dotnet/DotnetSolutionService.cs`, with a 1.6 schema). Item 10 is still Partly: `%G?` is read in `iTerminal.Core/Services/Git/GitDriveService.cs` and `GitService.cs`, and no `%GS` format exists. Item 16 still has no Secret Service or keychain call. Item 21 still has no Landlock, `no_new_privs` or `prctl` call. Item 30 still has one `FixedTimeEquals` call (`FileShareRequestHandler.cs`). Item 42 has no `FS_IOC`, `chattr` or `lsattr` term. Item 47 has no escape filter in the text model. The open issue on default-on RFC 3161 stamping still matches the source, with the registration at `iTerminal.Core/Application/iTerminalApplicationBuilderExtension.cs` line 377.
- A term sweep of about 60 further terms, one per remaining item, found no change. Every item with a term in the sweep still has no match for it.
- Path and line drift, which is not a status change: `iTerminal.Core/Services/Executables/ElfAnalyzer.cs` is still gone (it is `iTerminal.Application.Formats/Executables/ElfAnalyzer.cs`), and the `NoCheck` setting in item 18 is at line 298 of `PdfSignatureReader.cs`, not line 295.
- Totals after this survey: 58 items. Partly: 17 (5, 7, 10, 11, 12, 13, 16, 18, 20, 21, 23, 27, 30, 47, 49, 50, 53). Built: 1 (22). Missing: 40 (the 35 above and items 54 to 58).

#### Status after the signer and header-grade change (2026-11-26)

- **Item 20 (HTTP security-header grade): built.** `SecurityHeaderGrader` is a pure function in `iTerminal.Security`. It grades five core headers A to F, flags Server and X-Powered-By for removal, marks Expect-CT and Public-Key-Pins as deprecated, and lists the cross-origin policies and Permissions-Policy as not sent without counting them. Tests: `iTerminal.Security.Test/Headers/SecurityHeaderGraderTest.cs`. The HTTP headers tool itself has no network test.
- **Item 10 (git commit signature status): still Partly, with the signer added.** `%GS` is read in `GitService` and `GitDriveService`, and `GitCommit.Signer` carries it. Tag signatures and `%GK` remain missing.
- **Item 5 (.lnk inspector): already built, not changed.** `iTerminal.Application.Formats/Services/ShellLinkReader.cs` is wired to the F3 text viewer through `FileToTextConverterService`. The status above (Partly) is right: the info-strip line, the target ID list and the extra-data blocks are still missing.
- Totals after this change: Partly 16 (item 20 left the list), Built 2 (items 20 and 22), Missing 40.

### Survey 9: an SCAP compliance scanner, a host hardening audit, a Linux allowlisting status, the KeePass and SOPS file headers, the CISA KEV feed and the Rekor transparency log

Surveyed on 2026-11-28 on the branch `fix/screen-saver-keys` at commit `7ce9b55a`. Topics: an SCAP compliance evaluator (OpenSCAP), a host hardening audit (Lynis), an application allowlisting daemon for Linux (fapolicyd), the outer header of a KeePass database (KDBX), the marker of a file encrypted with SOPS, the CISA Known Exploited Vulnerabilities catalogue and the Rekor transparency log. The basis is official documentation (project repositories and their README files, the release records read through the GitHub release API, the KeePass specification pages, the CISA mirror's schema and the Rekor OpenAPI file), not run-time behaviour. "Not found" means a case-insensitive grep of `iConsole/`, `iTerminal.Application.Formats/`, `iTerminal.Core/` and `iTerminal.Security/` (`*.cs`) at that commit. The same sweep re-checked items 10, 16, 21, 30, 42, 49 and 50 against their terms and found no change of status.

**Hardening**

59. **SCAP compliance evaluation (OpenSCAP `oscap`).**
    - Missing: nothing runs SCAP content (an XCCDF benchmark, OVAL definitions or a source data stream) or shows its pass and fail results. Terms: `oscap`, `xccdf`, `OVAL`, `SCAP`, `compliance` (not found). The only `datastream` match is the Docker tar stream, which is unrelated. Item 56 reads one audit setting and does not evaluate a benchmark.
    - Fits: a runtime tool through `SystemToolRuntimeDependency`, installed by the system's package manager as `FfmpegRuntimeDependency` is. It runs through `IExternalProcessRunner` with a fixed argument list (one profile, with the results written to a file in the data folder), on a background task, and its result is shown as a list in a dialog, in the tool's own terms. The SCAP content is data, and any download of it needs its own pinned digest before it is used. This is the engine a benchmark-style report (security-tools section 3.6) could use.
    - Seen in: the OpenSCAP README on GitHub, which gives the LGPL-2.1 licence, describes the toolkit as a NIST-certified SCAP 1.2 implementation, and names the `oscap` commands for XCCDF, OVAL, source data streams and OCIL ([OpenSCAP](https://github.com/OpenSCAP/openscap)). The release record shows version 1.4.6, published on 22 October 2026 ([release API](https://api.github.com/repos/OpenSCAP/openscap/releases/latest)).
    - Size: not estimated in the survey. Effort note: a runtime dependency, a content-pack decision and a results parser.
    - Not found: `oscap`, `xccdf`, `OVAL`, `SCAP`, `compliance`.
    - Unverified: whether `oscap xccdf eval` changes nothing on the system (the README was read for its commands, not for side effects, so no read-only claim is made); whether it needs root; the output formats it writes (the README summary did not name ARF); and the digest or signature of SCAP Security Guide content (not checked).

60. **Host hardening audit (Lynis).**
    - Missing: nothing runs a host hardening audit or reads its report. Terms: `lynis`, `CISOfy`, `lynis-report`, `hardening index` (not found). Items 31 and 56 read single controls, not a whole audit.
    - Fits: a runtime tool. The release asset follows the `OllamaRuntimeDependency` contract only if GitHub records a digest for it, since an asset without one is refused; otherwise the system's package manager is used through `SystemToolRuntimeDependency`. The audit runs through `IExternalProcessRunner`, and the report it writes is read back and shown as the tool's own warnings and suggestions. The version check that the project page lists as a step of a scan contacts a network service, so it must stay off unless the user asks (security-tools section 5, rule 8). The tool writes its own files, so a test needs a sandbox replacement in `SandboxServices`.
    - Seen in: the Lynis README on GitHub, which gives the GPL-3.0 licence, describes a security auditing and hardening tool for UNIX-like systems, and names compliance checks for HIPAA, ISO 27001 and PCI DSS ([Lynis](https://github.com/CISOfy/lynis)). The project page names `lynis.log` (technical detail) and `lynis-report.dat` (findings), and the version check ([Lynis project page](https://cisofy.com/lynis/)). The release record shows version 3.1.7, published on 25 June 2026 ([release API](https://api.github.com/repos/CISOfy/lynis/releases/latest)).
    - Size: not estimated in the survey. Effort note: a runtime dependency, a report reader and a switch for the network check.
    - Not found: `lynis`, `CISOfy`, `lynis-report`, `hardening index`.
    - Unverified: whether a full audit needs root; where the two output files go on each system; the layout of `lynis-report.dat`, which the page did not describe; whether the version check can be switched off (not checked).

61. **Linux application allowlisting status (fapolicyd).**
    - Missing: nothing reads the state of an application allowlisting daemon on Linux. Terms: `fapolicyd`, `allowlist`, `whitelist`, `fanotify` (not found). Item 15 covers Windows application control and item 31 covers SELinux and AppArmor; neither reads this daemon.
    - Fits: a read-only Linux row in `LinuxSystemProbes`, beside the audit row of item 56, in the System Info dialog. The row shows whether the service runs, which policy is compiled, the result of the rule check (`fapolicyd-cli --check-rules`) and the number of trust entries, each as a fact. The probe calls `fapolicyd-cli` through `IExternalProcessRunner` with a fixed argument list. It never runs the commands that change the trust database (`--file add` and `--update`). "Not installed" and "needs root" are shown as facts.
    - Seen in: the fapolicyd README on GitHub, which gives the GPL-3.0 licence, the kernel requirement (4.20 or later, with `FANOTIFY_OPEN_EXEC_PERM`), the trust database under `/var/lib/fapolicyd/`, the trust file with SHA-256 entries, first-match-wins rule order, the two shipped policies and the rule check ([fapolicyd](https://github.com/linux-application-whitelisting/fapolicyd)). The release record shows version 2.0.2, published on 14 October 2026 ([release API](https://api.github.com/repos/linux-application-whitelisting/fapolicyd/releases/latest)). The page links a Debian FAQ that says the maintainers are looking for collaborators, so the maintainer should judge the project's upkeep before depending on it.
    - Size: not estimated in the survey. Effort note: one read-only probe with fixed arguments, beside item 56.
    - Not found: `fapolicyd`, `allowlist`, `whitelist`, `fanotify`.
    - Unverified: whether `--check-rules` needs root; whether the status output is stable across versions; the Red Hat documentation, which was read only as search snippets.

**Secrets**

62. **KeePass database header inspector (KDBX).**
    - Missing: nothing recognises a KeePass database or reads its header. Terms: `kdbx`, `keepass`, `KdfParameters`, `argon2` (not found). The password manager (security-tools section 2) has its own format and does not read KeePass files.
    - Fits: a pure header reader in `iTerminal.Security`, beside the OpenPGP packet reader and tested in `iTerminal.Security.Test`, shown for `.kdbx` files in the F3 info strip or the properties dialog. The outer header is stored in plain form, so the reader needs no password. It shows the format version, the cipher, the compression flag and the key derivation function with its named parameters, and it stops there: it never asks for the master key, never decrypts the payload and never lists an entry. Test files are generated by the test itself, never a real database.
    - Seen in: the KDBX layout page on keepass.info, which describes a signature, a version field, a typed outer header, a SHA-256 and an HMAC-SHA-256 of the header, and an encrypted payload ([KDBX](https://keepass.info/help/kb/kdbx.html)). The page says the header hashes protect integrity, not secrecy. The KDBX 4.1 changes page says 4.1 came with KeePass 2.48 and points to a separate complete specification ([KDBX 4.1](https://keepass.info/help/kb/kdbx_4.1.html)).
    - Size: not estimated in the survey. Effort note: a pure parser with binary test vectors.
    - Not found: `kdbx`, `keepass`, `KdfParameters`, `argon2`.
    - Unverified: the header field numbers and byte layout, which were read from the summary of the layout page and must be checked against the full specification; the header format of the older KDBX versions (not read).

63. **SOPS encrypted-file marker (SOPS).**
    - Missing: nothing recognises a file encrypted with SOPS. Terms: `sops`, `getsops`, `ENC\[` (not found).
    - Fits: a read-only hint in the F3 info strip for YAML, JSON, ENV and INI files, from a pure detector in `iTerminal.Security`. It reports that the file is SOPS-encrypted and lists the key services named in its metadata (age, PGP and the cloud key services), and never shows a decrypted value. It never decrypts, never calls a key service and never uses a key. The detector needs the metadata block's key name first (see Unverified).
    - Seen in: the SOPS README on GitHub, which gives the MPL-2.0 licence, the file formats (YAML, JSON, ENV, INI and binary) and the key services (age, PGP, AWS KMS, GCP KMS and Azure Key Vault) ([SOPS README](https://raw.githubusercontent.com/getsops/sops/main/README.rst)). The release record shows version v3.13.3, published on 23 July 2026 ([release API](https://api.github.com/repos/getsops/sops/releases/latest)). The docs overview links to its usage pages and does not name the block ([SOPS docs](https://getsops.io/docs/)).
    - Size: not estimated in the survey. Effort note: a pure detector with tests on sample text.
    - Not found: `sops`, `getsops`, `ENC\[`.
    - Unverified: the name of the metadata block and its fields, which the pages read did not show; the `ENC[...]` value form, which comes from a search snippet only.

**Scanning**

64. **Known-exploited vulnerability flag (CISA KEV feed).**
    - Missing: no finding carries a signal for whether a vulnerability is known to be exploited. Terms: `known_exploited`, `KEV`, `cisa`, `cveID`, `dateAdded` (not found). The package check of security-tools section 3.6 has no such field, and item 14 is the image scan.
    - Fits: a data file in the data folder, read by a service in `iTerminal.Core/Services/` and matched to findings by CVE ID. A match shows the listing date and the due date as facts, never a severity. The file changes whenever the catalogue does, so it cannot use the pinned size and hash of the Whisper pack (`VerifiedDownload`). A fetch is therefore a decision for the maintainer (for example, the git blob hash that the repository's API gives, or a signed copy). Any fetch is opt-in and sends no local data, and the file is checked against the repository's JSON schema before it is used.
    - Seen in: the cisagov/kev-data repository, which states that the data is CC0 and mirrors the JSON and CSV files and a schema file, updated whenever the catalogue is ([kev-data](https://github.com/cisagov/kev-data)). The schema requires the top-level fields `catalogVersion`, `dateReleased`, `count` and `vulnerabilities`, and each entry's `cveID`, `vendorProject`, `product`, `vulnerabilityName`, `dateAdded`, `shortDescription`, `requiredAction` and `dueDate` ([schema](https://raw.githubusercontent.com/cisagov/kev-data/main/known_exploited_vulnerabilities_schema.json)). The latest commit on the repository is dated 28 November 2026 ([commits](https://api.github.com/repos/cisagov/kev-data/commits?per_page=1)).
    - Size: not estimated in the survey. Effort note: a data service and a download decision.
    - Not found: `known_exploited`, `KEV`, `cisa`, `cveID`, `dateAdded`.
    - Unverified: whether every field of the mirror matches the cisa.gov feed (not compared); the catalogue's entry count (search results disagreed, so no count is given).

**Signatures and provenance**

65. **Online transparency-log lookup (Rekor).**
    - Missing: nothing asks a public transparency log whether an artifact was logged. Terms: `rekor`, `index/retrieve`, `transparency log`, `log/entries` (not found). `PublisherSignatureService` reads a `.bundle` file offline and reports sigstore as found and not checked. Item 38 is the offline bundle check; this item is its online counterpart.
    - Fits: an opt-in lookup beside the publisher-signature result (`iTerminal.Core/Services/Checksums/PublisherSignatureService.cs`), run on a background task. Only the SHA-256 of the file is sent, after a y/n in the footer that names the request, as the VirusTotal lookup does (security-tools section 2). The lookup is two calls: a search by hash returns entry IDs, and a fetch by ID returns the entry. The result is a fact ("logged, with its index"), not a verdict on the file. Tests replace the network with a sandbox service.
    - Seen in: the Rekor OpenAPI file, which lists the search at `/api/v1/index/retrieve` (POST, with a hash field, returning an array of entry IDs) and the entry fetch at `/api/v1/log/entries/{entryUUID}` (GET) ([openapi](https://raw.githubusercontent.com/sigstore/rekor/main/openapi.yaml)). The README gives the Apache-2.0 licence and describes a transparency log for software supply chains ([Rekor](https://github.com/sigstore/rekor)). The release record shows version v1.6.5, published on 22 November 2026 ([release API](https://api.github.com/repos/sigstore/rekor/releases/latest)).
    - Size: not estimated in the survey. Effort note: two calls, a consent dialog and a sandbox replacement.
    - Not found: `rekor`, `index/retrieve`, `transparency log`, `log/entries`.
    - Unverified: the address of the public instance and its rate limits (not checked); the content of an entry (not read); what a hash query reveals to the log operator (not checked).

**Suggested order**

These are the new items only, ranked by value to iTerminal.

1. KeePass header inspector (62): a pure reader with no network use, and the file is common in a file manager.
2. SOPS marker (63): the same kind of pure detector, once the metadata block is verified.
3. fapolicyd status (61): one read-only Linux row beside item 56.
4. KEV flag (64): useful for triage, once the download decision is made.
5. Lynis audit (60): a read-only report with an opt-in network check, and a packaging decision first.
6. OpenSCAP evaluation (59): the largest runtime dependency, with a content pack to pin.
7. Rekor lookup (65): an outward call that needs the consent dialog before it is built.

**Already covered, or considered and not added**

- gitleaks and other secret scanners: the secret scanner is proposed in security-tools section 3.4, and the choice of scanner is the maintainer's, so no item is added and the tool was not researched here.
- Sigma-based log hunting (Hayabusa and Chainsaw): overlaps item 8, which covers the same rule format. Not researched in this survey.
- ML-KEM: belongs with item 3 (survey 1). Not researched in this survey.
- Package vulnerability check and image scan: security-tools section 3.6 and item 14. Item 64 adds a second signal to the same check.
- Offline Sigstore bundle check: item 38. Item 65 is the online counterpart.
- Benchmark-style report: security-tools section 3.6. Items 59 and 60 are candidate engines for it.
- Query-based inventory tools such as osquery: not researched in this survey.

### Survey 10: a read-only host query tool, CVSS v4.0 scoring, the EPSS score, an X.509 linter, OpenSSH certificates, APK signing blocks, DMARC aggregate reports and an infrastructure-as-code scanner

Surveyed on 2026-11-29 on the branch `docs/review-agents-refresh` at commit `eb72e733`. Topics: a query tool that exposes operating-system state as SQL tables (osquery), the CVSS v4.0 severity specification, the EPSS exploit-prediction estimate, an X.509 certificate linter (zlint), OpenSSH certificates, the APK signing block, DMARC aggregate reports (RFC 9990) and an infrastructure-as-code scanner (Checkov). The basis is official documentation (project repositories and their README files, release records read through the GitHub API, the osquery and FIRST pages, the Android source pages, the RFC Editor, the OpenBSD manual and the OpenSSH commit record), not run-time behaviour. "Not found" means a case-insensitive grep of `iConsole/`, `iTerminal.Application.Formats/`, `iTerminal.Core/` and `iTerminal.Security/` (`*.cs`) at that commit. The same sweep re-checked items 1, 3, 4, 5, 6, 9, 10, 16, 20, 21, 22, 25, 30, 38, 42, 49, 50, 62, 63, 64 and 65 against their terms and found no change of status, so no status line was added. The OpenSSH `PROTOCOL.certkeys` text could not be fetched, so item 70 says so.

**Inventory**

66. **Read-only host query (SQL over operating-system tables, osquery).**
    - Missing: nothing exposes running processes, listening sockets, accounts or loaded modules as tables that can be queried in one place. `SqliteViewerDialog` and `SqlQueryArray` query SQLite files, not the host. Terms: `osquery`, `osqueryi` (not found).
    - Fits: a read-only probe through `IExternalProcessRunner` that runs `osqueryi` with a fixed, `SELECT`-only query chosen from a list built into the app, with the rows shown in the grid of `SqliteViewerDialog`. The program comes from `SystemToolRuntimeDependency` through `SystemPackageInstallPlan`, as the other system tools do, once the package name for each manager is checked. A query on a table that needs a column (the `file` table, for example) must name that column, because without one the query walks every mounted file system.
    - Seen in: the osquery README on GitHub, which lists Linux, macOS and Windows and describes the operating system as a relational database queried with SQL ([osquery](https://github.com/osquery/osquery)). The SQL introduction on the stable documentation, which says that the statements are in practice `SELECT`, that `INSERT`, `UPDATE`, `DELETE` and `ALTER` are accepted but do nothing on the built-in tables, and that some tables need a column condition ([SQL introduction](https://osquery.readthedocs.io/en/stable/introduction/sql/)). The release record shows version 5.24.1, published 29 October 2026 ([release API](https://api.github.com/repos/osquery/osquery/releases/latest)). The licence entry on GitHub reads "Other"; the LICENSE file says contributions are licensed under Apache-2.0 or GPL-2.0-only ([licence API](https://api.github.com/repos/osquery/osquery/license)), so the licence that applies to a distributed binary is not settled here.
    - Size: not estimated in the survey. Effort note: a runtime tool and a fixed list of queries, after the licence reading above.
    - Not found: `osquery`, `osqueryi`.
    - Unverified: the package name for each package manager (not checked); whether table names and output are stable across releases (not checked); the documentation page names no version, so the stable page may describe an older release than 5.24.1.

**Scoring**

67. **CVSS v4.0 vector reader and base score.**
    - Missing: no CVSS vector is read and no score is computed, so a finding from a scanner (items 14 and 25) or a known-exploited entry (item 64) cannot show the metrics behind its severity. Terms: `cvss`, `CVSS:`, `base score`, `vector string`, `severity score` (none found).
    - Fits: a pure parser and scorer in `iConsole` (or `iTerminal.Security`, beside the rules for other findings), used by the SARIF and image-scan views when a result names a vector, and shown as the metric list with its score. The score is a severity indicator that the specification derives from the metrics. The base metrics are assigned by the publisher or an analyst, so the line must say whose values they are. Environmental values come from the user and are labelled as the user's.
    - Seen in: the FIRST CVSS v4.0 specification, document version 1.2, whose version history gives 1 November 2023 for version 1.0, 9 November 2023 for 1.1 and 18 June 2024 for 1.2 ([CVSS v4.0](https://www.first.org/cvss/v4-0/specification-document)). The page gives the vector prefix `CVSS:4.0/`, eleven base metrics in three impact groups, four metric groups (base, threat, environmental and supplemental), and says that qualitative ratings are optional.
    - Size: not estimated in the survey. Effort note: a pure function; the scoring tables must be read from the full specification before a build.
    - Not found: `cvss`, `CVSS:`, `base score`, `vector string`, `severity score`.
    - Unverified: the scoring formula and its lookup tables (the summary did not give them and the full text was not read); the reference vectors for tests (a calculator from NVD was seen in a search result and was not used).

68. **EPSS exploit-probability lookup.**
    - Missing: no finding carries an estimate of how likely a vulnerability is to be exploited, so the known-exploited flag (item 64) is the only exploitation signal proposed. Terms: `epss`, `exploit prediction`, `exploitability` (none found).
    - Fits: a data source beside item 64, read by a service in `iTerminal.Core/Services/`, matched by CVE ID and shown with its date as a fact ("estimated 30-day probability on this date"). Two routes exist, and the choice is the maintainer's: an opt-in request for the CVE IDs in a finding (only the IDs leave the machine), or a daily CSV that falls under the download decision of item 64, with no pinned size. The number is a model's estimate and never a verdict on the machine.
    - Seen in: the FIRST EPSS page, which says the model estimates the probability that a published CVE will be exploited in the wild within the next 30 days, gives scores from 0 to 1 with a percentile, says scores are published daily for every CVE, and names a CSV download, an API and a GitHub repository ([EPSS](https://www.first.org/epss/)). The page names no licence or terms of use. A search summary cites a critical note from the CMU SEI that the model's operational details are not open to the public, so the published figures are the only thing to rely on (search summary only, not fetched).
    - Size: not estimated in the survey. Effort note: a lookup or a data file, as item 64, plus one display line.
    - Not found: `epss`, `exploit prediction`, `exploitability`.
    - Unverified: the current model version and its date (the model page did not load, and a search summary gave version 4 with a March 2025 date); the API address and its rate limits (not read in full); the licence of the published data (not stated on the page).

**Certificates**

69. **X.509 certificate linter (zlint, RFC 5280 and Web PKI rules).**
    - Missing: the certificate view shows the fields of a certificate but reports no rule findings, and `CertificateReader` in `iConsole/Certificates/` checks no rule of the profile. Terms: `zlint`, `RFC 5280`, `Baseline Requirements`, `lint` (the only hit is the syntax highlighter in `iConsole/Helper/SyntaxHighlighter.cs`, which is not a check).
    - Fits: either a runtime tool (zlint is a Go program, installed through the GitHub release route of `OllamaRuntimeDependency` if GitHub records a digest for the asset, which was not checked), or a managed subset of its rules in `iConsole/Certificates` beside `CertificateReader`, each finding shown with its rule name and the standard it cites. A finding says that the certificate breaks a stated rule, not that it is unsafe or untrusted.
    - Seen in: the zlint README on GitHub, which gives the Apache-2.0 licence, describes an X.509 certificate linter focused on Web PKI, and names RFC 5280, the CA/Browser Forum Baseline Requirements (version 1.4.8), the EV guidelines and other standards. It also lints PEM certificate revocation lists and needs Go 1.16 or later ([zlint](https://github.com/zmap/zlint)). The release record shows version 3.7.3, published 1 November 2026 ([release API](https://api.github.com/repos/zmap/zlint/releases/latest)).
    - Size: not estimated in the survey. Effort note: a runtime tool is the smaller start; a managed rule set is a rule-by-rule effort.
    - Not found: `zlint`, `RFC 5280`, `Baseline Requirements`, `lint`.
    - Unverified: whether GitHub records a digest for zlint's release assets (not checked); the number of rules and their names (not read).

70. **OpenSSH certificate reader (user and host certificates, `-cert.pub`).**
    - Missing: nothing reads an OpenSSH certificate. `TrustedHostStore` records SSH host keys by their hash, and a certificate's key type (the `-cert-v01@openssh.com` forms) matches nothing. Terms: `cert-authority`, `principals`, `ssh-ed25519-cert`, `ssh-rsa-cert`, `-cert.pub` (none found); `valid before` matches only the X.509 status text in `CertificateFormatter`.
    - Fits: a pure parser in `iTerminal.Security`, beside `OpenPgpSignatureReader`, for a `-cert.pub` file or the certificate in a key line. The F3 view or the info strip shows the key ID, the principals, the validity window and the critical options and extensions as facts. A certificate that is valid by its own dates is not thereby trusted: trust comes from the CA key the user has chosen, which is the rule that publisher signatures already follow. It sits beside the SSH key inspector in security-tools section 3.4.
    - Seen in: the `ssh-keygen` manual on the OpenBSD site, which describes the `-V` validity syntax (absolute times, relative times, `always` and `forever`, and seconds since the epoch written as a hex number), the `critical:` and `extension:` forms, and the named options such as `force-command` and `source-address` and the named extensions such as `permit-pty` ([ssh-keygen](https://man.openbsd.org/ssh-keygen)). The protocol document `PROTOCOL.certkeys` in the OpenSSH repository, whose last commit to it is dated 7 May 2025 ([commit record](https://api.github.com/repos/openssh/openssh-portable/commits?path=PROTOCOL.certkeys&per_page=1)). Its text could not be fetched; the field list was taken from search snippets of older mirror copies only.
    - Size: not estimated in the survey. Effort note: a binary parser with test vectors kept as text in the test project, not made at test time.
    - Not found: `cert-authority`, `principals`, `ssh-ed25519-cert`, `ssh-rsa-cert`, `-cert.pub`.
    - Unverified: the field order and the binary encoding of a certificate (the protocol text was not read in full, so the search-snippet field list stands only as a lead); whether the format changed after the 2025 commit (not checked).

**Packages**

71. **APK signing-scheme reader (the v2, v3 and v4 blocks).**
    - Missing: no reader for the APK signing block. APK files are handled as ZIP archives (`ArchiveDriveService` and `ArchiveExtractionService`), so the signing scheme of a package is never shown. Terms: `APK Sig Block`, `0x7109871a`, `SigningBlock`, `AndroidManifest`, `classes.dex` (none found). The word `apk` also matches the Alpine package manager name in `SystemPackageInstallPlan`, which is not a reader.
    - Fits: a pure reader in `iTerminal.Application.Formats/Services`, beside the ZIP handling: it finds the signing block before the central directory by its 16-byte magic, lists the block IDs, and reports which schemes are present as facts (for example "v2 block present, no v3 block"). A v4 signature is in a separate `.idsig` file beside the package, so the reader also looks there. Checking the digests is a separate step, and the verdict says "present", not "valid".
    - Seen in: the Android APK signature scheme v2 page on source.android.com, which places the signing block directly before the ZIP central directory, names the 16-byte magic "APK Sig Block 42", gives the v2 block ID 0x7109871a, and says that APKs need a v1 (JAR) signature to install on Android 6.0 and older ([APK v2](https://source.android.com/docs/security/features/apksigning/v2)). The v3 page, which gives the v3 block ID and describes v4 as a separate `.idsig` file, was seen in a search snippet only ([APK v3](https://source.android.com/docs/security/apksigning/v3)).
    - Size: not estimated in the survey. Effort note: a pure reader beside the ZIP code; no network use.
    - Not found: `APK Sig Block`, `0x7109871a`, `SigningBlock`, `AndroidManifest`, `classes.dex`.
    - Unverified: the v3 and v4 block layouts (search snippet only); the layout of the ID-value pairs inside the block (not read); how a v1-only package is recognised (not checked).

72. **DMARC aggregate report reader (RFC 9990).**
    - Missing: nothing reads a DMARC aggregate report, the XML file that a receiving mail server sends to a domain owner. The receiver's `Authentication-Results` line (item 13) is the only DMARC text the app reads. Terms: `dmarc` (the only hit is a comment in `AuthenticationResultsReader`), `aggregate report`, `feedback report`, `policy_published`, `report_metadata`, `rfc 9990`, `rfc 7489` (none found).
    - Fits: a pure XML reader in `iTerminal.Application.Formats/Services`, beside `AuthenticationResultsReader`, shown in the F3 text view for an XML file whose root is `feedback` in the DMARC namespace. It lists each record's source address, message count, disposition and the DKIM and SPF results, as the report's own figures. A report is what the receiver says it saw, so the verdict follows the rule of item 13.
    - Seen in: RFC 9990, "Domain-based Message Authentication, Reporting, and Conformance (DMARC) Aggregate Reporting", published May 2026 as a Standards Track document, which obsoletes RFC 7489. It defines an XML report whose root is `feedback`, with the sections `report_metadata`, `policy_published` and one or more `record` entries, an XML schema in Appendix A and a sample report in Appendix B ([RFC 9990](https://www.rfc-editor.org/rfc/rfc9990.html)).
    - Size: not estimated in the survey. Effort note: a pure XML parser, and the schema makes test files easy to write.
    - Not found: `dmarc` (comment only), `aggregate report`, `feedback report`, `policy_published`, `report_metadata`, `rfc 9990`, `rfc 7489`.
    - Unverified: how the reports are packed in mail attachments (compressed or not; not read); the element names below the top-level sections (read from the page summary, not from the schema).

**Scanning**

73. **Infrastructure-as-code misconfiguration scan (Checkov, on demand).**
    - Missing: nothing checks Terraform, CloudFormation, Kubernetes, Dockerfile or CI workflow files for misconfiguration. Terms: `checkov`, `bridgecrew`, `prisma`, `IaC`, `infrastructure as code`, `tfsec`, `kics` (none found). `terraform` and `dockerfile` match only the syntax highlighter.
    - Fits: an external program through `IExternalProcessRunner` with a fixed argument list, run on a background task over a folder the user picks, with the findings in a list and, if Checkov's output allows it, the SARIF reader of item 25. Checkov is a Python package, and the installation rule in `runtime-dependencies.md` names only system package managers (winget, Homebrew, apt-get, dnf, zypper, pacman and apk), so a pip route is a new install plan for the maintainer to decide. Its README says that a call to the Prisma Cloud API adds links to remediation guides, and that `--skip-download` turns the call off. That call must be off by default and named in the dialog (security-tools section 5, rule 8).
    - Seen in: the Checkov README on GitHub, which gives the Apache-2.0 licence and lists the formats it scans (Terraform and its plan and JSON forms, OpenTofu, CloudFormation, SAM, Kubernetes, Helm, Kustomize, Dockerfile, Serverless, Ansible, Bicep, OpenAPI, ARM and CI workflow files), the install routes (pip, Homebrew and Docker) and the Python range 3.10 to 3.13 ([Checkov](https://github.com/bridgecrewio/checkov)). The release record shows version 3.4.11, published 25 November 2026 ([release API](https://api.github.com/repos/bridgecrewio/checkov/releases/latest)).
    - Size: not estimated in the survey. Effort note: a runtime tool with a new install route and a network switch.
    - Not found: `checkov`, `bridgecrew`, `prisma`, `IaC`, `infrastructure as code`, `tfsec`, `kics`.
    - Unverified: Checkov's output formats (the README summary did not name SARIF or JSON); the Homebrew formula name (not checked); whether a run with `--skip-download` makes any other network call (not checked).

**Suggested order**

These are the new items only, ranked by value to iTerminal.

1. APK signing-scheme reader (71): a pure reader beside the ZIP code, for a file type the panels already open.
2. CVSS v4.0 vector and score (67): a pure function that gives the findings of items 14, 25 and 64 their metrics.
3. OpenSSH certificate reader (70): a pure parser beside the SSH key inspector of security-tools 3.4, once the protocol text is read.
4. DMARC aggregate report reader (72): a pure XML parser beside the Authentication-Results reader.
5. zlint certificate lint (69): a runtime tool is the smaller start, and the rule set is the larger effort.
6. EPSS lookup (68): waits on the download decision in item 64.
7. osquery read-only query (66): a runtime tool, once the licence reading and the package names are checked.
8. Checkov scan (73): needs an install route beyond the listed managers, and a default-off network switch.

**Already covered, or considered and not added**

- Secret scanners such as gitleaks: security-tools 3.4 (the scanner choice is the maintainer's).
- Trivy and the container image scan: item 14. Checkov scans files, not images, so it is not a duplicate of item 14.
- SARIF output: item 25. Checkov and zlint are sources of SARIF-shaped results, and item 25 is the shared reader.
- Known-exploited flag: item 64. EPSS (item 68) is a second signal for the same CVE IDs.
- Sigstore and Rekor: items 38 and 65.
- Authentication-Results and DMARC: item 13 reads the receiver's recorded result; item 72 reads the report the receiver sends, a different file.
- Package vulnerability check (OSV): security-tools 3.6.
- Lynis and OpenSCAP: items 60 and 59.
- Hayabusa and Chainsaw (Sigma-based log hunting): item 8 covers the rule format. Not researched in this survey.
- ML-KEM and SLH-DSA: item 3 is the place for the post-quantum signature work. Not researched in this survey.
- A PKCS#10 certificate request reader: the grep found no request term in the code (`certificate request`, `CERTIFICATE REQUEST`, `PKCS#10`). Not researched in this survey; a candidate for a later one.
- Hadolint (a Dockerfile linter): Checkov (item 73) covers Dockerfiles. Not researched in this survey.
- OpenSSF Scorecard for the git drive: not researched in this survey; it reads repository metadata over the network, which needs its own consent decision.
- The age file header: security-tools 3.4 lists age interop. A header reader is not researched in this survey.
- DMARC RFC 7489: superseded by RFC 9990, so RFC 9990 is the source of item 72.

Totals after this survey: 73 items. Partly: 16. Built: 2 (items 20 and 22). Missing: 55, of which items 66 to 73 are the new ones.

### Survey 11: a post-quantum key encapsulation for file recipients, the age header, PKCS #10 requests, the Linux trust store, mail transport policy, DANE records, password rules, paste guarding and CVE JSON 5 records

Surveyed on 2026-12-02 on branch `docs/architecture-review-whole-repository` at commit `4af5bc13` (the same commit as `main`). Topics: ML-KEM (FIPS 203) and its .NET class, the age file header, the PKCS #10 certification request, the p11-kit trust listing, MTA-STS and SMTP TLS reporting, the DANE TLSA record, the password rules of NIST SP 800-63B-4, bracketed paste in xterm and the CVE JSON 5 record format. The basis is official documentation (the NIST publication page, the Microsoft Learn reference, the C2SP specification, the IETF RFC Editor pages, the p11-kit manual, the xterm control sequences document and the CVE schema release record), not run-time behaviour. "Not found" means a case-insensitive grep of `iConsole/`, `iTerminal.Application.Formats/`, `iTerminal.Core/` and `iTerminal.Security/` (`*.cs`) at that commit, and a hit that is only a different word (such as `IsCrypted`) is not counted.

**Encryption**

74. **ML-KEM key encapsulation for file recipients (FIPS 203).**
    - Missing: `.enc` files are passphrase-only, so there is no way to wrap a file key for a recipient's public key. Terms: `mlkem`, `ml-kem`, `kyber`, `encapsulat` (not found).
    - Fits: a recipient mode in `FileEncryptionService`, with the decapsulation key kept in the password manager (`PasswordManager`) and never in `Settings`, a URL or a log line. The .NET 11 `MLKem` class is the platform API, and its `IsSupported` depends on the platform, so a fallback or a hybrid is the maintainer's choice. The format needs a version change and the same bounds as item 2.
    - Seen in: NIST FIPS 203, final, dated 13 August 2024, which specifies ML-KEM-512, ML-KEM-768 and ML-KEM-1024 for key generation, encapsulation and decapsulation, and nothing else ([FIPS 203](https://csrc.nist.gov/pubs/fips/203/final)). The Microsoft Learn `MLKem` class reference, updated 1 July 2026, which says the algorithm is specified by FIPS-203, has derived classes for the CNG and OpenSSL libraries, and says that `IsSupported` reports platform support ([MLKem](https://learn.microsoft.com/dotnet/api/system.security.cryptography.mlkem)). The age specification in item 75 names a hybrid recipient type that uses ML-KEM-768 with X25519.
    - Size: not estimated in the survey. Effort note: a new recipient mode and key storage, after the format decision.
    - Not found: `mlkem`, `ml-kem`, `kyber`, `encapsulat`.
    - Unverified: the correction that the FIPS 203 page says a planning note of 17 November 2025 flags for a later revision (the note's text was not read); whether `IsSupported` is true on each platform the app targets (not run). Item 3 covers the signature algorithm, ML-DSA, and is a different primitive.

75. **age file header reader.**
    - Missing: nothing reads the text header of an `.age` file, so its recipient types are not shown. Terms: `age-encryption`, `X25519`, `scrypt` (not found; the one `X25519` hit is a name in the OpenPGP reader, `OpenPgpSignatureReader.cs`, for a public-key algorithm).
    - Fits: a pure parser in `iConsole` for the version line, the recipient stanzas and the closing MAC line, with an F3 view for `.age` files. The parser lists the type of each stanza and does not decrypt. A stanza of a type it does not know is listed as unknown, because the specification says clients ignore those. Decryption stays with an external `age` program under the runtime-dependency pattern in security-tools 3.4.
    - Seen in: the C2SP age specification, which describes a text header that begins with a version line, has one or more recipient stanzas that start with an arrow, and ends with a MAC line, followed by the binary payload ([C2SP age](https://github.com/C2SP/C2SP/blob/main/age.md)). The same page names five native recipient types (X25519, scrypt, p256tag, MLKEM768-X25519 and mlkem768p256tag) and says that a client ignores a stanza it does not recognise. The page shows no date or revision number.
    - Size: not estimated in the survey. Effort note: a pure parser, with test files made by the reference tool.
    - Not found: `age-encryption`, `X25519` (only in the OpenPGP reader), `scrypt`.
    - Unverified: the exact stanza encoding and payload layout, which were taken from a summary of the page and not from its grammar; the specification's revision date.

**Certificates**

76. **PKCS #10 certification request reader.**
    - Missing: a certificate request file (PEM or DER) is not read, because the certificate reader covers certificates only. Terms: `certificate request`, `CERTIFICATE REQUEST`, `PKCS#10`, `CertificationRequest`, `csr` (not found).
    - Fits: a pure parser beside `CertificateReader` in `iTerminal.Application.Formats/Certificates/`, with a view in the F3 certificate dialog. It lists the subject, the public key type and size, and the attributes, and it checks the request's own signature as a fact about the file. Security-tools 3.4 proposes generating requests, which is a different job. The parser needs a small DER reader, which the ASN.1 item in security-tools 3.5 would supply.
    - Seen in: RFC 2986, PKCS #10 version 1.7, Informational, November 2000, updated by RFC 5967, which says a request has three parts: the request information (the subject, the public key and optional attributes), the signature algorithm and the signature ([RFC 2986](https://www.rfc-editor.org/rfc/rfc2986)). RFC 9908, a Standards Track document of January 2026, clarifies the CSR attributes of the EST protocol, and does not update or obsolete RFC 2986 ([RFC 9908](https://www.rfc-editor.org/rfc/rfc9908.html)).
    - Size: not estimated in the survey. Effort note: a pure parser once a DER reader exists.
    - Not found: `certificate request`, `CERTIFICATE REQUEST`, `PKCS#10`, `CertificationRequest`, `csr`.
    - Unverified: the content of RFC 5967 (not read). A search for RFC 9909 returned nothing, so no item cites it.

77. **Linux system trust store listing (p11-kit).**
    - Missing: item 58 lists the Windows root store only, and nothing lists the anchors or the blocklist of the Linux trust policy. Terms: `p11-kit`, `ca-anchors`, `ca-certificates`, `/etc/ssl/certs` (not found).
    - Fits: a read-only listing in `iTerminal.Core/Services/Certificates/`, run as `trust list` with a fixed filter through `IExternalProcessRunner` on a background task, and shown beside item 58's listing. The program comes from the system's package, and "not installed" is shown as a fact. The item does not propose `trust anchor` or `trust extract`, because they change the system's trust store or write files, and would need root and a y/n in the footer.
    - Seen in: the p11-kit `trust` manual, which lists the subcommands `list`, `extract`, `anchor`, `extract-compat`, `dump` and `check-format`, and the filters `ca-anchors`, `trust-policy`, `blocklist`, `certificates` and PKCS #11 URIs. It says `list` defaults to `trust-policy` and `extract` to `ca-anchors`, and that `extract` will not overwrite a destination without `--overwrite` ([trust](https://p11-glue.github.io/p11-glue/p11-kit/manual/trust.html)). A search summary of the Arch Linux copy of the page says that `anchor` may need root to change the system store ([trust, Arch Linux](https://man.archlinux.org/man/trust.1.en)).
    - Size: not estimated in the survey. Effort note: a read-only process call with a fixed argument list.
    - Not found: `p11-kit`, `ca-anchors`, `ca-certificates`, `/etc/ssl/certs`.
    - Unverified: the p11-kit version (the manual page gives none); the distribution paths of the bundles, which the page says differ by distribution.

**Mail and DNS**

78. **MTA-STS policy and SMTP TLS reporting record check.**
    - Missing: the email-domain audit in security-tools 3.3 reads SPF, DMARC and DKIM, and nothing reads the `_mta-sts` or `_smtp._tls` TXT records or the policy file. Terms: `mta-sts`, `tls-rpt`, `tlsrpt`, `STSv1`, `_smtp` (not found). The DNS tool in `iTerminal.Core/Services/NetworkTools/` has no TXT query (`TXT` not found there).
    - Fits: the DNS tool gains a TXT query, and a service in `iTerminal.Core/Services/NetworkTools/` reads the two records and fetches the policy over HTTPS on a background task. Both are network calls, so the check runs only when the user names the domain, and the dialog says that only the domain name is sent. The verdict gives the policy's mode and says that it is the domain's own statement.
    - Seen in: RFC 8461, MTA-STS, Standards Track, September 2018: a `_mta-sts` TXT record begins with `v=STSv1` and carries an `id`, and the policy is served at the well-known HTTPS path of `mta-sts.<domain>`. The policy fields are the version, the mode (`enforce`, `testing` or `none`), the allowed MX hosts and `max_age` ([RFC 8461](https://www.rfc-editor.org/rfc/rfc8461.html)). RFC 8460, SMTP TLS Reporting, Standards Track, September 2018: a `_smtp._tls` TXT record begins with `v=TLSRPTv1` and names the report destinations in `rua`, and the reports are JSON ([RFC 8460](https://www.rfc-editor.org/rfc/rfc8460.html)).
    - Size: not estimated in the survey. Effort note: a TXT query and one HTTPS fetch, after the DNS tool gains TXT.
    - Not found: `mta-sts`, `tls-rpt`, `tlsrpt`, `STSv1`, `_smtp`, `TXT`.
    - Unverified: the meaning of `max_age` and the `id` change rule, which were summarised and not read in full.

79. **DANE TLSA record reader.**
    - Missing: nothing queries or decodes a TLSA record, and the DNS tool reads A and PTR only (security-tools 3.3). Terms: `TLSA`, `DANE` (not found).
    - Fits: a pure decoder in `iConsole` for the four TLSA fields, fed by a DNS query through the DNS tool, and a comparison with the certificate that the TLS endpoint inspector (security-tools 3.3) reads. A TLSA answer is shown only with its DNSSEC status, which item 37 would supply, because DANE depends on DNSSEC.
    - Seen in: RFC 6698, DANE TLSA, Standards Track, August 2012, which defines the TLSA record and says DANE relies on DNSSEC. Its four fields are the certificate usage (0 to 3), the selector (0 or 1), the matching type (0, 1 or 2) and the certificate association data ([RFC 6698](https://www.rfc-editor.org/rfc/rfc6698.html)). A search result says RFC 7671 updates it with operational guidance ([RFC 7671](https://rfc-editor.org/rfc/rfc7671.html)), which was not fetched.
    - Size: not estimated in the survey. Effort note: a decoder and a DNS query, and the DNSSEC status must come first.
    - Not found: `TLSA`, `DANE`, `DNSSEC` (item 37 is a proposal, not code).
    - Unverified: the RFC 7671 update (search result only); the current values of the usage and selector fields, because the IANA registry was not read.

**Passwords and input**

80. **Password rules check against NIST SP 800-63B-4.**
    - Partly: `StrengthMeter.Rate` (`iConsole/Controls/StrengthMeter.cs`) rates a password from its length and its character classes, with a short built-in list of common words, and `PasswordManagerDialog` shows the rating beside the password fields. The rating never blocks a password.
    - Missing: no check against a blocklist of compromised or common values that blocks a password, no minimum of 15 characters for a single-factor secret, and no rule that keeps paste allowed. The rating adds points for mixed character classes, and NIST says a verifier must not require composition rules, so the rating should not be read as NIST guidance. Terms: `zxcvbn`, `blocklist`, `pwned`, `breach` (none in code, except a block list of Azure storage, which is unrelated).
    - Fits: a pure rule function in `iConsole` beside `StrengthMeter`, with its result shown in `PasswordManagerDialog`. A blocklist file in the data folder is the maintainer's choice, and the entries are never sent to a service. Paste stays allowed (item 81).
    - Seen in: NIST SP 800-63B-4, section 3.1.1 on passwords: a single-factor password of 15 characters at least, 8 when it is one factor of a multi-factor sign-in, a maximum of at least 64 characters, a blocklist that verifiers SHALL check, no composition rules, and paste allowed ([NIST SP 800-63B-4](https://pages.nist.gov/800-63-4/sp800-63b/authenticators)). A search summary dates the final revision July 2025 ([NIST SP 800-63B-4](https://csrc.nist.gov/pubs/sp/800/63/B/4/final)), which the CSRC page did not confirm.
    - Size: not estimated in the survey. Effort note: a pure function beside an existing rating.
    - Not found: `zxcvbn`, `blocklist` (the only hit is the Azure block list), `pwned`, `breach`.
    - Unverified: the July 2025 date (search summary); the current size of the common-words list.

81. **Paste guard for text that reaches a shell.**
    - Partly: `TextBox.InsertText` turns line breaks into spaces and keeps only the characters it allows (`iConsole/Controls/TextBox.cs`, near line 413). `TextEditorControl` keeps line feeds and tabs and drops other control characters (`iConsole/Controls/Editors/TextEditorControl.cs`, line 95). Several dialogs collapse a paste to one line with `PasteHelper.SingleLine` (`iTerminal.Core/Helper/PasteHelper.cs`).
    - Missing: text that the app writes to a shell, or a paste that the child shell receives while the terminal is lent (Ctrl+O), is not checked for line breaks or control characters, and no code turns on bracketed paste mode. Terms: `bracketed`, `2004`, `paste guard` (not found in the code as a paste mode; the `bracketed` hits are comments and a label).
    - Fits: a pure guard beside `ClipboardKeys.NormalizeLineBreaks` in `iConsole/Helper/`, used on the app's own sends to a shell, after the send path is confirmed. A multi-line paste asks first with a y/n in the footer, as the other confirmations do. For a shell the app does not write to, the host terminal decides, and the item says so.
    - Seen in: the xterm control sequences document, which defines bracketed paste mode (private mode 2004): `CSI ? 2004 h` turns it on, `CSI ? 2004 l` turns it off, and pasted text is wrapped in `ESC [ 200 ~` and `ESC [ 201 ~` ([ctlseqs](https://invisible-island.net/xterm/ctlseqs/ctlseqs.html)). The page was updated for XTerm Patch 413, dated 1 December 2026 on the page.
    - Size: not estimated in the survey. Effort note: a pure guard and a footer confirmation.
    - Not found: `bracketed`, `2004`, `paste guard`.
    - Unverified: whether a terminal removes control characters inside a paste, because the xterm page does not say so; the year bracketed paste first appeared, which search results gave as 2002 and 2005.

**Vulnerability records**

82. **CVE JSON 5 record reader.**
    - Missing: nothing reads a CVE record file, so a CVE ID in a finding (items 64 and 68) has no local description. Terms: `cve-` with a number, `CveRecord`, `cvelist`, `cve record` (not found).
    - Fits: a pure JSON reader in `iConsole` for the CVE JSON 5 fields (the description, the affected products and the metrics), shown in the F3 viewer for `CVE-*.json` files, and a lookup of a downloaded data pack by ID, under the runtime-dependency pattern. The text is the publisher's statement and is shown as such.
    - Seen in: the cve-schema repository, which holds the CVE JSON 5 record format as a JSON Schema and says its main branch is the production version used by CVE Services ([cve-schema](https://github.com/CVEProject/cve-schema)). Its latest release is v5.2.0, published 29 October 2025 on the release record, which names no licence ([release record](https://api.github.com/repos/CVEProject/cve-schema/releases/latest)).
    - Size: not estimated in the survey. Effort note: a pure reader and a data pack.
    - Not found: `cve-` with a number, `CveRecord`, `cvelist`, `cve record`.
    - Unverified: the licence of the schema (none on the release record); a conflict between the release record (5.2.0) and a search summary of the CVE Services page, which gives 5.1.1 as current ([CVE Services](https://cve.org/allresources/CveServices)). The release record is taken as the later source.

### Suggested order (survey 11)

These are the new items only, ranked by value to iTerminal.

1. Paste guard for text that reaches a shell (81): a small pure guard, and it closes a gap that is already partly built.
2. CVE JSON 5 record reader (82): a pure reader that gives the CVE IDs of items 64 and 68 a local description.
3. Password rules check (80): a pure function beside the existing rating.
4. MTA-STS and SMTP TLS reporting check (78): a DNS TXT query and one opt-in HTTPS fetch.
5. Linux trust store listing (77): read-only, and the pair of item 58.
6. age header reader (75): a pure parser for files that age users already hold.
7. PKCS #10 request reader (76): a pure parser, once a DER reader exists.
8. DANE TLSA reader (79): wait for the DNSSEC status of item 37.
9. ML-KEM recipient mode (74): the largest decision, because it changes the file format and key storage.

### Already covered, or considered and not added (survey 11)

- ML-DSA signatures: item 3. ML-KEM was deferred from surveys 1 and 8 to 10, and is item 74 here.
- Generating certificate requests and key pairs: security-tools 3.4. Item 76 is the reader only.
- Age interop: security-tools 3.4. Item 75 is the header reader.
- Windows root certificate store: item 58. Item 77 is the Linux side.
- DNS and e-mail authentication records (SPF, DKIM, DMARC): security-tools 3.3 and item 13. Item 78 adds the transport-policy records, which are not in the prior record.
- DNSSEC authenticated-data flag: item 37. Item 79 depends on it.
- Password generation and strength: security-tools 3.4. Item 80 is the rules check, a different job.
- Breached-password check: security-tools 3.4 (k-anonymity). Item 80 is a local rule, not a lookup.
- Terminal escape neutralisation: item 47. Item 81 is about pasted text, which item 47 does not cover.
- Mark of the Web on Linux and macOS: present (survey 6, `FileOriginService`).
- LUKS and FileVault status: survey 5, not added.
- Known-exploited flag and EPSS: items 64 and 68. Item 82 is the record reader for the same IDs.
- SARIF: item 25.
- Not researched in this survey, and left for a later one: PII detection with the Luhn and IBAN checks, Hayabusa and Chainsaw (item 8 covers the rule format), and OpenSSF Scorecard (item 65 notes its network consent).

### Status after the pull of 2026-12-02

- Item 11 (PDF signature inspector): still Partly. The reader is now `iTerminal.Application.Formats/Pdf/PdfSignatureReader.cs` (the earlier path `iConsole/Pdf/` no longer exists), and its `NoCheck` setting is at line 298 of that file.
- Item 18 (certificate revocation): still Partly. The certificate reader is now `iTerminal.Application.Formats/Certificates/CertificateReader.cs` (the earlier path `iConsole/Certificates/CertificateReader.cs` no longer exists). `X509RevocationMode` is still not used in `iConsole/` or `iTerminal.Core/`.
- Item 30 (constant-time comparison): still Partly, but its "Not found" line is out of date. `CryptographicOperations.FixedTimeEquals` is now used once, for the file-share token check in `iTerminal.Core/Services/Sharing/FileShareRequestHandler.cs` (line 143). The helper beside a TOTP check is still missing.
- Item 4 (CycloneDX): the term matches three files in `iTerminal.Core/` (the SBOM writer and its model), and no reader was found, so the status is unchanged.
- Items 14, 21, 3, 8 and 24 were re-checked by a term search and still match: `trivy` and `grype` (not found), `landlock`, `no_new_privs` and `prctl` (not found), `MLDsa` (not found), `sigma` (not found), `FS_IOC` and `fs-verity` (not found).

Totals after this survey: 82 items. Partly: 18 (16 from survey 10, plus items 80 and 81). Built: 2 (items 20 and 22). Missing: 62, of which items 74 to 79 and 82 are new.

### Survey 12: Linux file capabilities, the CSAF advisory format, the OpenSSF Scorecard report and the Microsoft Defender exclusion list

Surveyed on 2026-12-07 on a detached checkout of `main` at commit `839b5bf3` (the worktree `iTerminal-research-main`). Topics: file capabilities on Linux, the CSAF advisory format (version 2.1), the OpenSSF Scorecard report and the Microsoft Defender exclusion list. Items 74 and 75 of the earlier surveys already cover the PKCS #10 request and the age header, so they are not repeated here. The basis is official documentation (the RFC text, the C2SP age page, the Linux man-pages page, the OASIS CSAF document, the Scorecard repository and release page, and the Microsoft Learn exclusions page), not run-time behaviour. "Not found" means a case-insensitive grep of `iConsole/`, `iTerminal.Core/`, `iTerminal.Application.Formats/` and `iTerminal.Security/` (`*.cs`) at commit `839b5bf3`. The two format and security folders were added to the scope because the readers moved there in commit `84415ff3` (survey 5).

**Linux**

83. **Linux file capabilities status (`security.capability`), read-only.**
    - Missing: nothing reads the file capability sets of an executable, so a file that carries capabilities looks like any other file in Properties.
    - Fits: a row in `PropertiesDialog` (Ctrl+F12, as item 24 proposes), read with `getxattr` on the name `security.capability` through the libc import that `StreamAttributeService` already uses (`iTerminal.Core/Services/Streams/StreamAttributeService.cs`, the imports near lines 271 and 280), on a background task. The row states the permitted and inheritable sets and the effective bit as facts, or "none". Decoding the stored value needs the kernel's layout, which this survey did not read, so the decoder waits for that check. Writing the attribute is out of scope; the man page says it needs CAP_SETFCAP.
    - Seen in: capabilities(7), the Linux manual page in man-pages 6.19, whose footer is dated 8 February 2026. It says that file capabilities arrived in Linux 2.6.24, that a file's capability sets live in the extended attribute `security.capability`, that the effective bit is a single flag, and that writing the attribute needs CAP_SETFCAP ([capabilities(7)](https://www.man7.org/linux/man-pages/man7/capabilities.7.html)).
    - Size: not estimated in the survey. Effort note: a read-only Linux row through a libc call the app already makes.
    - Not found: `getcap`, `setcap`, `security.capability`, `CAP_SETFCAP`, `libcap`, `cap_get_file`, `file capabilit`, in `iConsole/`, `iTerminal.Application.Formats/`, `iTerminal.Core/` and `iTerminal.Security/`. Hits that are not this feature: `GetCapabilitiesAsync` and `SigningCapabilities` belong to the signing services, and `getxattr` is the stream service's import, the route this item would reuse.
    - Unverified: whether a process without root can read `security.capability` on common file systems; the layout of the stored value; the licence of the man page.

**Advisories**

84. **CSAF advisory reader (JSON, CSAF format).**
    - Missing: nothing reads a CSAF document, so a vendor advisory cannot be shown with its products and their status.
    - Fits: a JSON reader in `iTerminal.Application.Formats`, beside the SARIF reader (item 25) and the OpenVEX reader (item 26). It shows the publisher and the tracking status of the document, and for each vulnerability its CVE identifier and the product statuses with the product names. The output names the publisher as the source of each statement and never states iTerminal's own finding (security-tools section 5, rule 9). A first step would read only the VEX profile of one file.
    - Seen in: the OASIS Common Security Advisory Framework Version 2.1, Committee Specification 01, dated 9 November 2026. The fetched page says that it supersedes CSAF 2.0, and it lists the document properties, the product tree, the vulnerabilities, nine profiles (VEX among them) and the test rules. It carries a copyright line for OASIS Open 2026 under the non-assertion mode, which allows copying without change and forbids modification ([CSAF 2.1](https://docs.oasis-open.org/csaf/csaf/v2.1/csaf-v2.1.html)). CSAF 2.0 is an OASIS Standard, dated 18 November 2022, according to a search result ([OASIS news](https://www.oasis-open.org/?p=9299)).
    - Size: not estimated in the survey. Effort note: a large format, so the first step is the VEX profile of a single file.
    - Not found: `csaf`, `ProductTree`, `\bvex\b`, `cvrf`, `\bcve\b`. None matched in the four folders.
    - Unverified: the stage of the document. A search summary gave Committee Specification Draft 02, dated 25 February 2026, which conflicts with the fetched page; the OASIS CSAF technical committee page should be checked before a reader is built. The date of CSAF 2.0 comes from a search result only.

**Supply chain**

85. **OpenSSF Scorecard report reader.**
    - Missing: nothing reads a Scorecard report or runs Scorecard, so a repository's published practice checks (such as branch protection) cannot be seen from the app.
    - Fits: first, an offline reader of a saved `scorecard` JSON report in `iTerminal.Application.Formats`, which needs no network. Second, and only after a consent decision, an opt-in run through `IExternalProcessRunner` with a fixed argument list, started from the git client for the repository's remote. A release binary would follow the GitHub-release pattern in runtime-dependencies.md, checked against the digest GitHub records. A GitHub token comes from the vault, never from a URL or a command line, and the dialog states before the run that the repository name and the token go to GitHub. A score describes the project's practices, shown as a fact about the project and never as a verdict that its code is safe.
    - Seen in: the Scorecard repository README, Apache-2.0, which describes checks that score a project from 0 to 10, says that scans of GitHub projects need a token to avoid rate limits, lists Docker, a release binary with SLSA provenance, Nix, the AUR and Homebrew as install routes, and gives text and JSON output ([ossf/scorecard](https://github.com/ossf/scorecard)). The latest release is v5.7.0, marked Latest, published 19 November ([release page](https://github.com/ossf/scorecard/releases/latest)).
    - Size: not estimated in the survey. Effort note: the offline reader is a pure parser; the live run waits on a consent decision and a token in the vault.
    - Not found: `scorecard`, `ossf`, `openssf`, `branch protection`, `signed-releases`, `token-permissions`. None in `iConsole/`, `iTerminal.Application.Formats/`, `iTerminal.Core/` or `iTerminal.Security/`.
    - Unverified: the year of v5.7.0 (the page shows no year); whether a CLI run calls the hosted REST API that the README describes for pre-calculated scores (not checked); how the SLSA provenance of a release is verified (not checked).

**Windows**

86. **Microsoft Defender exclusion status, read-only.**
    - Missing: nothing reads the exclusion list of Microsoft Defender Antivirus or asks whether one path is excluded, so a folder that Defender skips looks like any other folder.
    - Fits: a read-only service in `iTerminal.Core/Services/Defender/`, beside `DefenderScanService`, which already finds `MpCmdRun.exe` through `LocateMpCmdRun`. `MpCmdRun.exe -CheckExclusion -Path` answers for one path the user picks, shown as a fact in the Properties row or in the Defender scan dialog. A full list would come from `Get-MpPreference`, which can hide exclusions (see below), so the output says that a path not listed is not the same as a path not excluded. The item changes nothing; a change to the list is a command the user runs (security-tools 3.6).
    - Seen in: the Microsoft Learn page on custom exclusions, updated 5 December 2026. It lists file and folder, process and contextual exclusions, the cmdlets `Add-MpPreference`, `Set-MpPreference`, `Remove-MpPreference` and `Get-MpPreference`, and the `MpCmdRun.exe -CheckExclusion -Path` check, which needs Microsoft Defender Antivirus 4.18.2111-5.0 (December 2021) or later and exits with 0 for an excluded path and 1 for one not excluded. The page says that the `HideExclusionsFromLocalAdmins` setting keeps exclusions out of `Get-MpPreference` and the Registry Editor, and that a folder exclusion also covers the files inside it ([Configure custom exclusions](https://learn.microsoft.com/en-us/defender-endpoint/configure-exclusions-microsoft-defender-antivirus)).
    - Size: not estimated in the survey. Effort note: Windows only, and it reuses the locator in `DefenderScanService`.
    - Not found: `ExclusionPath`, `ExclusionProcess`, `ExclusionExtension`, `MpPreference`, `CheckExclusion`, `TamperProtection`, and `Defender` with `exclusion` on one line. None in the repository's `*.cs` files.
    - Unverified: whether a standard account can run `MpCmdRun.exe -CheckExclusion` or whether it needs an elevated prompt, which the page uses in its examples (not checked).

#### Status after the pull of 2026-12-07

- Item 30: the "Not found" line `FixedTimeEquals` is out of date. The term now matches `iTerminal.Core/Services/Sharing/FileShareRequestHandler.cs` (line 143, `TokenMatches`), which compares a file-share token in constant time. Status stays Partly: the comparison is not shared as a helper, and the password verifier still relies on AES-GCM authentication.
- Item 12 (not re-checked on the 2026-11-26 pull): the terms `confusable`, `mixed script`, `UnicodeScript` and `IdnMapping` still match nothing in `iTerminal.Core/`, `iConsole/`, `iTerminal.Application.Formats/` or `iTerminal.Security/`, and `iTerminal.Security/FileDisguise.cs` still finds bidi and hidden characters. Status unchanged, Partly.
- Items 4, 5, 7, 10, 11, 13, 16, 20, 21 and 22: the paths moved, and the status is unchanged. `ShellLinkReader` is in `iTerminal.Application.Formats/Services/`, `PdfSignatureReader` in `iTerminal.Application.Formats/Pdf/`, `AuthenticationResultsReader` in `iTerminal.Application.Formats/Services/`, `CertificateReader` in `iTerminal.Application.Formats/Certificates/`, and `SecurityHeaderGrader` and `OpenPgpSignatureReader` in `iTerminal.Security/`. Item 4 still has only the writer (`DotnetSolutionService` and `SbomResult`). Item 21 still has no Landlock term.
- Item 72 (DMARC): `dmarc` now matches a comment in `iTerminal.Application.Formats/Services/AuthenticationResultsReader.cs` (line 7), not a DMARC reader. Status unchanged.
- Item 2 (scrypt): the plain word matches only the archive code's `IsCrypted`, so the term should be read as `\bscrypt\b`. Not a status change.
- A term sweep of the "Not found" words of items 1, 2, 3, 6, 14, 15, 16, 17, 21, 23, 24, 25, 26, 28, 29, 31 and 32 over the four folders returned no new hit. Items 8, 9, 19 and 27 were not swept in this pass.

Totals after this survey: 86 items. Partly: 18 (16 from survey 10, plus items 80 and 81). Built: 2 (items 20 and 22). Missing: 66, of which items 83 to 86 are the new ones.

Change after survey 12 (2026-12-07), on branch `feat/mldsa-signatures`: item 3 built. Built: 3 (items 3, 20 and 22). Partly: 18. Missing: 65. Still 86 items.

**Suggested order**

These are the new items only, ranked by value to iTerminal.

1. Defender exclusion status (86): read-only, reuses the locator in `DefenderScanService`, and must show the hidden-exclusion limit.
2. Linux file capabilities (83): a read-only row through a libc route the app already uses, once the stored layout is checked.
3. Scorecard offline reader (85): a pure parser first; the live run waits on a consent decision and a token in the vault.
4. CSAF advisory reader (84): a large format; wait until the stage of CSAF 2.1 is confirmed.

**Already covered, or considered and not added**

- Certificate and key tools, including CSR generation and the PKCS #10 reader: security-tools 3.4 and item 76.
- age interop and the age header: security-tools 3.4 and item 75.
- Password strength estimate (zxcvbn-style): security-tools 3.4, password generator. Not researched in this survey.
- Hayabusa and Chainsaw (Sigma-based hunting): item 8. Not researched in this survey.
- Hadolint (a Dockerfile linter): item 73 covers Dockerfiles. Not researched in this survey.
- Defender malware scan: security-tools section 2 (Have), `iTerminal.Core/Services/Defender/DefenderScanService.cs`.
- OpenVEX statements: item 26. CSAF (item 84) is a second format for the same kind of statement.
- SARIF results: item 25.
- SELinux and AppArmor status: item 31. Linux file capabilities (item 83) are a different control.
- Windows application control: item 15.
- Git commit and tag signatures: item 10. Scorecard (item 85) reads a project's practices, not its commit signatures.
- Extended attributes and alternate data streams: security-tools section 2 (Have), `iTerminal.Core/Services/Streams/StreamAttributeService.cs`.
- Sigstore and Rekor: items 38 and 65.
- DMARC: items 13 and 72.

### Survey 13: secret scanner engines, controlled folder access, FIPS mode status, ChaCha20-Poly1305, SLH-DSA, restic repositories and RFC 9421 message signatures

Surveyed on 2026-12-11 on branch `chore/upgrade-nuget-packages` at commit `11af4df9`. Topics: the gitleaks and Betterleaks secret scanners, Microsoft Defender controlled folder access, the Windows FIPS policy, the ChaCha20-Poly1305 AEAD, the SLH-DSA signature standard, the restic repository format and the RFC 9421 HTTP message signatures. Hayabusa, a Sigma-based event-log hunting tool, was checked against item 8 and is not a new item. The basis is official documentation (project repositories and release pages, Microsoft Learn, the RFC Editor, NIST and the restic documentation), not run-time behaviour. "Not found" means a case-insensitive grep of `*.cs` across the repository at that commit, which covers `iConsole/`, `iTerminal.Application.Formats/`, `iTerminal.Core/`, `iTerminal.Application/` and `iTerminal.Security/`. The working tree had uncommitted changes from other work when the search ran; the search read them and they were not reviewed.

**Secrets**

87. **Secret scanner engine (gitleaks, or its successor Betterleaks).**
    - Missing: nothing in the repository scans files or git history for secret-shaped text. The only key-header patterns are PEM labels in the certificate viewer, the SSH key summary and the signing code, and none of them is a scanner.
    - Fits: a service in `iTerminal.Application` that runs an installed gitleaks in directory mode through `IExternalProcessRunner`, reads its JSON report back and masks every matched value. The binary is an on-demand runtime dependency that follows `Documentation/architecture/runtime-dependencies.md`. This is the engine for the secret scanner of security-tools 3.4.
    - Seen in: the gitleaks README (MIT licence; scan modes for git history, directories and stdin; a `.gitleaks.toml` config; a baseline option; JSON, CSV, JUnit and SARIF output; a notice that the project is feature complete, gets security fixes only, and that its maintainer is moving to Betterleaks) ([gitleaks](https://github.com/gitleaks/gitleaks)). The gitleaks releases page marks v8.30.1 as Latest, published 21 March, with no year on the page ([releases](https://github.com/gitleaks/gitleaks/releases/latest)). The Betterleaks README (MIT licence; install routes; benchmarks against gitleaks v8.30.1 using v2.0.0-rc.16; maintained by the people who made gitleaks, including its original author; no release is listed in the capture) ([betterleaks](https://github.com/betterleaks/betterleaks)).
    - Size: not estimated. Effort note: the runtime-dependency decision comes first. A managed scanner would avoid the dependency, and that choice is the maintainer's (security-tools section 7).
    - Not found: `gitleaks`, `betterleaks`, `secret.?scan`, `SecretPattern`, `api.?key.?pattern`, `PRIVATE KEY-----`. The last matches only PEM labels in `iTerminal.Application.Formats/Certificates/CertificateReader.cs`, `iTerminal.Application.Formats/Ssh/SshKeySummary.cs` and `iTerminal.Application/Services/Signing/SignatureService.cs`.
    - Unverified: the year of gitleaks v8.30.1; whether Betterleaks has a stable release (the capture lists none); the word "successor", which the Betterleaks README does not use, although secondary articles do.

**Hardening**

88. **Controlled folder access status (Windows, read-only).**
    - Missing: nothing reads whether Microsoft Defender's controlled folder access is off, in audit mode or on, so the user cannot see whether a protected folder refuses writes from apps that are not on its allowed list.
    - Fits: a read in `iTerminal.Application/Services/Defender/`, beside `DefenderScanService`, which already finds `MpCmdRun.exe`. The mode is a row in Properties (items 24 and 86 share that place) or a line in the Defender dialog. Any change stays a command the user runs. The read runs on a background task, never on a key handler.
    - Seen in: Microsoft Learn, "Configure controlled folder access" (updated 5 December 2026): five modes from 0 (disabled, the default) to 4 (audit disk modification only); `Get-MpPreference` shows the mode; `Set-MpPreference` overwrites the protected-folder and allowed-app lists, while `Add-MpPreference` and `Remove-MpPreference` change one entry; the Windows Security app offers only on and off ([controlled folder access](https://learn.microsoft.com/en-us/defender-endpoint/controlled-folder-access-configure), [customise page](https://learn.microsoft.com/defender-endpoint/customize-controlled-folders)).
    - Size: not estimated. Effort note: Windows only, and it reuses the locator of item 86.
    - Not found: `ControlledFolder`, `controlled folder`, `EnableControlledFolderAccess`, `AttackSurface`, `attack surface`. The Defender search finds only `DefenderScanService` and its locator.
    - Unverified: whether a standard account can read the mode without elevation (the page's elevated-prompt note covers the Set commands).

89. **FIPS mode status (Windows policy and the Linux kernel flag), read-only.**
    - Missing: nothing shows whether the operating system runs in FIPS-approved mode, so a user who works under that rule cannot see it in the app.
    - Fits: a read-only status line, shown in Properties or a security status row, with the value read from the Windows policy and, on Linux, from the kernel flag. The app never sets the policy. The page's warning applies: the setting can stop connections to peers that lack the approved algorithms.
    - Seen in: Microsoft Learn, "System cryptography: Use FIPS compliant algorithms for encryption, hashing, and signing" (updated 27 April 2026; the copy fetched is the Windows 10 page, which also lists Windows 11): values Enabled, Disabled and Not defined; the location is Security Options; the page describes the effects on EFS, BitLocker and TLS ([policy](https://learn.microsoft.com/en-us/windows/security/threat-protection/security-policy-settings/system-cryptography-use-fips-compliant-algorithms-for-encryption-hashing-and-signing)).
    - Size: not estimated.
    - Not found: `FipsAlgorithmPolicy`, `AllowOnlyFipsAlgorithms`, `fips_enabled`, `FIPS mode`, `FIPS 140`. None.
    - Unverified: the registry path `Lsa\FipsAlgorithmPolicy\Enabled`, which a third-party guide gives and the Microsoft page does not; the Linux kernel flag (not checked); the `CryptoConfig` property that a third-party guide names (not checked).

**Encryption**

90. **ChaCha20-Poly1305 as a second cipher for `.enc` files.**
    - Missing: `FileEncryptionService` reads and writes only AES-256-GCM, so no file can use the second AEAD and the header has no cipher field.
    - Fits: `iTerminal.Application/Services/Encryption/FileEncryptionService.cs` (the `AesGcm` uses at lines 152 and 231), with a cipher field in the header. Existing `.enc` files stay readable as AES-256-GCM. The gain is interoperability and a path on hardware without AES acceleration; it is not stronger than AES-256-GCM. The format change needs an update to `Documentation/architecture/file-operations.md`.
    - Seen in: RFC 8439, "ChaCha20 and Poly1305 for IETF Protocols" (June 2018, Informational): the AEAD construction with a 256-bit key, a 96-bit nonce and a 128-bit tag ([RFC 8439](https://www.rfc-editor.org/rfc/rfc8439)). Microsoft Learn, the .NET 11 `ChaCha20Poly1305` class (updated 1 July 2026): a sealed class with `Encrypt`, `Decrypt` and an `IsSupported` property that depends on the platform; the page excludes browser, iOS and tvOS ([ChaCha20Poly1305](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.chacha20poly1305)).
    - Size: not estimated. Effort note: a format change, and the choice of a second cipher is the maintainer's.
    - Not found: `ChaCha`, `Poly1305`, `XChaCha`, `libsodium`. Only `AesGcm` matches, in `FileEncryptionService.cs` and `PasswordCrypto.cs`.
    - Unverified: the value of `IsSupported` on Windows and Linux (the page does not list it); XChaCha20 (not in RFC 8439, not researched).

**Signatures and provenance**

91. **SLH-DSA signatures (FIPS 205) beside ML-DSA.**
    - Missing: `SignatureService` supports ML-DSA (item 3, built) and no hash-based scheme. No code names SLH-DSA.
    - Fits: a further algorithm branch in `iTerminal.Application/Services/Signing/SignatureService.cs`, using the PEM handling that item 3 added. The result types are in `iTerminal.Security/Signing/SignatureTypes.cs`.
    - Seen in: NIST FIPS 205, "Stateless Hash-Based Digital Signature Standard", published 13 August 2024, DOI 10.6028/NIST.FIPS.205 ([FIPS 205](https://csrc.nist.gov/pubs/fips/205/final)). The page names no parameter sets and gives no signature sizes. The stateful scheme in SP 800-208 is a different standard and is out of scope.
    - Size: not estimated. Signatures are large, according to a search summary of a NIST presentation (unverified).
    - Not found: `SlhDsa`, `SLH-DSA`, `SPHINCS`, `FIPS 205`. Only the ML-DSA names match, in `SignatureService.cs` and `SignatureServiceTest.cs`.
    - Unverified: whether .NET 11 has an SLH-DSA class and whether it is supported on each target (not checked); the signature sizes.

**Backup**

92. **restic repository header inspector (read-only).**
    - Missing: nothing reads a restic repository, so a backup folder shows no format version, no key files and no key-derivation parameters.
    - Fits: a pure parser in `iTerminal.Application.Formats`, beside the age header reader (item 75). It reads `config` and the JSON files in `keys`, which need no password, and checks that each stored file name equals the lowercase SHA-256 of its content, except `config`. The output is a list of facts in the F3 viewer. It never decrypts.
    - Seen in: restic documentation, "100 references" (stable): repository formats 1 and 2 (the example uses 2); data is AES-256 in CTR mode with a Poly1305-AES MAC; key files are JSON with scrypt parameters and a salt, and hostname and username are stored in plain text; most file names are the SHA-256 of their content, and `config` is the exception; files are written once ([restic docs](https://restic.readthedocs.io/en/stable/100_references.html)). Release: restic v0.20.0, published 19 November 2026, marked Latest ([releases](https://github.com/restic/restic/releases/latest)).
    - Size: not estimated.
    - Not found: `restic`, `kopia`, `\bborg\b`, `backup repo`, `pack file`. The word `backup` matches editor and archive code only, and none of that code reads a repository.
    - Unverified: restic's licence (the releases page fetched does not state it); whether format 2 is unchanged in v0.20.0 (the page covers older notes).

**Web requests**

93. **RFC 9421 HTTP message signature reader (read-only), then signing.**
    - Missing: nothing reads or writes `Signature-Input` or `Signature` headers. `AwsSignatureV4.cs` signs S3 requests with a different scheme, and the HAR viewer shows headers but not signature parameters.
    - Fits: a reader in `iTerminal.Application.Formats/Har/`, beside `HarDocumentParser`, that lists for each HAR entry the signature label, the covered components and the parameters. Verification needs a key, which comes from the vault and never from a URL. Signing would follow the request builder of security-tools 3.3.
    - Seen in: RFC 9421, "HTTP Message Signatures" (February 2024, Proposed Standard): the two header fields, an optional `Accept-Signature` field, components taken from header fields and derived values, the optional parameters `created`, `expires`, `nonce`, `alg`, `keyid` and `tag`, and a recommendation (not a requirement) to include `created` ([RFC 9421](https://www.rfc-editor.org/rfc/rfc9421)).
    - Size: not estimated.
    - Not found: `Signature-Input`, `Accept-Signature`, `RFC 9421`, `HttpMessageSign`, `RequestBuilder`. The term `message.?signature` matches only the mail header name `ARC-Message-Signature` in `iConsole/Helper/SyntaxHighlighter.cs`.
    - Unverified: the verification section of the RFC, which the fetch read only in part, so a required parameter there is not ruled out.

#### Status after the pull of 2026-12-11

- No status change. Items 3, 20 and 22 stay Built: `SignatureService` is now at `iTerminal.Application/Services/Signing/SignatureService.cs`, `SecurityHeaderGrader` at `iTerminal.Security/Headers/SecurityHeaderGrader.cs` and `OpenPgpSignatureReader` at `iTerminal.Security/OpenPgp/OpenPgpSignatureReader.cs`.
- Path moves, status unchanged: `iTerminal.Core/Services/Defender/` no longer exists. `DefenderScanService` is at `iTerminal.Application/Services/Defender/DefenderScanService.cs`, so the "Fits" path of item 86 is stale. The signing and streams services follow the same move (`iTerminal.Application/Services/Streams/StreamAttributeService.cs`). Item 86 stays Missing: `CheckExclusion` and `MpPreference` match nothing.
- Item 8 (Sigma rules over event logs) stays Missing: `sigma` matches nothing in `*.cs`. The F3 event-log summary (`iTerminal.Application.Formats/EventLog/EventLogSummary.cs`) is not a rule engine.

**Suggested order (survey 13)**

These are the new items only, ranked by value to iTerminal.

1. Secret scanner engine (87): the most requested item in security-tools 3.4; the engine and its install are the first decisions.
2. Controlled folder access status (88): read-only, and it reuses the locator of item 86.
3. restic repository header inspector (92): a pure parser that needs no password.
4. RFC 9421 reader (93): a pure reader beside the HAR viewer.
5. FIPS mode status (89): read-only, with little day-to-day use.
6. ChaCha20-Poly1305 option (90): a format change with little gain over AES-256-GCM.
7. SLH-DSA (91): after the .NET support is checked.

**Already covered, or considered and not added (survey 13)**

- Hayabusa (Sigma-based Windows event-log hunting): item 8. The README gives the licence as RPL 1.5, with the rules under DRL 1.1; release v4.5.2 was published 8 December 2026 and is marked Latest; it writes CSV, JSON and JSONL timelines ([Hayabusa](https://github.com/Yamato-Security/hayabusa), [releases](https://github.com/Yamato-Security/hayabusa/releases/latest)).
- Betterleaks: item 87, not a separate item.
- Chainsaw: item 8 covers the rule format; not researched.
- ML-DSA signatures: item 3 (built). The age header: item 75.
- HPKE (RFC 9180): not researched; it overlaps item 74.
- AWS SigV4 signing of S3 requests: present in `iTerminal.Infrastructure/Services/Cloud/AwsSignatureV4.cs`, a different scheme from item 93.
- Defender exclusions: item 86. Defender malware scan: Have (security-tools section 2).
- Defender attack surface reduction rules: not researched; the sibling of item 88.
- Luhn and IBAN checks for personal data: not added. The search gave secondary sources only, and the ISO 13616 text was not read. Left for a later survey.
- Semgrep and CodeQL: code analysis tools, not a file-manager feature. CodeQL output is SARIF (item 25).
- Encrypted Client Hello: not researched; it would refine the TLS inspector (security-tools 3.3).

**Totals after survey 13**

93 items. Built: 3 (items 3, 20 and 22). Partly: 18. Missing: 72, of which items 87 to 93 are new.

### Survey 14: pickle and model-file scanning, safetensors headers, Shamir recovery shares, Defender attack surface reduction status, the EICAR test file, personal-data scanning and the AIDE integrity check

Surveyed on 2026-12-24 on branch `docs/research-security-survey-14`, cut from `main` at commit `dc1afac0`. Topics: the picklescan pickle scanner, the safetensors file header, the SLIP-0039 Shamir secret-sharing standard, the Microsoft Defender attack surface reduction (ASR) rules, the EICAR anti-malware test file, the bulk_extractor personal-data scanner and the AIDE file integrity checker. The basis is official documentation (project repositories and READMEs, the Trezor SLIP repository, Microsoft Learn and the EICAR download page), not run-time behaviour. Where only a search snippet was available, the item says so. The DPAPI route for the vault key was checked and is already covered (see "Already covered"). "Not found" means a case-insensitive grep of `*.cs` at commit `dc1afac0` over `iConsole/`, `iTerminal.Application/`, `iTerminal.Presentation/` and `iTerminal.Infrastructure/`, and also over `iTerminal.Application.Formats/` and `iTerminal.Security/`, which hold the format readers and the pure security code.

**Model files**

94. **Pickle opcode scan of model files (read-only).**
    - Missing: nothing in the repository reads the opcodes of a pickle stream, so a PyTorch or other pickle-based model file gets no check before a user opens it. The terms `pickle` and `modelscan` match nothing.
    - Fits: a pure opcode reader in `iTerminal.Security/` that lists the global imports and the call opcodes a pickle stream would make, with a format folder `iTerminal.Application.Formats/Pickle/` for the file reader. The scan must read opcodes and never unpickle, so the file never runs. A zip-packed model is read in memory through the existing archive reader, with no extraction to disk. The result is a hint with its basis, never a verdict (security-tools section 5, rule 9).
    - Seen in: the picklescan README (MIT licence). The project describes itself as a security scanner that detects pickle files performing suspicious actions, and it can load pickles from zip archives in the PyTorch layout ([picklescan](https://github.com/mmaitre314/picklescan)). The repository page showed no release tag or date.
    - Size: not estimated. Effort note: the design must be confirmed first. The page does not say whether the scanner reads opcodes statically or loads the file, so the static design is not verified, and a source read of the project is needed before the item is built.
    - Not found: `pickle`, `modelscan`. Both match nothing in the six folders.
    - Unverified: whether picklescan works statically; its latest release and date; the search snippets that name other scanners (ModelScan and PickleGuard) were not read and are not cited.

95. **safetensors header reader (read-only).**
    - Missing: no code reads a safetensors header, so tensor names, dtypes, shapes and the size of the data are not shown for a `.safetensors` file. The terms `safetensors` and `data_offsets` match nothing.
    - Fits: a header reader in `iTerminal.Application.Formats/Safetensors/`, which reads the 8-byte length and the JSON header and never the tensor data. It checks the length against the file size before it reads the header, so a damaged or hostile length cannot cause a large allocation. The summary shows in the F3 viewer for the extension. The reader is pure parsing, so it needs no runtime dependency.
    - Seen in: the safetensors README (Apache-2.0 licence). The first eight bytes hold an unsigned little-endian length; a UTF-8 JSON header follows, begins with `{`, and may end with spaces. Each tensor has a dtype, a shape and `data_offsets` (a begin offset counted from the start of the data buffer, inclusive, and an end offset, exclusive). An optional `__metadata__` key holds a string map, and duplicate keys are not allowed ([safetensors](https://github.com/huggingface/safetensors)).
    - Size: small.
    - Not found: `safetensors`, `data_offsets`.
    - Unverified: the release tag and date (the page showed none). A 2023 security review of the format by Trail of Bits, read only as a search snippet, called the format underspecified; whether the specification has since been tightened is not checked ([review](https://www.trailofbits.com/documents/2023-03-eleutherai-huggingface-safetensors-securityreview%20(2).pdf)). A header-size ceiling of 100 MB appears in secondary guides only and is not used here as a rule.

**Secrets and recovery**

96. **Recovery shares for the vault key (SLIP-0039).**
    - Missing: the vault key is sealed under the Data Protection keys, and no code splits a secret into shares. The terms `shamir`, `slip.?0039` and `secret sharing` match nothing. `PasswordManager.cs` already says that when those keys are gone (another user, a wiped profile) the file cannot be opened again, so a lost profile means a lost vault.
    - Fits: a pure split and combine in `iConsole` with its tests in `iConsole.Test`, a service in `iTerminal.Application` and a dialog in `iTerminal.Presentation.Xaml`. The shares are shown once, and the user writes them down or stores each share where they choose. The app keeps none of them: they never enter `Settings`, the vault table or a log line. This is a new secret channel, so the dialog must say where each share goes, as security-tools section 5, rule 4 requires.
    - Seen in: the SLIP-0039 specification, final, created 18 December 2017. It splits a secret byte by byte over GF(256), in up to 16 groups with up to 16 members each, adds a three-word checksum to each share, and can encrypt the secret with a passphrase using a Feistel network with PBKDF2-HMAC-SHA256. The specification says a passphrase cannot be checked, so a wrong passphrase still gives a valid-looking secret; the dialog must explain this ([SLIP-0039](https://github.com/satoshilabs/slips/blob/master/slip-0039.md)).
    - Size: medium. The encoding is small; most of the work is the warning and the dialog.
    - Not found: `shamir`, `slip.?0039`, `secret sharing`.
    - Unverified: a reference implementation in Python (trezor/python-shamir-mnemonic) and its licence, named in search snippets and not read; whether a .NET port exists.

**Hardening**

97. **Attack surface reduction rule status (Windows Defender, read-only).**
    - Missing: nothing reads whether the ASR rules are configured, or in which mode each one runs. The terms `attack.?surface`, `AttackSurfaceReduction` and `MpPreference` match nothing.
    - Fits: a read in `iTerminal.Application/Services/Defender/`, beside `DefenderScanService`, sharing the `Get-MpPreference` route with the controlled folder access status (item 88) and the exclusion status (item 86). The list of rules with their state shows in Properties or the Defender dialog. Any change stays a command the user runs. The read runs on a background task.
    - Seen in: Microsoft Learn, "ASR rules reference" (updated 14 December 2026). It lists 19 rules (three standard and sixteen others), each with a GUID, with operating system support, and says the rules are a Defender Antivirus feature on any Windows edition that includes that antivirus, configured locally with PowerShell or Group Policy ([ASR reference](https://learn.microsoft.com/en-us/defender-endpoint/attack-surface-reduction-rules-reference)). The troubleshooting page, read as a search snippet only, names `AttackSurfaceReductionRules_Ids` and `AttackSurfaceReductionRules_Actions` as the `Get-MpPreference` properties ([troubleshooting](https://learn.microsoft.com/en-us/defender-endpoint/troubleshoot-asr-rules)). The demonstration page is the source for the mode values 0, 1 and 2, read as a snippet only ([demonstration](https://learn.microsoft.com/en-za/defender-endpoint/defender-endpoint-demonstration-attack-surface-reduction-rules)).
    - Size: not estimated. Effort note: Windows only, and the route is the one that items 86 and 88 need.
    - Not found: `attack.?surface`, `AttackSurfaceReduction`, `MpPreference`.
    - Unverified: the meaning of the action values, since only a snippet gave them; whether a standard account can read the properties without elevation.

**Detection and testing aids**

98. **EICAR test file writer, to check scanner wiring.**
    - Missing: nothing writes the standard anti-malware test file, so a user cannot check that the Defender scan, or a later ClamAV engine (security-tools 3.2), is connected without a real sample. The term `eicar` matches nothing.
    - Fits: a command in `iTerminal.Application/Services/Defender/` that writes the test file into a folder the user chooses, after a y/n in the footer. The string is built in code, so the app never downloads a sample. The app never runs the file. The end-to-end suite replaces the scanner with `SandboxServices`, because a real scan would reach the real machine (`CLAUDE.md`, tests rule).
    - Seen in: the EICAR download page. The standard test file is 68 bytes, with optional trailing whitespace up to 128 bytes in total. Scanners that support it should detect a file that begins with the standard string and is exactly that length. The page warns that scanners may quarantine the file and that the download is at the user's own risk ([EICAR](https://www.eicar.org/download-anti-malware-testfile/)).
    - Size: small.
    - Not found: `eicar`.
    - Unverified: none beyond the page.

99. **Personal-data pattern scan (email addresses and card numbers), read-only.**
    - Missing: the secret scanner (item 87) is not built and looks for secrets, not personal data. The terms `luhn`, `\biban\b`, `credit.?card` and `bulk.?extractor` match nothing.
    - Fits: a pure matcher in `iConsole` (a pattern for each kind of value, plus its checksum), tested in `iConsole.Test`, run over a folder as a background task by a service in `iTerminal.Application`. The report masks each match, showing only the first and last few characters, as security-tools 3.4 sets out. A match is a hint with its basis, and it is never logged or sent to a model.
    - Seen in: the bulk_extractor README. The project is a C++17 forensics tool that scans disk images, files and folders without parsing the file system, extracts email addresses and credit card numbers into feature files, and decodes some encodings before it rescans them. The page shows release 2.2.0 dated 17 August 2026 and gives no tag. It has no native Windows build, only a cross-compiled one ([bulk_extractor](https://github.com/simsong/bulk_extractor)). The page names no licence and links to a LICENSE file, which was not read.
    - Size: small to medium. Effort note: the engine (item 87) and this matcher share the masking and report code, so the two are best decided together.
    - Not found: `luhn`, `\biban\b`, `credit.?card`, `bulk.?extractor`.
    - Unverified: the Luhn check, which this survey did not read from an official source, so its definition must be checked before the matcher is written; the IBAN check, which needs ISO 13616, a paid standard that was not read; the licence of bulk_extractor; the release date, which rests on the one page.

100. **AIDE integrity check on demand (runtime dependency).**
    - Missing: the file integrity monitor of security-tools 3.7 is a proposal, and no code runs an external integrity checker. The term `\baide\b` matches nothing.
    - Fits: the runtime-dependency pattern in `Documentation/architecture/runtime-dependencies.md`. A service in `iTerminal.Application` runs an installed `aide` through `IExternalProcessRunner`, using the user's own configuration and database, and shows the count of added, removed and changed entries. The app neither creates nor updates the database unless the user runs the command. An absent program gives a plain message. No job runs it on a timer unless a setting asks for it.
    - Seen in: the AIDE repository. It describes AIDE as a tool for monitoring file system changes, under GPL-2.0, and its README gives version 0.19. The page shows no release tag or date ([AIDE](https://github.com/aide/aide)). The program is called, not bundled, so the GPL applies to the program only.
    - Size: small.
    - Not found: `\baide\b`.
    - Unverified: the release date. A search snippet dates 0.19 to 5 April 2025, which is more than a year old, so the project's activity must be checked before the item is built. The `--check` option and its output format were not read from the manual page.

**Suggested order (survey 14)**

These are the new items only, ranked by value to iTerminal.

1. Pickle opcode scan (94): a real risk for model files, but the static design must be confirmed from the project's source first.
2. Attack surface reduction status (97): read-only, and it reuses the Defender route of items 86 and 88.
3. safetensors header reader (95): a pure parser with no runtime dependency.
4. EICAR test file writer (98): cheap, and it checks scanner wiring without a real sample.
5. Recovery shares for the vault key (96): valuable, but it adds a new secret channel and needs the maintainer's decision on where the shares go.
6. Personal-data scan (99): decided together with the secret scanner (item 87).
7. AIDE integrity check (100): a runtime dependency, after its release activity is confirmed.

**Already covered, or considered and not added (survey 14)**

- Vault key protection on Windows: the vault seals its key under the app's Data Protection keys, which use DPAPI on Windows (`iTerminal.Infrastructure/Services/PasswordManager.cs`, the comments at lines 18 to 22 and the `KeyProtector` method). This covers the DPAPI route, so it is not a new item. The .NET `ProtectedData` class is Windows only and is not needed for that reason ([ProtectedData](https://learn.microsoft.com/dotnet/api/system.security.cryptography.protecteddata)).
- YARA: security-tools 3.2. A newer implementation, YARA-X, was not checked in this survey and can be checked against that item later.
- gitleaks and Betterleaks: item 87.
- Defender exclusions and controlled folder access: items 86 and 88. Item 97 is their sibling for the ASR rules.
- Secret scanning: security-tools 3.4 and item 87. Item 99 covers personal data, which the secret scanner does not.
- Forensic timeline and evidence records: security-tools 3.1.
- File integrity monitors and file-attribute checks: security-tools 3.7, items 24 and 41.
- SLSA provenance: item 9 (in-toto attestations). SLSA was not researched further.
- Password strength (zxcvbn-style): security-tools 3.4. Not researched in this survey.
- Password crackers such as hashcat: declined by security-tools section 1 (password cracking). Not researched.
- Volatility (memory image analysis): not researched; a memory image is outside what a file manager reads.
- Velociraptor: an endpoint collection system with agents and a server. Not researched; its server model does not fit a local file manager.
- Grype: an image scanner like Trivy (item 14). Not researched.
- Syft: an SBOM generator. Item 4 covers the reader side. Not researched.
- Semgrep and CodeQL: code analysis, not a file-manager feature. CodeQL output is SARIF (item 25).
- Password manager exports (Bitwarden and 1Password files): not researched. An export holds plaintext secrets, so a reader would need a rule that it never displays them first.
- macOS Keychain: not researched. The vault already relies on the Data Protection keys.
- OpenSSF model signing for model files: not researched. A candidate for the next survey beside items 94 and 95.
- Hadolint: a Dockerfile linter. Item 73 covers infrastructure-as-code scanning. Not researched.

#### Status after the pull of 2026-12-24

- No status change. Items 3, 20 and 22 stay Built: `MLDsa` matches `iTerminal.Application/Services/Signing/SignatureService.cs` and `iTerminal.Security/Signing/SignatureTypes.cs`, `SecurityHeaderGrader` matches `iTerminal.Security/Headers/SecurityHeaderGrader.cs`, and `OpenPgpSignatureReader` matches `iTerminal.Security/OpenPgp/OpenPgpSignatureReader.cs`.
- Item 18 (certificate revocation): stays Partly. The term `X509RevocationMode` now matches `iTerminal.Application.Formats/Pdf/PdfSignatureReader.cs` (line 298), where the PDF signature check sets `NoCheck`, so revocation is switched off for PDF signatures. The certificate reader still sets no revocation mode.
- Item 30 (constant-time comparison): stays Partly. `FixedTimeEquals` now matches `iTerminal.Application/Services/Sharing/FileShareRequestHandler.cs` (line 143), a path move from `iTerminal.Core/` and the same single use.
- Items 16, 21, 86, 87 and 88 were re-checked by term search and still match nothing: `Secret Service`, `libsecret`, `landlock`, `CheckExclusion`, `gitleaks`, `betterleaks`, `ControlledFolder` and `controlled folder`.

**Totals after survey 14**

100 items. Built: 3 (items 3, 20 and 22). Partly: 18. Missing: 79, of which items 94 to 100 are new.

### Survey 15: AI model-file signatures, a Debian package check, Windows Defender health and audit policy, the Encrypted Client Hello signal in DNS, and SSVC triage

Surveyed on 2026-12-24 on branch `docs/research-security-survey-15`, cut from `main` at commit `ecd1c8c3`. Topics: the OpenSSF model signing specification, the `debsig-verify` package check for `.deb` files, the Defender status cmdlet, the `auditpol` audit policy, the `ech` parameter of HTTPS DNS records and the CISA SSVC decision tree. Items 4, 34 and 76 were re-checked against the source and changed status (see the status block below). The basis is official documentation (the OpenSSF specification README, the release record of the model-transparency project, Microsoft Learn, the Debian manual page, the RFC Editor and the CISA SSVC page), not run-time behaviour. Where a result came from a search summary only, the item says so. "Not found" means a case-insensitive grep of the tracked `*.cs` files at commit `ecd1c8c3` (`git grep` over the whole repository, which covers `iConsole/`, `iTerminal.Application/`, `iTerminal.Presentation/`, `iTerminal.Infrastructure/`, `iTerminal.Application.Formats/`, `iTerminal.Security/` and `iTerminal.Composition/`). `iTerminal.Core/` holds only build output now, so no finding comes from it.

**Signatures**

101. **OpenSSF model signing check for model folders.**
    - Missing: nothing checks a signature or a file manifest on a model folder, so the model files of items 94 and 95 are read without any provenance check. Terms: `model-signing`, `model_signing`, `model transparency`, `\boms\b` (not found). The only match for `model.?sign` is `ViewModel.Sign(` in `iTerminal.Presentation.Xaml/Dialogs/ProtectDialogs.cs`.
    - Fits: a pure manifest check in `iTerminal.Security`, which reads the detached signature bundle that item 38 would read and compares each file's digest with the manifest, shown as one fact per file. A verdict says that the files match the manifest and which signer the bundle names. It does not say that the signer is trusted. The reference implementation is a Python package, and the installation rule in `runtime-dependencies.md` names system package managers only, so a pip route is a decision for the maintainer.
    - Seen in: the OpenSSF Model Signing specification README. It describes a detached signature file in the Sigstore bundle format, holding a DSSE envelope with an in-toto statement and a manifest of file hashes (SHA-256 by default, or BLAKE2b). It accepts bare keys, PKI chains and keyless Sigstore signing, and names Apache-2.0 for the source, the Community Specification License 1.0 for the specifications and CC BY 4.0 for other documentation ([model-signing-spec](https://raw.githubusercontent.com/ossf/model-signing-spec/main/README.md)). The release record of the model-transparency project shows v1.1.1, published 10 October 2025, not a prerelease ([release record](https://api.github.com/repos/sigstore/model-transparency/releases/latest)).
    - Size: not estimated. Effort note: needs the bundle reader of item 38 first.
    - Not found: `model-signing`, `model_signing`, `model transparency`, `\boms\b`.
    - Unverified: the date of the specification (the README gives only a 2024 copyright notice); the licence of the model-transparency repository (not shown in the release record).

102. **Debian package signature check (`debsig-verify`).**
    - Missing: nothing checks the origin signature of a `.deb` file. Item 52 covers `.rpm` packages only, and survey 7 recorded no local `.deb` check. Terms: `debsig`, `dpkg-sig`, `origin signature`, `dpkg-deb` (not found).
    - Fits: a read-only action on a `.deb` file, beside the rpm check of item 52, run through `IExternalProcessRunner` with a fixed argument list. The tool is installed by the system's package manager through `SystemToolRuntimeDependency`, as `RarRuntimeDependency` is (`runtime-dependencies.md`). The policies and keyrings are the system's own (`/etc/debsig/policies/` and `/usr/share/debsig/keyrings/`), and a key is never taken from beside the package (`file-operations.md`). Each exit code becomes a sentence: success, no origin signature, no matching policy, no policy passed, or verification failed.
    - Seen in: the `debsig-verify(1)` manual page, version 0.35 in the unstable suite, with its source last updated 18 September 2026. It gives the syntax (`debsig-verify [option...] deb`), the policy and keyring directories, the rule that the policy's origin must match the key ID of the origin signature, and the exit codes 0, 1 and 10 to 14 ([debsig-verify(1)](https://manpages.debian.org/unstable/debsig-verify/debsig-verify.1.en.html)).
    - Size: not estimated. Effort note: a fixed process call, Linux only.
    - Not found: `debsig`, `dpkg-sig`, `origin signature`, `dpkg-deb`.
    - Unverified: the licence of debsig-verify (not read); whether the package is in the apt repositories of the target distributions (not checked; the search results named the Debian tracker and Ubuntu manual pages only).

**Windows**

103. **Microsoft Defender health status (`Get-MpComputerStatus`), read-only.**
    - Missing: nothing reads whether Defender's real-time protection is on, how old its signatures are or whether its service is enabled. Terms: `Get-MpComputerStatus`, `MpComputerStatus`, `RealTimeProtection`, `AntivirusSignatureAge` (not found). `DefenderScanService` (`iTerminal.Application/Services/Defender/`) finds `MpCmdRun.exe` and runs scans only.
    - Fits: a read-only service beside `DefenderScanService`, shown as facts in the Defender dialog or the System Info dialog. It runs the cmdlet through PowerShell with a fixed argument list, on a background task, and reads the named properties from its output. It shares its route with items 86, 88 and 97, and changes nothing.
    - Seen in: the Microsoft Learn page for `Get-MpComputerStatus`, updated 14 May 2025, which gives the syntax with `-CimSession` and `-AsJob` and an example whose properties include `AntivirusEnabled`, `AntivirusSignatureAge`, `RealTimeProtectionEnabled`, `BehaviorMonitorEnabled` and `AMServiceEnabled` ([Get-MpComputerStatus](https://learn.microsoft.com/powershell/module/defender/get-mpcomputerstatus)). The example output is dated 2013, so the property names are taken as the page shows them.
    - Size: not estimated. Effort note: Windows only, one cmdlet on the route of items 86, 88 and 97.
    - Not found: `Get-MpComputerStatus`, `MpComputerStatus`, `RealTimeProtection`, `AntivirusSignatureAge`.
    - Unverified: the full property list (a search snippet of a Microsoft forum thread says the cmdlet page shows only a subset, [forum thread](https://techcommunity.microsoft.com/discussions/microsoftdefenderatp/get-mpcomputerstatus-properties-information/4043278)); whether a standard account can read the status without elevation (the page does not say).

104. **Windows audit policy status (`auditpol /get`), read-only.**
    - Missing: nothing reads the system audit policy, so the user cannot see which Windows events the machine records. Terms: `auditpol`, `AuditPolicy`, `Get-AuditPolicy`, `AuditCategory` (not found). Item 56 covers the Linux audit subsystem, and item 8 and security-tools 3.7 read logs rather than the policy.
    - Fits: a Windows row in `WindowsSystemProbes` (`iTerminal.Application/Services/SystemInfo/`), beside the Windows root store listing of item 58 and the Secure Boot state of item 43, shown in the System Info dialog. It runs `auditpol /get /category:* /r` through `IExternalProcessRunner` with a fixed argument list and shows each subcategory's setting as a fact. "Needs an administrator" is shown when the read is refused. Nothing is changed.
    - Seen in: the Microsoft Learn page for `auditpol get`, updated 22 October 2025. It gives the switches `/category` (with `*` for every category), `/subcategory`, `/user`, `/option` and `/r` for CSV output, and says that a read needs the Read permission on the policy object or the right to manage auditing and the security log ([auditpol get](https://learn.microsoft.com/windows-server/administration/windows-commands/auditpol-get)).
    - Size: not estimated. Effort note: a fixed process call whose CSV output is read as text.
    - Not found: `auditpol`, `AuditPolicy`, `Get-AuditPolicy`, `AuditCategory`.
    - Unverified: whether a standard account can run the read (the page gives the permission rule and no test); the exact column layout of the CSV output (not shown as an example on the page).

**Network**

105. **Encrypted Client Hello signal in the HTTPS DNS record.**
    - Missing: the DNS lookup asks for addresses and pointers only (`iTerminal.Infrastructure/Services/NetworkTools/NetworkToolService.cs`), so nothing shows whether a host publishes an Encrypted Client Hello configuration. Terms: `\bech\b`, `SVCB`, `HTTPS record`, `ECHConfig`, `Encrypted Client Hello`, `RRType`, `DnsRecordType` (not found). Items 37, 78 and 79 ask the same DNS tool for other record types.
    - Fits: an HTTPS record query in `NetworkToolService`, read for the `ech` parameter and shown as a fact about the domain's DNS: the record's priority and whether it carries the parameter. A set of records where some carry the parameter and some do not is flagged with the RFC's downgrade warning, as a hint. The verdict says that the record is the domain's own statement, not the result of a connection.
    - Seen in: RFC 9848, "Bootstrapping TLS Encrypted ClientHello with DNS Service Bindings", a Standards Track document of March 2026. It defines the `ech` SvcParam (key number 5) for SVCB and HTTPS records, requires a client to finish SVCB resolution before it sends a ClientHello, and warns that an RRSet with some records carrying `ech` and some without is open to a downgrade ([RFC 9848](https://www.rfc-editor.org/rfc/rfc9848.html)).
    - Size: not estimated. Effort note: one more record type through the DNS query path shared with items 37, 78 and 79.
    - Not found: `\bech\b`, `SVCB`, `HTTPS record`, `ECHConfig`, `Encrypted Client Hello`, `RRType`, `DnsRecordType`.
    - Unverified: the wire layout of the SVCB and HTTPS records, which RFC 9460 defines and which was named but not fetched; the layout of the ECH configuration value (not read); whether the .NET resolver can ask for the HTTPS record type, or a raw DNS query is needed (not checked).

**Triage**

106. **CISA Stakeholder-Specific Vulnerability Categorization (SSVC) outcome.**
    - Missing: no finding shows a triage outcome. The known-exploited flag (item 64), the EPSS estimate (item 68) and the CVSS metrics (item 67) are proposed but none gives a decision. Terms: `ssvc`, `decision point`, `exploitation status`, `automatable`, `mission prevalence` (not found).
    - Fits: a pure function in `iTerminal.Security`, beside `SecurityHeaderGrader`, that takes the decision-point values the user gives and returns an outcome label with the path it took through the tree. The exploitation value can come from item 64 when the user accepts it. The label is an aid to the user's own triage. It is never a severity and never a verdict on a system.
    - Seen in: the CISA SSVC page, which names five decision points (exploitation status, technical impact, automatable, mission prevalence and public well-being impact), four outcomes (Track, Track*, Attend and Act), and links the SSVC guide and calculator ([CISA SSVC](https://cisa.gov/ssvc)). The page states no licence or reuse terms.
    - Size: not estimated. Effort note: a pure function, once the licence and the decision tree are read from the guide.
    - Not found: `ssvc`, `decision point`, `exploitation status`, `automatable`, `mission prevalence`.
    - Unverified: the guide's date (a search summary gives November 2022; the PDF was not read); the value sets of each decision point and the mapping to outcomes (not read from the guide); the licence of the guide and of the open repository (not checked).

**Suggested order (survey 15)**

These are the new items only, ranked by value to iTerminal.

1. Windows audit policy status (104): read-only and small, and the Windows side of item 56.
2. Defender health status (103): read-only, one cmdlet, on the Defender route of items 86, 88 and 97.
3. Debian package signature check (102): closes the `.deb` gap that item 52 leaves, through a system package.
4. ECH signal in the HTTPS record (105): one more DNS record type, after the query path of items 37, 78 and 79 exists.
5. SSVC outcome (106): a pure function, once the guide's licence and tree are read.
6. OpenSSF model signing check (101): needs the bundle reader of item 38 first, and its reference tool is a Python package outside the runtime-dependency pattern.

**Already covered, or considered and not added (survey 15)**

- Windows firewall status, persistence review, permission audits, local account review and Lynis: security-tools 3.6, so no new item.
- Defender exclusions, controlled folder access and attack surface reduction rules: items 86, 88 and 97. The Defender malware scan is security-tools section 2 (Have).
- Hayabusa and Chainsaw (Sigma-based hunting): item 8. Not researched in this survey.
- HPKE (RFC 9180): overlaps item 74. Not researched in this survey.
- SLSA provenance: item 9 covers the in-toto predicates. Not researched in this survey.
- Hadolint (a Dockerfile linter): item 73 covers Dockerfiles. Not researched in this survey.
- CRLite and other offline revocation data: item 18 is the place for them. Not researched in this survey.
- Luhn check for card numbers: item 99. Not researched in this survey.
- macOS Keychain: item 16.
- Docker Bench for Security: considered and not added, because the project is out of date. Its latest release is v1.6.1, dated 20 December 2023 ([release record](https://api.github.com/repos/docker/docker-bench-security/releases/latest)), and a search summary says it targets CIS Docker Benchmark v1.6.0. A project more than a year old is skipped.

#### Status after the pull of 2026-12-24 (survey 15)

- Item 4 (CycloneDX reader): Missing to Partly. `iTerminal.Application.Formats/Sbom/SbomSummary.cs` (commit `5caec692`, 2026-12-07, renamed by `98d7f6f2`) reads CycloneDX JSON documents named `.cdx.json` or `.bom.json` and lists their components (`bomFormat` check at line 65). The F3 viewer calls it through `FileToTextConverterService.cs` (line 1090). The XML form and the package check of item 36 are still missing.
- Item 34 (SPDX reader): Missing to Partly. The same file reads SPDX 2.x JSON (the `spdxVersion` key, `.spdx.json`) and the SPDX tag-value form (`.spdx`). An SPDX 3.x JSON-LD document has no `spdxVersion` key, so `Summarize` throws a `FormatException` for it; SPDX 3.x is still missing.
- Item 76 (PKCS #10 request reader): Missing to Partly. `iTerminal.Application.Formats/Security/PkiContainerSummary.cs` reads `.csr` requests (`Request`, from line 160) and lists the subject, the key size, the subject alternative names and the signature algorithm. The F3 viewer calls it through `FileToTextConverterService.cs` (line 384). The class states that it never checks a signature, so the request's own signature check is still missing.
- Item 7 (open issue on default-on RFC 3161 stamping): still Partly, and the source still matches the claim. The registration moved to `iTerminal.Composition/iTerminalApplicationBuilderExtension.cs` (line 344). `EvidenceNotebookService.cs` stamps at lines 154 and 333 through `StampAsync` (line 350), which checks only that a stamper is registered. The default authority is `DefaultAuthority` in `iTerminal.Application/Services/Timestamps/ITimestampAuthority.cs` (line 30).
- Item 47 (terminal escape neutralisation): still Partly. Three readers now strip control characters from their own text (`ShellLinkReader.cs` line 224, `AuthenticationResultsReader.cs` line 102, `BoundedFileReader.cs` line 97), but the plain text viewer still has no filter (no match for `IsControl` or `\u001b` in `iConsole/Model/TextModel.cs` or `iConsole/Controls/Viewers/`).
- Item 21 (Linux sandboxing): still Partly. `iTerminal.Core.Test/Services/Shell/SessionSandboxSelectionTest.cs` (lines 58 and 79) asserts that the sandbox name `landlock` is refused and the selection stays `none`, so no Landlock code exists.
- Item 81 (paste guard): still Partly. `iConsole.Test/Emulation/TerminalEmulatorModesTest.cs` (line 95) feeds `?2004h` to the emulator as a child program would, but no code sends the `ESC [ 200 ~` markers around a paste.
- Items 3, 20 and 22 remain Built. `MLDsa` is in `iTerminal.Application/Services/Signing/SignatureService.cs`, `SecurityHeaderGrader` in `iTerminal.Security/Headers/`, and `OpenPgpSignatureReader` in `iTerminal.Security/OpenPgp/`.
- Items 18 and 30 remain Partly. `X509RevocationMode` is still set only in `iTerminal.Application.Formats/Pdf/PdfSignatureReader.cs` (line 298, `NoCheck`), and `FixedTimeEquals` is still called once, in `iTerminal.Application/Services/Sharing/FileShareRequestHandler.cs` (line 143).
- Every other Missing item had no match for the terms in its "Not found" list in a sweep of about 190 terms over the tracked `*.cs` files. The hits that were read are not the features: `vulnerab` and `cyclonedx` in the SBOM summary (item 14), `selinux` in a stream test (item 31), `PassKeys` (a label of the shredder dialog, item 32), `lockdown` in the iOS device service (item 35), `md5sums` in a comment of the hash manifest (item 36), `sshd_config` in the syntax highlighter (item 40), `checksig` as the name of a `CheckSignature` method in the PDF and timestamp code (item 52), `principals` in a test name (item 70), `dmarc` in comments and tests of the Authentication-Results reader (item 72), `encapsulat` in the PKI summary (item 74), the `scrypt` substring of `IsCrypted` in the archive code (item 75, word-bounded `\bscrypt\b` finds nothing), `blocklist` for the Azure storage block list (item 80), `getcap` in `GetCapabilitiesAsync` (item 83), and `pickle` in a recipe name (item 94).
- Path drift, which is not a status change: `iTerminal.Core/` holds build output only, so the source paths in the items above that name it now sit under `iTerminal.Application/`, `iTerminal.Infrastructure/`, `iTerminal.Presentation/` or `iTerminal.Application.Formats/`. `NetworkToolService` is at `iTerminal.Infrastructure/Services/NetworkTools/`, and `WindowsSystemProbes` and `LinuxSystemProbes` are at `iTerminal.Application/Services/SystemInfo/`.

**Totals after survey 15**

106 items. Built: 3 (items 3, 20 and 22). Partly: 21 (5, 7, 10, 11, 12, 13, 16, 18, 21, 23, 27, 30, 47, 49, 50, 53, 80, 81, and the new Partly items 4, 34 and 76). Missing: 82, of which items 101 to 106 are new.
