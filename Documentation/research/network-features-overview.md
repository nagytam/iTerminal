# Network features overview

> Historical record, written before the XAML migration. `iTerminal.Core` has since been split into `iTerminal.Domain`, `iTerminal.Application`, `iTerminal.Infrastructure` and `iTerminal.Presentation`; `iTerminal.Presentation.Dialogs` became `iTerminal.Presentation.Xaml`, and the end-to-end suite `iTerminal.Test` became `iTerminal.Xaml.Test`. The findings keep the names of that time.

This document surveys network features and tools that could suit iTerminal as a dual-pane file manager and terminal. Each survey checks the features against the source with a search of `iConsole/` and `iTerminal.Core/`. Surveys are appended; older survey text is not rewritten.

## What iTerminal already has

| Area | Status | Where |
| --- | --- | --- |
| SSH, SFTP and SCP drive (`ssh://`) | Have | `SshFileSystemService`, `ContentModelSshDrive` |
| SMB drive (`smb://`) | Have | `SmbFileSystemService`, `ContentModelSmbDrive` |
| FTP and explicit FTPS drive (`ftp://`) | Have | `FtpFileSystemService` (FluentFTP) |
| WebDAV drive (`dav://`, `davs://`) | Have | `WebDavFileSystemService` (HttpClient, PROPFIND) |
| NFSv3 drive (`nfs://`) | Have | `NfsDriveService`, NfsSharp.Client |
| S3, OneDrive, Google Drive, Dropbox and Azure Blob drives | Have | `Services/Cloud/`, `HttpFileSystemServiceBase` |
| Bluetooth file transfer (`obex://`, Linux) | Have | `Services/Obex/` |
| Host identity (SSH host key and FTPS certificate pinning, trust on first use) | Have | `TrustedHostStore`, `known_hosts.json` |
| Saved connection profiles and credentials | Have | `INetworkProfileService`, vault and password manager |
| Network tools: ping, traceroute, DNS lookup, reverse DNS, TCP port check, whois, HTTP headers | Have | `NetworkToolService`, `NetworkToolsDialog` (`Dialogs/NetworkTools/`) |
| Discovery of SSH and SMB hosts on the local /24 by TCP probe | Have | `NetworkDiscoveryService`, `NetworkManagerDialog` |
| Online indicator (interface check, then a TCP handshake to a public resolver) | Have | `InternetConnectivityJob`, `InternetConnectivityService` |
| Network status (interfaces and addresses) | Have | `NetworkInfoJob`, `NetworkInfoModel` |
| Transfer resume and bandwidth limit for remote copies | Missing | Listed in `Documentation/mc-parity.md` (gap item 15), not repeated here |

## Proposed features

| Feature | Seen in | Status in iTerminal | Fits |
| --- | --- | --- | --- |
| Keep-alive and automatic reconnect for SSH and FTP sessions | OpenSSH `ssh_config` (`ServerAliveInterval`, `ServerAliveCountMax`) | Missing | `SshFileSystemService`, `FtpFileSystemService` |
| SSH jump hosts (`ProxyJump`) and local port forwarding (`LocalForward`) | OpenSSH `ssh_config` | Missing | `SshFileSystemService`, `NetworkConnectionProfile` |
| Network address change events in place of polling | Microsoft Learn, `NetworkChange.NetworkAddressChanged` | Partly present (polling only) | `NetworkInfoJob`, `InternetConnectivityJob` |
| HTTP and SOCKS5 proxy settings for remote drives | RFC 1928 (SOCKS5); HttpClient and FluentFTP proxy options | Missing | `HttpFileSystemServiceBase`, `WebDavFileSystemService`, `FtpFileSystemService` |
| Wake-on-LAN magic packet from the network manager | MS-DLNHND "magic packet"; AMD Magic Packet white paper | Missing | `NetworkToolService`, `NetworkManagerDialog` |
| mDNS and DNS-SD service browsing for SSH, SMB and WebDAV hosts | RFC 6762; RFC 6763 | Missing | `NetworkDiscoveryService` |
| Delta transfer (rsync-style) for copies to an SSH host | rsync tech report (Tridgell and Mackerras); rsync "How rsync works" | Missing | `SshFileSystemService` copy path, optional mode with a server-side helper |

## Suggested order

1. Keep-alive and automatic reconnect (item 5): small change, and a dropped session currently fails the next listing.
2. SSH jump hosts and local port forwarding (item 4): needed for servers behind a bastion host.
3. Network address change events (item 6): replaces polling in a job that already exists.
4. HTTP and SOCKS5 proxy settings (item 3): needed on networks that allow outbound traffic only through a proxy.
5. Wake-on-LAN (item 1): a small diagnostic-style action for a sleeping NAS.
6. mDNS and DNS-SD browsing (item 2): useful on a home network, but it needs a multicast socket and a clear note about what it reveals.
7. Delta transfer (item 7): high cost, and it needs a helper on the server, so it is an optional mode.

## Surveys

### Survey log

#### Survey 1: Session health, tunnels and proxies, discovery, and transfer efficiency

Topics: session keep-alive and reconnect, SSH jump hosts and forwarding, network change events, proxies, Wake-on-LAN, mDNS and DNS-SD, and rsync-style delta transfer. Date: 2026-12-03. Basis: official docs, RFCs and man pages, not run-time behaviour; a few items rest on search snippets and are marked unverified. Source searched: `iConsole/` and `iTerminal.Core/` on branch `docs/research-network`, commit `a366516a`. "Not found" means the grep found no match in `*.cs` under those two folders, using the terms listed per item.

Research table:

| Candidate | Kind | Official link | Version and date | Features verified |
| --- | --- | --- | --- | --- |
| OpenSSH client options | Protocol client option | https://man.openbsd.org/ssh_config | Current OpenBSD man page, fetched 2026-12-03, no version given | ProxyJump, LocalForward, ServerAliveInterval (default 0 disables), ServerAliveCountMax (default 3) |
| RFC 6762 Multicast DNS | Standard | https://www.rfc-editor.org/rfc/rfc6762 | February 2013, Standards Track | Queries to 224.0.0.251 and FF02::FB on UDP 5353, limited to the local link |
| RFC 6763 DNS-Based Service Discovery | Standard | https://www.rfc-editor.org/rfc/rfc6763 | February 2013, Standards Track | Search snippet only (unverified): service instances described by SRV and TXT records |
| RFC 1928 SOCKS Protocol Version 5 | Standard | https://www.rfc-editor.org/rfc/rfc1928 | March 1996, Proposed Standard | Search snippet only (unverified): proxy layer for TCP and UDP, authentication framework, usually TCP port 1080 |
| MS-DLNHND magic packet | Vendor specification | https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-dlnhnd/084bd505-56e6-4e45-8cc0-3624ad88a793 | Page updated 2024-04-23 | UDP payload, sent to the subnet broadcast (IPv4) or FF02::1 (IPv6), payload per the AMD specification |
| AMD Magic Packet white paper | Vendor white paper | https://www.amd.com/content/dam/amd/en/documents/archived-tech-docs/white-papers/20213.pdf | November 1995 (search snippet) | Not read; byte layout unverified |
| .NET NetworkChange.NetworkAddressChanged | Platform API | https://learn.microsoft.com/en-us/dotnet/api/system.net.networkinformation.networkchange.networkaddresschanged | Page updated 2025-07-01, net-11.0 | Fires when an interface address changes; unsupported on illumos, Solaris and Haiku |
| rsync technical report | Research report | https://rsync.samba.org/tech_report/ | Report TR-CS-96-05 (1996), page dated 1998-11-09 | Updates a file over a low-bandwidth, high-latency, two-way link by sending only unmatched parts |
| How rsync works | Project documentation | https://rsync.samba.org/how-rsync-works.html | Search snippet only | Search snippet only (unverified): rolling checksums and matching are CPU-heavy on the sender |

**Session health**

1. **Keep-alive and automatic reconnect for SSH and FTP.** Missing: a session that drops is not sent a keep-alive and is not reopened by the next listing. The SSH library's own keep-alive option is not set anywhere in the source. Fits `SshFileSystemService` and `FtpFileSystemService`; the FTP service reconnects only when host or user changes. Seen in: OpenSSH `ssh_config` (verified: a server-alive message is sent after the interval without data, and the connection is dropped after the count of unanswered messages). Not found: `keepalive`, `keep-alive`, `ServerAlive`, `Reconnect` in `iTerminal.Core/Services` and `iTerminal.Core/Model`.

2. **SSH jump hosts and local port forwarding.** Missing: a profile cannot name a bastion host, and no local forward is opened for a drive. Fits `SshFileSystemService` and `NetworkConnectionProfile`, with the jump host as another profile id, whose credentials come from the vault. Seen in: OpenSSH `ssh_config` (verified: `ProxyJump` takes one or more `[user@]host[:port]` entries in order; `LocalForward` binds a local port to a host and port reached from the server). Not found: `ProxyJump`, `jump host`, `tunnel`, `port forward`, `LocalForward` in `iConsole/` and `iTerminal.Core/`.

3. **Network address change events in place of polling.** Partly present: `InternetConnectivityJob` checks interfaces and a TCP handshake on a timer (every 60 s while online, 15 s while offline), and `NetworkInfoJob` re-reads the interfaces on its own timer. Missing: no subscription to an address-change event, so a change is seen only at the next poll. Fits `NetworkInfoJob` and `InternetConnectivityService`; the handler must only post a notification or set state, never touch the control tree, per `CLAUDE.md`. Seen in: .NET `NetworkChange.NetworkAddressChanged` (verified: the event fires when an interface address changes, and the page lists illumos, Solaris and Haiku as unsupported). Not found: `NetworkAddressChanged`, `NetworkAvailabilityChanged`, `NetworkChange.` in `iConsole/` and `iTerminal.Core/`.

**Proxies and tunnels**

4. **HTTP and SOCKS5 proxy settings for remote drives.** Missing: no proxy setting exists, and the HTTP and FTP clients are built without a proxy. The default `HttpClientHandler` may still use the operating system's proxy; that behaviour is unverified here. Fits `HttpFileSystemServiceBase` (the cloud drives), `WebDavFileSystemService` and `FtpFileSystemService`, with the proxy address in settings and any proxy password in the vault. Seen in: RFC 1928 (unverified: the search snippet gives the version, the date and the TCP port 1080 default). Not found: `proxy`, `SOCKS`, `WebProxy`, `IWebProxy`, `UseProxy`, `DefaultProxy` in `iConsole/` and `iTerminal.Core/`.

**Discovery**

5. **Wake-on-LAN magic packet.** Missing: no action sends a wake packet to a machine by its MAC address. Fits `NetworkToolService` as a tool kind, shown in `NetworkManagerDialog`; the MAC address comes from the profile, never from a URL, and the packet goes out to the subnet broadcast only when the user asks. Seen in: MS-DLNHND (verified: the UDP payload follows the AMD specification, sent to the subnet broadcast for IPv4 or FF02::1 for IPv6); AMD white paper (unverified: not read, so the byte layout is not confirmed). Not found: `wake on lan`, `magic packet`, `wol` in `iConsole/` and `iTerminal.Core/`.

6. **mDNS and DNS-SD browsing.** Missing: the discovery service only probes TCP ports 22 and 445 on the local /24 subnets, so it finds no service by name and no WebDAV host. Fits `NetworkDiscoveryService` as a second source merged into the same list. Seen in: RFC 6762 (verified: queries go to 224.0.0.251 and FF02::FB on UDP 5353, and names are meaningful only on the local link); RFC 6763 (unverified: the search snippet describes SRV and TXT records for service instances). Not found: `mdns`, `zeroconf`, `dns-sd`, `Bonjour`, `multicast`, `UdpClient` in `iConsole/` and `iTerminal.Core/`.

**Transfer resilience**

7. **Delta transfer for copies to an SSH host.** Missing: a copy to an SSH drive sends every byte. Fits `SshFileSystemService` as an optional mode that needs a helper program on the server, so it is never the default. Seen in: rsync technical report (verified: the method suits a low-bandwidth, high-latency two-way link and sends only the parts that do not match; the block and checksum details are unverified because the page did not give them); rsync "How rsync works" (search snippet only, unverified). Not found: `rsync`, `delta transfer`, `rolling checksum` in `iConsole/` and `iTerminal.Core/`.

**Candidates checked and not added**

- Ping, traceroute, DNS lookup, reverse DNS, port check, whois and HTTP headers: already in `NetworkToolService`.
- Transfer resume and bandwidth limits for remote copies: already a gap in `Documentation/mc-parity.md` (item 15), so not repeated.
- SSH and FTPS host-key pinning: already in `TrustedHostStore`.
- WebDAV certificate pinning and HTTP/2 or compression for drives: not searched in this survey, so left for a later one.
- SMB signing and encryption: not searched in this survey, because the SMB client's options need reading first.

#### Survey 2: Transfer resilience, SSH and SMB security, TLS expiry, connections and diagnostics

Topics: SFTP server-side hashing, HTTP range requests for resumed downloads, SMB signing and encryption, SSH agent authentication, TLS certificate validity on connection, import of the SSH client configuration, Happy Eyeballs connection setup, and TCP throughput testing. Date: 2026-12-11. Basis: official docs (RFCs, IETF drafts, a vendor's documentation, a project's man page and README), not run-time behaviour; items that rest on a search snippet or on an unchecked library behaviour are marked unverified. Source searched: branch `chore/upgrade-nuget-packages`, commit `11af4df9`. The network drives and services live in the lower layers, so the search covered `iConsole/` and `iTerminal.Core/` as the brief asks, and also `iTerminal.Infrastructure/`, `iTerminal.Application/`, `iTerminal.Presentation/`, `iTerminal.Domain/` and `iTerminal.Composition/`, with test projects left out. "Not found" means a case-insensitive `*.cs` grep over those folders found no match for the listed terms.

Research table:

| Candidate | Kind | Official link | Version and date | Features verified |
| --- | --- | --- | --- | --- |
| SFTP check-file extension (draft-ietf-secsh-filexfer-extensions) | IETF Internet-Draft, SFTP extension | https://datatracker.ietf.org/doc/html/draft-ietf-secsh-filexfer-extensions | Revision -00, 18 January 2006; expired 22 July 2006 | `check-file-name` and `check-file-handle` requests; hash list (md5, sha1, sha224, sha256, sha384, sha512, crc32); start offset, length and block size; advertised as `check-file` in `supported2` |
| Bitvise SFTP extensions note | Vendor specification | https://bitvise.com/files/specs/sftp-bitvise-extensions.txt | Not read | Search snippet only (unverified): a `check-file-blocks` advertisement for block hashing |
| RFC 9110 HTTP Semantics | Standard | https://www.rfc-editor.org/rfc/rfc9110.html | June 2022, Standards Track (STD 97) | Section 14: a satisfiable single range is answered with 206 and `Content-Range`; a server may ignore `Range` and send 200 with the full representation; a failed `If-Range` gives the full current representation; 416 when no range can be satisfied |
| Microsoft SMB security enhancements | Vendor documentation | https://learn.microsoft.com/en-us/windows-server/storage/file-server/smb-security | Page updated 2025-07-22 | SMB Encryption set per share, per server or per mapped drive; with the default setting only SMB 3.x clients may connect; AES-GCM and AES-CCM encryption; AES-CMAC and AES-GMAC signing for SMB 3.x |
| SMBLibrary | Open-source library (C#) | https://github.com/TalAloni/SMBLibrary | Version 1.5.8.1 as pinned in `iTerminal.Infrastructure.csproj`; no release shown on the page | README: SMB 1.0, 2.0, 2.1 and 3.0 dialects; client-side signing and client-side encryption not stated |
| RFC 5280 X.509 certificate and CRL profile | Standard | https://www.rfc-editor.org/rfc/rfc5280.html | May 2008, Standards Track | Section 4.1.2.5: notBefore and notAfter bound the validity period, both inclusive; UTCTime through 2049, GeneralizedTime from 2050; notAfter 99991231235959Z for a certificate with no expiry. The later updates (6818, 8398, 8399, 9549, 9598) come from a search snippet only (unverified) |
| OpenSSH ssh_config(5) | Project man page | https://man.openbsd.org/ssh_config | Page footer: OpenBSD-current, 6 December 2026 | `Include` (glob patterns; relative paths resolve under `~/.ssh` in a user file; may sit in Host or Match blocks); Host and Match blocks; the first value obtained wins; `HostName`, `User`, `Port` (default 22), `IdentityFile` (default keys; agent-held identities also used) |
| RFC 8305 Happy Eyeballs Version 2 | Standard | https://www.rfc-editor.org/rfc/rfc8305.html | December 2017, Standards Track; obsoletes RFC 6555 | Resolution delay 50 ms; connection attempt delay 250 ms by default, kept between 100 ms and 2 s; IPv6 first; addresses sorted by RFC 6724 and interleaved by family |
| RFC 9987 Secure Shell (SSH) Agent Protocol | Standard | https://www.rfc-editor.org/rfc/rfc9987.html | May 2026, Standards Track | List, sign, add and remove keys; lock and unlock; extensions; the agent keeps the private keys and signs for the client; reached through a Unix socket or a Windows named pipe (found through `SSH_AUTH_SOCK` on Unix); forwarding optional |
| draft-ietf-sshm-ssh-agent | IETF working-group draft (the revision that became RFC 9987) | https://datatracker.ietf.org/doc/html/draft-ietf-sshm-ssh-agent | Revision -16, 19 February 2026 | The same operations as RFC 9987, read for the earlier wording |
| RFC 6349 Framework for TCP Throughput Testing | Informational RFC | https://www.rfc-editor.org/rfc/rfc6349.html | August 2011, Informational | Bottleneck bandwidth, round-trip time, window size and path MTU; the test host is both client and server; metrics are transfer time ratio, TCP efficiency and buffer delay |

**Protocols**

8. **Server-side hash of a remote file (SFTP `check-file`).** Missing: an SSH drive cannot ask the server for the hash of a file, so the checksum of a remote file means downloading it. Fits `SshFileSystemService` (a hash request on the SFTP channel, falling back to reading the file when the server refuses), with the local `ChecksumService` and `HashManifest` unchanged. Seen in: SFTP check-file extension (verified: `check-file-name` and `check-file-handle` requests take a hash list, an offset, a length and a block size, and are advertised in `supported2`; the draft dates from January 2006 and expired in July 2006, so current server support is unverified); Bitvise SFTP extensions (unverified: search snippet only). Not found: `check-file`, `CheckFile`, `md5-hash`, `remote checksum`, `sha256sum`, `md5sum` in the layers above (the hits are local checksum and manifest code).

9. **SMB signing and encryption settings.** Missing: the SMB drive sets neither signing nor encryption. It connects through SMBLibrary 1.5.8.1 (`SMB2Client`) and reads the dialect only to show it (`SmbVersionOf`). A user cannot require encryption for a share or refuse an unencrypted server, and the drive cannot show whether a connection is signed or encrypted. Fits `SmbFileSystemService` (connect and login), `SmbListing` (already carries the dialect, so it could carry the protection state) and the SMB profile in `SettingsNetworkTabPage`. Seen in: Microsoft SMB security enhancements (verified: encryption is set per share, per server or per mapped drive; with the default setting only SMB 3.x clients may connect; AES-GCM and AES-CCM encryption; signing for SMB 3.x uses AES-CMAC or AES-GMAC); SMBLibrary (verified: dialects SMB 1.0 to 3.0; unverified: whether the library can sign or encrypt on the client side, because its README does not say). Not found: `Signing`, `RequireEncryption`, `SecurityMode`, `SMB3`, `Smb2` in the layers above (the signing hits are the cloud request signers and the code-signing service).

10. **SSH agent authentication (RFC 9987).** Missing: SSH login uses only a password or a key file. `SshAuthMethod` has the values `Password` and `PrivateKey`, and `BuildAuthenticationMethods` adds only those two. A key that the user's agent holds, including a passphrase-protected key loaded into the agent, cannot be used. Fits `SshAuthMethod` (a new `Agent` value), `SshFileSystemService.BuildAuthenticationMethods` (an agent-backed method if the SSH library can sign through an agent; otherwise a small agent client that speaks to the socket named by `SSH_AUTH_SOCK` or to the Windows named pipe), and `NetworkConnectionProfile`, which stores no secret for this method because the agent keeps the key. Seen in: RFC 9987 (verified: list, sign, add, remove, lock and unlock; the agent signs without giving out the private key; the transport is a Unix socket or a Windows named pipe); draft-ietf-sshm-ssh-agent (verified: revision -16 of the same protocol). Unverified: whether the SSH library used by the drive can take an agent. Not found: `SSH_AUTH_SOCK`, `ssh-agent`, `AgentClient`, `pageant`; `SshAuthMethod` holds two values only.

**Transfer resilience**

11. **HTTP range requests for resumed downloads.** Missing: a download that breaks starts again from byte zero. No request in the drives sends a `Range` header. The `Content-Range` in the source belongs to the chunked upload sessions of OneDrive and Google Drive, which is not a resume of a download. Fits `HttpFileSystemServiceBase` (the cloud drives) and `WebDavFileSystemService` (GET), with the partial bytes kept in a temporary file. The request would carry `Range: bytes=<offset>-` and an `If-Range` with the strong ETag or Last-Modified value from the first response; a 206 continues the file, and a 200 or a failed validator starts it again. Seen in: RFC 9110 section 14 (verified: a satisfiable single range gets 206 with `Content-Range`; a server may ignore `Range` and send 200 with the full representation; a failed `If-Range` gets the full current representation; 416 when no range can be satisfied). The resume gap is also item 15 in `Documentation/mc-parity.md`. Not found: `Range`, `RangeHeaderValue`, `If-Range`, `PartialContent`, `206`, `StartOffset`, `ResumePosition`, `resume`, `REST` in the layers above (the `Seek` hits are stream classes that throw `NotSupportedException`). FTP (`REST`) and SFTP seeks are not checked here.

**TLS**

12. **Certificate expiry and validity report on connection.** Partly present: `iConsole/Certificates` (`CertificateInfo.ValidityAt` and `CertificateValidity.Expired`, which the certificate viewer uses) can say whether a certificate is inside its validity period, but no connection uses it. Missing: FTPS (`FtpFileSystemService.CreateClientFactory`) accepts a certificate that fails the normal check on first use and pins its SHA-256, without saying that it has expired or is not yet valid; WebDAV uses the default HTTPS check and gives no message about the dates. Fits `FtpFileSystemService` (the `ValidateCertificate` handler), `WebDavFileSystemService` and `HttpFileSystemServiceBase`, with a footer line that names the `notAfter` date. Seen in: RFC 5280 section 4.1.2.5 (verified: notBefore and notAfter bound the validity period, both inclusive; dates are UTCTime through 2049 and GeneralizedTime from 2050). Unverified: the later updates to RFC 5280 (search snippet only). Not found: `NotAfter`, `X509Chain`, `ServerCertificateCustomValidation`, `ValidationCallback`, `CertificateExpir` in the layers above (the `NotAfter` hit in `SignatureService` reads code-signing certificates from the store; the FTPS hit reads only a fingerprint).

**Connections**

13. **Import of the SSH client configuration (`~/.ssh/config`).** Missing: `~/.ssh/config` and its `Include` files are not read, so a host alias with its `HostName`, `User`, `Port` and `IdentityFile` has to be typed again as a profile. Fits `NetworkProfileService` (an importer that offers `NetworkConnectionProfile` rows for the user to accept, taking only the host, user, port and key file path). A passphrase stays in the vault, never in the imported file, and the importer reads only the files the user picks. Seen in: OpenSSH ssh_config(5) (verified: `Include` loads more files and may sit in Host or Match blocks; the first value obtained wins; `HostName`, `User`, `Port` (default 22) and `IdentityFile` (default keys, agent identities also used)). Not found: `ssh_config`, `.ssh/config`, `IdentityFile`, `SshConfig` in the layers above; the hits are the syntax highlighter's keyword list and the `.sshconfig` file type, which read nothing.

14. **Happy Eyeballs connection setup (RFC 8305).** Missing in the repository's own connection code: no address-family ordering and no staggered attempts. The network code connects to one address at a time (`NetworkDiscoveryService` probes each address; `NetworkToolService` connects to a whois server by name). Unverified: whether the SSH, FTP, SMB and HTTP libraries already race addresses, which this survey did not check. Fits a shared connect helper in `iTerminal.Infrastructure/Services/NetworkTools/`, used first by the port checks and discovery, and the drives only where a library accepts a socket or an address list. Seen in: RFC 8305 (verified: resolution delay 50 ms; connection attempt delay 250 ms by default, kept between 100 ms and 2 s; IPv6 first; addresses sorted by RFC 6724 and interleaved by family). Not found: `HappyEyeballs`, `Happy Eyeballs`, `ConnectTimeout` in the layers above; `ConnectAsync` takes the single address its caller passes; `AddressFamily` only labels addresses and filters discovery by family.

**Diagnostics**

15. **TCP throughput test to a host the user runs (RFC 6349).** Partly present: the performance benchmark measures loopback throughput (`NetworkProbes`, "Loopback throughput"), which does not cross a network path. `NetworkToolService` has no throughput kind (`NetworkToolKind`: Ping, Traceroute, DnsLookup, ReverseDns, Whois, PortCheck, HttpHeaders, Scan). Missing: a measure across a real path to a peer the user names and runs. The RFC's test host is both client and server and loads the path at its bottleneck rate, so the tool would need a peer the user controls, a warning before the run, and one named host per run, never a list. Fits `NetworkToolService` as a new `NetworkToolKind`, with the target checked by `NetworkToolTargets`. Seen in: RFC 6349 (verified: the measured variables are bottleneck bandwidth, round-trip time, window size and path MTU; the metrics are transfer time ratio, TCP efficiency and buffer delay; Informational, August 2011). Not found: `throughput`, `iperf`, `speed test`, `bandwidth` in `iTerminal.Application/Services/NetworkTools/`, `iTerminal.Infrastructure/Services/NetworkTools/` and `iTerminal.Presentation/Dialogs/NetworkTools/`.

**Suggested order**

1. Resumed HTTP downloads (item 11): the largest everyday gap for big files on the cloud and WebDAV drives, and it closes the resume gap in `mc-parity.md`.
2. SSH agent authentication (item 10): no key path or typed passphrase for SSH users; settle the library question first.
3. Certificate expiry report on connection (item 12): partly present already, so the cost is small.
4. SSH configuration import (item 13): saves typing for existing SSH users and touches no secret.
5. SMB signing and encryption (item 9): matters for sensitive shares, but depends on what SMBLibrary can do.
6. Happy Eyeballs (item 14): measure first whether the libraries already do it.
7. Throughput test to a user-run peer (item 15): a useful diagnostic, but it needs a peer.
8. Server-side hash (item 8): the draft expired in 2006, so current server support is the first thing to check.

**Candidates already covered**

- Keep-alive and automatic reconnect for SSH and FTP: item 5 of Survey 1, now built (see the status below).
- Jump hosts and port forwarding: item 2. Proxies: item 4. Wake-on-LAN: item 1. mDNS and DNS-SD: item 6. Rsync-style delta transfer: item 7.
- Transfer resume for remote copies: the gap in `mc-parity.md` item 15, now made specific for HTTP as item 11.
- WebDAV certificate checks: the expiry half is item 12. Pinning is absent from `WebDavFileSystemService`, which uses the default check.
- Ping, traceroute, DNS lookup, whois, port check, HTTP headers and subnet discovery: already present (the table at the top).

**Candidates considered and not added**

- Bitvise SFTP extensions and an older md5-hash proposal by R. Kettlewell: not read beyond a search snippet; the IETF draft (item 8) is the source used.
- draft-miller-ssh-agent: superseded by the working-group draft and by RFC 9987, which are used.
- RFC 7233 (range requests): obsoleted by RFC 9110, which is used.
- Microsoft's SMB signing overview and the Windows 11 default for outbound SMB encryption: search snippets only, unverified, so not used.
- RFC 9608 (a notAfter value for certificates with no expiry): a detail of RFC 5280 covered in item 12, not a feature of its own.
- HTTP/2, compression, cookies and auth schemes for HTTP drives, and parallel streams for copies: not searched in this survey; left for a later one.

#### Status after the pull of 2026-12-11

- Item 5 (keep-alive and automatic reconnect for SSH and FTP) moved from Missing to **Have**. `SshFileSystemService.KeepAliveInterval` (30 s) is set on the SSH and SCP clients; `EnsureConnected` reopens a lost session before a command, and `Read` runs a read again once after a lost session, while a copy, move or delete is never retried. `FtpFileSystemService.ApplyKeepAlive` sends a NOOP every 60 s and reconnects a lost control connection (`FtpSelfConnectMode.OnConnectionLost`). Commit 840cc7fc (2026-12-04) added this after the surveyed commit a366516a (2026-12-03). The "Suggested order" list in the header still ranks item 5 first; it is built now.
- Items 1, 2, 3, 4, 6 and 7 were searched again across all layers on this date. Their statuses are unchanged: items 1, 2, 4, 6 and 7 Missing, and item 3 Partly present, because the source still has no address-change event.

#### Survey 3: Remote protocol extensions, HTTP versions and integrity, TLS details, SSH connection sharing, and captive portals

Topics: OpenSSH's SFTP extensions (free-space query, POSIX rename, hard link), FTP restart with REST, HTTP/2 for WebDAV and cloud drives, the Repr-Digest integrity fields on HTTP downloads, the TLS session details of a host the user names, SSH connection sharing, and captive portal detection. Date: 2026-12-24. Basis: official docs (RFCs, a project's protocol document and man page, Microsoft's API reference), not run-time behaviour; items that rest on a search snippet, or on a document not read in full, are marked unverified. Source searched: branch `docs/research-network-features`, commit `dc1afac0` (the same commit as `main`). "Not found" means a case-insensitive `*.cs` grep, with test paths left out, of `iConsole/`, `iTerminal.Application/`, `iTerminal.Presentation/` and `iTerminal.Infrastructure/` found no match for the listed terms.

Research table:

| Candidate | Kind | Official link | Version and date | Features verified |
| --- | --- | --- | --- | --- |
| OpenSSH SFTP protocol extensions (PROTOCOL) | Project protocol document | https://github.com/openssh/openssh-portable/blob/master/PROTOCOL | Current upstream file, read 2026-12-24, no release number | statvfs@openssh.com and fstatvfs@openssh.com (advertised as version 2): block size, total, free and user-free block counts, inode counts, flags; posix-rename@openssh.com (version 1); hardlink@openssh.com (version 1) |
| RFC 3659 Extensions to FTP | Standard | https://www.rfc-editor.org/rfc/rfc3659 | March 2007, Proposed Standard; updates RFC 959 | REST sets a byte offset for the next RETR or STOR only; valid in STREAM mode; 350 reply; zero disables it |
| draft-ietf-secsh-filexfer-02 (SFTP) | Internet-Draft, expired | https://datatracker.ietf.org/doc/html/draft-ietf-secsh-filexfer-02 | October 2001; expired April 2002; no standing | READ and WRITE carry a 64-bit offset and an opaque handle; APPEND and TRUNC open flags. Read for the offset only; the revision OpenSSH implements was not read |
| RFC 9113 HTTP/2 | Standard | https://www.rfc-editor.org/rfc/rfc9113 | June 2022, Standards Track; replaces RFC 7540 and 8740 | Binary framing; concurrent streams on one connection; compressed header fields; h2 over TLS by ALPN; h2c deprecated |
| .NET HttpClient.DefaultRequestVersion | Platform API | https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httpclient.defaultrequestversion | Page updated 2026-12-09, net-11.0 | Default is HTTP/1.1; applies to the convenience methods, not to SendAsync, where the request's own Version applies |
| .NET HttpClient.DefaultVersionPolicy | Platform API | https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httpclient.defaultversionpolicy | Search snippet only | Unverified: RequestVersionOrLower is the default, negotiating through ALPN and falling back to HTTP/1.1 |
| RFC 9530 Digest Fields | Standard | https://www.rfc-editor.org/rfc/rfc9530 | February 2024, Standards Track; obsoletes RFC 3230 | Content-Digest covers the content as transferred; Repr-Digest covers the selected representation; Want-Repr-Digest; sha-256 and sha-512 active, md5 and sha deprecated; recipients may ignore digests and leave mismatch handling to local policy |
| .NET SslStream.NegotiatedCipherSuite | Platform API | https://learn.microsoft.com/en-us/dotnet/api/system.net.security.sslstream.negotiatedciphersuite | Page updated 2026-07-01, net-11.0 | Available only after a successful AuthenticateAsClient or AuthenticateAsServer; throws before that or after a failure; not CLS-compliant; replaces the older cipher and hash properties |
| .NET SslStream.SslProtocol | Platform API | https://learn.microsoft.com/dotnet/api/system.net.security.sslstream.sslprotocol | Search snippet only | Unverified: the protocol is the one both sides support |
| ssh_config(5), ControlMaster, ControlPath, ControlPersist | Project man page | https://man.openbsd.org/ssh_config | OpenBSD-current, page dated 2026-12-23 | ControlMaster no, yes, ask, auto, autoask; ControlPath tokens such as %C and advice to keep the socket in a directory others cannot write; ControlPersist no, yes, or an idle time |
| RFC 8908 Captive Portal API | Standard | https://www.rfc-editor.org/rfc/rfc8908 | September 2020, Proposed Standard | JSON status with a required captive flag; optional portal URL, venue URL, extendable flag, remaining time or bytes; media type application/captive+json; HTTPS required, with the certificate checked against the host name |
| RFC 8910 Captive-Portal Identification in DHCP and Router Advertisements | Standard | https://www.rfc-editor.org/rfc/rfc8910 | September 2020, Proposed Standard | The API URI comes through DHCPv4 option 114, DHCPv6 option 103 or the IPv6 Router Advertisement option 37; a special URI says that no portal exists |

**Protocols**

16. **SFTP free-space query and the OpenSSH rename and hard-link extensions.** Missing: an SSH drive cannot report the free space of a remote folder, so a copy to an SSH host gets no space check before it starts. `IFreeSpaceFileSystem` is implemented by `FileSystemService` only (three files mention it: the interface, `TransferSpaceGuard` and `FileSystemService`). Fits `SshFileSystemService`, which would implement `IFreeSpaceFileSystem` with a `statvfs@openssh.com` request when the server advertises it and no answer otherwise, so `TransferSpaceGuard` needs no change. The rename and hard-link extensions would add a POSIX rename and a hard link where the standard rename does not reach. Seen in: OpenSSH PROTOCOL (verified: statvfs and fstatvfs return the block size, the total, free and user-free block counts, the inode counts and the flags; advertised as version 2; posix-rename and hardlink are at version 1; a client must check the advertised version first). Unverified: whether the SSH library used by the drive can send an extended request (not checked). Not found: `statvfs`, `StatVfs`, `posix-rename`, `hardlink@`.

17. **Resume of FTP transfers with REST.** Missing: a broken FTP download or upload starts again from byte zero; nothing sends REST or passes an offset. Fits `FtpFileSystemService`: a download keeps its partial bytes in a temporary file, and a later attempt sends REST with that offset and reads on, falling back to a full transfer when the server does not answer 350. It is the FTP counterpart of item 11. Seen in: RFC 3659 section 5.3 (verified: REST sets the byte offset for the next RETR or STOR only, must be the last command before it, is valid in STREAM mode, and zero disables it). Unverified: whether the FTP library in use exposes an offset for a read or a write (not checked); the SFTP offset comes from the expired 2001 draft, so the current SFTP revision needs reading before any SFTP resume is built. Not found: `REST`, `ContentOffset`, `OpenAppend`, `AppendFile`, `ResumePosition`. The word "resume" matches only the task pause and resume in `iConsole/Tasks/` (`PauseGate`), which is not a transfer resume.

**HTTP**

18. **HTTP/2 for WebDAV and cloud drives.** Missing: the drives' HTTP clients use the default version, HTTP/1.1; nothing sets a version. `WebDavFileSystemService` builds its `HttpClientHandler` with `PreAuthenticate` and no version (`WebDavFileSystemService.cs`, around line 62), and `HttpFileSystemServiceBase` takes its handler from the constructor. Fits both: the version belongs on each `HttpRequestMessage` (a `DefaultRequestVersion` would not reach `SendAsync`), with a version policy that negotiates HTTP/2 over TLS through ALPN and falls back to HTTP/1.1. Seen in: RFC 9113 (verified: concurrent streams over one connection, binary framing, compressed headers, h2 over TLS through ALPN, h2c deprecated); .NET `DefaultRequestVersion` (verified: HTTP/1.1 by default, and it does not apply to `SendAsync`). Unverified: the `DefaultVersionPolicy` default and fallback (search snippet only). Not checked: whether a WebDAV server or a cloud API serves HTTP/2, which is the server's choice. Not found: `HttpVersion`, `DefaultRequestVersion`, `VersionPolicy`, `RequestVersion`, `HTTP/2`, `Http2`.

**Integrity**

19. **Repr-Digest check on HTTP downloads.** Missing: a file downloaded over HTTP or WebDAV is never compared with a digest the server sent. The local hash exists (`ChecksumService` in `iTerminal.Application/Services/Checksums/`), but no response field is read. Fits `HttpFileSystemServiceBase` and `WebDavFileSystemService` on the GET path: read `Repr-Digest` or `Content-Digest` from the response, hash the saved bytes with a sha-256 or sha-512 algorithm the server names, and report a mismatch in the footer rather than keep the file silently. The RFC leaves the response to a mismatch to local policy, so the choice is the app's. Seen in: RFC 9530 (verified: Content-Digest and Repr-Digest; Want-Repr-Digest; sha-256 and sha-512 active; md5 and sha deprecated; recipients may ignore digests). Not checked: which servers send these fields. Not found: `Repr-Digest`, `Content-Digest`, `Want-Digest`, `Want-Repr-Digest`.

**TLS**

20. **TLS session details for a host the user names.** Missing: no code reports the TLS version or the cipher suite of a connection. The two `SslStream` users, `Pop3Client` (`iTerminal.Application/Services/Mail/`) and `LdapDirectoryClient` (`iTerminal.Infrastructure/Services/Mail/`), do not show the negotiated values. Fits `NetworkToolService` as a new `NetworkToolKind`, next to `HttpHeaders`, which already probes one named host; the host would be checked by `NetworkToolTargets`, and the result would show the protocol, the cipher suite and the certificate's dates from the existing certificate viewer. Seen in: .NET `SslStream.NegotiatedCipherSuite` (verified: type `TlsCipherSuite`; available only after a successful authentication; an `InvalidOperationException` before that or after a failure; not CLS-compliant). Unverified: `SslProtocol` (search snippet only). Not found: `NegotiatedCipherSuite`, `SslProtocol`, `CipherSuite`.

**Connections**

21. **SSH connection sharing (ControlMaster, ControlPath, ControlPersist).** Missing: each SSH drive opens its own client (`new SshClient` at `SshFileSystemService.cs` line 60, `new ScpClient` at line 164), so every drive and every SCP copy makes its own connection and key exchange. OpenSSH's sharing works through the external `ssh` program and a control socket, which the code does not use, so the choice of library or process is a design decision before any build. If an external `ssh` is used, it is a system program: it would be found on the PATH and not downloaded, following the `SystemToolRuntimeDependency` pattern in `runtime-dependencies.md`. Seen in: ssh_config(5) (verified: ControlMaster values; ControlPath tokens and the advice to keep the socket in a directory others cannot write; ControlPersist keeps the master for an idle time after the last client). Unverified: whether the SSH library can share a connection (not checked). Not found: `ControlMaster`, `ControlPersist`, `ControlPath`. The only hit is the keyword list of the syntax highlighter (`iConsole/Helper/SyntaxHighlighter.cs`).

22. **Captive portal detection.** Missing: the Online indicator cannot tell a captive portal from the internet. `InternetConnectivityJob` treats a completed TCP handshake to 1.1.1.1:443 or 8.8.8.8:53 as online (`Endpoints`, line 19, with a 3 s timeout). That is an inference from the probe, not from a source: a portal that answers the handshake would read as online. Fits `InternetConnectivityJob` (it would read the API URI from DHCP or the router advertisement, if the platform exposes it, and query the RFC 8908 status over HTTPS) and `InternetConnectivityService` (a third state, "behind a portal", for the Online indicator). Seen in: RFC 8908 (verified: JSON status with the required captive flag; optional portal and venue URLs, extendable flag, remaining time or bytes; `application/captive+json`; HTTPS only); RFC 8910 (verified: the API URI through DHCPv4 option 114, DHCPv6 option 103 or the IPv6 Router Advertisement option 37; a special URI says that no portal exists). Unverified: whether the platform exposes the DHCP-supplied URI (not searched). Not found: `captive`, `portal`, `RFC 8908`, `msftconnecttest`, `generate_204`.

**Suggested order**

1. FTP resume with REST (item 17): a broken upload or download restarts from zero today, and it closes the FTP half of the resume gap in item 11.
2. SFTP free-space query (item 16): a copy to a remote host with a full disk fails only at the end.
3. HTTP/2 (item 18): a small setting change, but measure it on a real WebDAV server before keeping it.
4. Captive portal detection (item 22): the Online indicator can say "online" behind a portal; confirm the platform exposes the DHCP URI first.
5. TLS session details (item 20): one new `NetworkToolKind` for a host the user names.
6. Repr-Digest check (item 19): useful only where the server sends the field, so check the target servers first.
7. SSH connection sharing (item 21): needs a design decision on the external `ssh` process before any work.

**Candidates already covered**

- Keep-alive and reconnect for SSH and FTP: item 5 (Have).
- Resume of HTTP downloads: item 11. SFTP check-file hash: item 8. Certificate expiry: item 12. Happy Eyeballs: item 14. Throughput test: item 15. SSH agent and SSH config import: items 10 and 13.
- Retry with `Retry-After` for the cloud drives: present in `HttpFileSystemServiceBase` (the `RetryAfter` handling near line 120); not a new item.
- Digest and NTLM sign-in for WebDAV: the `HttpClientHandler` negotiates the scheme for the WebDAV drive; see `panels-and-drives.md`.
- Bandwidth limit for remote copies: the gap listed in `Documentation/mc-parity.md` (item 15 there), not repeated.

**Candidates considered and not added**

- RFC 7616 (HTTP Digest): the handler already negotiates it (see above); the RFC was read only from a search result.
- NFSv4.1 (RFC 8881), SMB multichannel and DNS over HTTPS: not searched in this survey; left for a later one.
- A host or port sweep beyond the existing discovery probes: not proposed, to keep the network features to the user's own hosts.
- `UdpNtpService` (`iTerminal.Infrastructure/Services/NetworkTime/`) already sends an NTP query; it is present, not a candidate.

#### Status after the pull of 2026-12-24

- Item 5 (keep-alive and reconnect) is still **Have**: `KeepAliveInterval` is set in `SshFileSystemService.cs` (line 26) and `FtpFileSystemService.cs` (line 35).
- Items 1, 2, 3, 4, 6, 7, 9, 13 and 14 are still Missing. The terms of the earlier surveys find nothing, except the syntax highlighter's keyword lists (`ProxyJump`, `ssh_config`, `ConnectTimeout`), which are not features. Item 3 is Missing rather than Partly present: the line of 2026-12-11 above that calls item 3 partly present reads as item 6, which is the one with the address-change event.
- Item 8 is still Missing: the `check-file`, `md5sum` and `sha256sum` hits are the local checksum code and its parsers of checksum lists.
- Item 11 is still Missing: no `RangeHeaderValue`, `If-Range` or 206 handling exists.
- Item 10: the `SshAuthMethod` enum (still `Password` and `PrivateKey`) moved from `iTerminal.Application` to `iTerminal.Domain/Model/Network/SshAuthMethod.cs`. Status unchanged.
- Item 12: `CertificateInfo` and its `ValidityAt` moved from `iConsole/Certificates` to `iTerminal.Application.Formats/Certificates/CertificateInfo.cs` (`ValidityAt` at line 34). Status unchanged, Partly present; the location in the survey text is out of date.
- Item 15: the only throughput probe is still the loopback benchmark (`NetworkProbes`, "Loopback throughput"), so Partly present, as before.

#### Survey 4: WebDAV quota and locking, conditional writes, resumable uploads, SSH authentication, DNS over HTTPS and content codings

Topics: WebDAV quota properties and locking, the If-Match precondition for overwrites, resumable upload protocols, SSH keyboard-interactive and certificate authentication, DNS over HTTPS for the DNS lookup tool, and HTTP content codings for the HTTP drives. Date: 2026-12-24. Basis: official docs (RFCs, a protocol document on GitHub, a man page and a library's API reference), not run-time behaviour. The IETF draft and the library page were read as a fetched summary; the OpenSSH certificate protocol file could not be fetched, so its item is unverified. Source searched: branch `docs/research-network-features`, cut from `main` at commit `ecd1c8c3`; a case-insensitive `*.cs` grep, test paths left out, of `iConsole/`, `iTerminal.Application/`, `iTerminal.Presentation/`, `iTerminal.Infrastructure/`, `iTerminal.Domain/` and `iTerminal.Composition/`, with `iTerminal.Application.Formats/` and `iTerminal.Security/` added for the certificate item. "Not found" means that grep found no match for the terms listed per item. Hits in the syntax highlighter's keyword lists and in C# `lock` statements are not features.

Research table:

| Candidate | Kind | Official link | Version and date | Features verified |
| --- | --- | --- | --- | --- |
| RFC 4331 Quota and Size Properties for WebDAV Collections | Standard | https://www.rfc-editor.org/rfc/rfc4331 | February 2006, Standards Track | DAV:quota-available-bytes (live) and DAV:quota-used-bytes (computed); required on collections, optional elsewhere; neither can be written; the available-bytes property may be left out when no quota applies |
| RFC 4918 HTTP Extensions for WebDAV | Standard | https://www.rfc-editor.org/rfc/rfc4918 | June 2007 (search snippet), Standards Track; obsoletes RFC 2518 | Section 6 locking, 6.1 lock model, 6.2 exclusive and shared locks, 6.5 lock tokens, 6.6 timeouts; 10.4 If header; 10.5 Lock-Token header; 18.2 class 2 requires LOCK, supportedlock, lockdiscovery, Time-Out and Lock-Token |
| RFC 9110 HTTP Semantics | Standard | https://www.rfc-editor.org/rfc/rfc9110 | June 2022, Internet Standard (STD 97) | 13.1.1 If-Match: strong comparison, the wildcard, evaluated before the method; 15.5.13 412 when the condition is false; 8.4.1 gzip, deflate and compress, with x-gzip and x-compress as legacy names; 12.5.3 Accept-Encoding: q-values, zero means not acceptable, identity, 415 for a coding the server cannot apply |
| tus resumable upload protocol 1.0.0 | Open protocol | https://github.com/tus/tus-resumable-upload-protocol/blob/main/protocol.md | Version 1.0.0, dated 2016-03-25 in the file | HEAD reads Upload-Offset; PATCH with application/offset+octet-stream returns 204 and the new offset; Creation (POST with Upload-Length, 201 and Location); Termination (DELETE); Checksum (Upload-Checksum, sha1 required, 460 on mismatch) |
| draft-ietf-httpbis-resumable-upload | Internet-Draft | https://datatracker.ietf.org/doc/draft-ietf-httpbis-resumable-upload/ | Fetched summary gives a revision and date, not checked; still a draft, not an RFC | Unverified: same offset approach as tus; the full text was not read |
| RFC 4256 Generic Message Exchange Authentication for SSH | Standard | https://www.rfc-editor.org/rfc/rfc4256 | January 2006, Standards Track | USERAUTH_INFO_REQUEST and USERAUTH_INFO_RESPONSE; each prompt has an echo flag, and input is masked when the client cannot honour it; one request pending at a time; no special client code |
| SSH.NET API reference, KeyboardInteractiveAuthenticationMethod | Library API reference | https://sshnet.github.io/SSH.NET/api/Renci.SshNet.KeyboardInteractiveAuthenticationMethod.html | Page shows no version; the pinned package is 2026.0.1 in `iTerminal.Infrastructure.csproj` | Derives from AuthenticationMethod; constructor takes the username; AuthenticationPrompt event carries the prompts |
| ssh-keygen(1) | Project man page | https://man.openbsd.org/ssh-keygen | OpenBSD-current, page dated 2026-12-22 | -s signs a key with a CA key; -I key identity; -n principals; -V validity window; -h host certificate; output named with -cert.pub |
| OpenSSH PROTOCOL.certkeys | Project protocol document | https://github.com/openssh/openssh-portable/blob/master/PROTOCOL.certkeys | Not read: the fetch returned 404 on GitHub, on a raw address and on the OpenBSD repository | Unverified: search snippet only, user and host certificate types, key types ending in -cert-v01@openssh.com |
| RFC 8484 DNS Queries over HTTPS (DoH) | Standard | https://www.rfc-editor.org/rfc/rfc8484 | October 2018, Standards Track | Servers must implement GET and POST; GET carries the query in a dns parameter, base64url without padding; media type application/dns-message; HTTP/2 the recommended minimum; DNS ID set to 0 |

**WebDAV**

23. **WebDAV free space and quota (RFC 4331).** Missing: the WebDAV drive returns an empty free-space text (`GetAvailableDiskSpace` returns `string.Empty`, `WebDavFileSystemService.cs` line 75), and its PROPFIND asks only for the resource type, content length and last-modified time (`PropFindBody`, lines 36 to 40), so no quota property is read. Fits `WebDavFileSystemService`: request `DAV:quota-available-bytes` on the target collection and implement `IFreeSpaceFileSystem`, so `TransferSpaceGuard` can check a copy to a WebDAV target before it starts, as it does for local folders. A server with no quota may omit the property, so a missing value must mean "unknown", not "no limit". Seen in: RFC 4331 (verified: the available-bytes property is live and the used-bytes property is computed; both are required on collections; a client cannot write either; the server may leave out the available bytes when no quota applies). Not found: `quota`, `quota-available-bytes`, `quota-used-bytes`, `IFreeSpaceFileSystem` in the WebDAV service; the interface's only implementer is `FileSystemService`.

24. **WebDAV locking (class 2).** Missing: the WebDAV drive sends no `LOCK` or `UNLOCK`, reads no compliance class from the `DAV` header, and sends no `Lock-Token` or `If` header, so a save-back to a remote resource cannot take a lock that another WebDAV client would respect. Fits `WebDavFileSystemService`: a lock before an edit that is saved back to the resource, an unlock when the edit ends, and a timeout refresh while it stays open; the lock token is kept in memory and never put in a URL. Seen in: RFC 4918 section 6, 6.1 and 6.2 (verified: locking, the lock model, and exclusive and shared scopes), 6.5 and 6.6 (the lock token is opaque; the server sets the timeout), 10.4 and 10.5 (the If and Lock-Token headers), 18.2 (verified: class 2 requires LOCK, supportedlock, lockdiscovery, Time-Out and Lock-Token; UNLOCK is not named in 18.2). Not found: `LOCK`, `UNLOCK`, `Lock-Token`, `lockdiscovery`, `supportedlock`, `Time-Out` in the WebDAV service; the `lock` hits are C# keywords and `lock` statements.

**Writes and uploads**

25. **Conditional overwrite with If-Match (RFC 9110).** Missing: no drive sends `If-Match` with a write. The WebDAV service does not request `getetag` (its PROPFIND body lists three properties), so it has no entity tag to send. The one `If-Match` hit is the Azure Blob request signature's canonical string, not a condition. Fits `WebDavFileSystemService`: read `getetag` with the listing, send `If-Match` on PUT and DELETE, and report a 412 as "changed on the server since you read it". `HttpFileSystemServiceBase` would follow for drives whose server gives a strong entity tag; cloud drives with their own revision identifiers need their own check. Seen in: RFC 9110 section 13.1.1 (verified: the comparison is strong; the wildcard matches any current representation; the server evaluates the condition before the method; a false condition gives 412, section 15.5.13; for unsafe methods a 412 is preferred when the change may already be applied). Not found: `If-Match`, `IfMatch`, `getetag` in the WebDAV and HTTP services.

26. **Resumable uploads (tus and the IETF resumable upload draft).** Missing: an upload that breaks starts again from byte zero. No request sends or reads `Upload-Offset`, `Upload-Length` or `Tus-Resumable`. The cloud drives start their own upload sessions (`OneDriveFileSystemService`, `DropboxFileSystemService`); this survey did not check whether they resume one. Fits `WebDavFileSystemService` only for a server that advertises the protocol, found by an OPTIONS probe, so a plain WebDAV server keeps the single PUT. It is the upload counterpart of item 11. Seen in: tus protocol 1.0.0 (verified: HEAD reads the offset; PATCH with application/offset+octet-stream returns 204 with the new offset; creation by POST with Upload-Length or a deferred length; termination by DELETE; a checksum header with sha1 required and 460 on mismatch). draft-ietf-httpbis-resumable-upload (unverified: a fetched summary says it is still an Internet-Draft; its revision and date were not checked). Not found: `Upload-Offset`, `Upload-Length`, `Tus-Resumable`, `Upload-Checksum`, `tus` in the layers above; the `upload session` hits are the cloud drives' session code.

**SSH authentication**

27. **SSH keyboard-interactive authentication (RFC 4256).** Missing: `SshAuthMethod` has two values, `Password` and `PrivateKey` (`iTerminal.Domain/Model/Network/SshAuthMethod.cs`), and `BuildAuthenticationMethods` (`SshFileSystemService.cs` line 145) adds only those two. A server that accepts only keyboard-interactive login, such as a PAM-driven login with a one-time code, cannot be reached. Fits `SshAuthMethod` (a new value), `SshFileSystemService.BuildAuthenticationMethods` (a method whose prompt event is answered through a dialog), and `NetworkConnectionProfile`. A one-time code is typed at each connection and never stored; a password for this method is stored in the vault only when the user saves it. Seen in: RFC 4256 (verified: a method for answers typed on the keyboard that needs no client code; the server sends prompts with an echo flag per prompt and waits for the answer before it sends another request). SSH.NET API reference (verified: the class derives from AuthenticationMethod, its constructor takes the username, and an AuthenticationPrompt event carries the prompts; the page shows no version, and the pinned package is 2026.0.1). Not found: `KeyboardInteractive`, `keyboard-interactive`, `AuthenticationPrompt` in the layers above.

28. **SSH certificate authentication (OpenSSH certificates).** Missing: the private-key method loads only the key file (`PrivateKeyAuthenticationMethod` with `PrivateKeyFile`, `SshFileSystemService.cs` line 150). No certificate file (the `-cert.pub` file that `ssh-keygen -s` writes) is read, so a key signed by the user's certificate authority cannot be used alone. Fits `SshFileSystemService.BuildAuthenticationMethods` and `NetworkConnectionProfile`, with a certificate file path next to the key path; a path is not a secret, and the key passphrase stays in the vault. Whether SSH.NET presents a certificate is unverified. Seen in: ssh-keygen(1) (verified: -s signs with a CA key, -I names the identity, -n the principals, -V the validity window, -h makes a host certificate, and the output is named with -cert.pub). OpenSSH PROTOCOL.certkeys (unverified: not read, the search snippet names the certificate types). Not found: `CertificateFile`, `-cert.pub`, `IdentityCertificate`; the only `CertificateFile` hit is the syntax highlighter's keyword list.

**Diagnostics**

29. **DNS over HTTPS for the DNS lookup tool (RFC 8484).** Missing: the DNS lookup and the reverse lookup use the system resolver only (`Dns.GetHostEntryAsync` in `NetworkToolService.cs`, lines 146, 167 and 420), so a lookup cannot go through an encrypted resolver the user chooses. Fits `NetworkToolService` as an option for the DNS kind, with the resolver URL a setting the user enters (no default third-party resolver), and a line in the result that names the resolver used, because every looked-up name is sent to that server. Seen in: RFC 8484 (verified: servers must implement GET and POST; the GET form carries the query in a dns parameter in base64url without padding; media type application/dns-message; HTTP/2 is the recommended minimum; the DNS ID is set to 0). Not found: `dns-message`, `DnsOverHttps`, `DoH`, `application/dns` in the layers above.

**HTTP**

30. **HTTP content codings for the HTTP drives (RFC 9110).** Missing: the cloud and WebDAV HTTP clients set no `AutomaticDecompression`, so they send no `Accept-Encoding`. The one place that sets it is `WebFetcher` (`iTerminal.Application/Services/Web/WebFetcher.cs`, line 45), a web page reader and not a drive. The WebDAV handler is built at `WebDavFileSystemService.cs` line 62, and the cloud base takes its handler from the constructor (`HttpFileSystemServiceBase.cs` line 25). Fits those handlers as an opt-in for listings and text. It does not fit file copies unless the size check and the progress use the decoded length, because the length of a coded body is not the file size. Seen in: RFC 9110 section 8.4.1 (verified: gzip, deflate and compress are the named codings; x-gzip and x-compress are legacy names) and section 12.5.3 (verified: q-values; zero means not acceptable; identity; the server prefers the highest non-zero weight; 415 when it cannot apply a requested coding). Brotli is not among RFC 9110's codings and was not checked further. Not found: `AutomaticDecompression`, `Accept-Encoding`, `DecompressionMethods` in the drives; the one hit is `WebFetcher`.

**Suggested order**

1. WebDAV free space and quota (item 23): small, and it lets the copy guard check WebDAV targets.
2. Conditional overwrite with If-Match (item 25): stops a silent overwrite of a changed remote file; needs the entity tag in the listing.
3. WebDAV locking (item 24): needed only for edits saved back to a shared WebDAV resource; a larger change.
4. SSH keyboard-interactive authentication (item 27): a login that is refused today; check the pinned SSH.NET package for the method first.
5. HTTP content codings (item 30): saves bandwidth on listings; keep it opt-in.
6. SSH certificate authentication (item 28): for managed SSH environments; check the library's certificate support first.
7. DNS over HTTPS for lookups (item 29): an opt-in, privacy-sensitive option; low priority.
8. Resumable uploads (item 26): helps only where a server supports tus; the least common of these.

**Candidates already covered**

- Keep-alive and reconnect: Survey 1 item 1 (Have, see the status below).
- Resumed downloads: items 11 and 17. Retry with `Retry-After` for the cloud drives: already present, not a new item.
- SFTP free space: item 16 (now partly present, see the status below).
- Certificate expiry: item 12. Repr-Digest: item 19. HTTP/2: item 18. SSH agent: item 10. SSH configuration import: item 13.
- Digest and NTLM sign-in for WebDAV: see Survey 3.

**Candidates considered and not added**

- Oblivious DNS over HTTPS (RFC 9230): an experimental RFC, so not proposed.
- Brotli as a separate item: not an RFC 9110 coding; folded into item 30 as a note only.
- Path MTU discovery, UPnP and SSDP, WS-Discovery, FTP passive and extended passive modes, NFSv4.1 (RFC 8881) and SMB multichannel: not searched in this run; left for a later survey.
- A bandwidth limit for remote copies: the gap in `Documentation/mc-parity.md` (item 15 there), not repeated.

#### Status after the pull of 2026-12-24 (refresh at ecd1c8c3)

- Item 16 (SFTP free space, Survey 3) moved from Missing to **Partly present**. `SshFileSystemService.GetAvailableDiskSpace` (line 233) runs `df -h` and returns the free column as text for the display. `IFreeSpaceFileSystem` is still implemented by `FileSystemService` only, so `TransferSpaceGuard` does not check an SSH target. The `statvfs`, `posix-rename` and `hardlink` terms are still not found.
- Survey 1 item 1 (keep-alive and reconnect) is still **Have**: `KeepAliveInterval` is set in `SshFileSystemService.cs` (line 26) and `FtpFileSystemService.cs` (line 35).
- Item 12 (certificate expiry) is still Partly present. The validity text is in `iTerminal.Application.Formats/Certificates/CertificateFormatter.cs` (`Validity`, lines 35 to 39). Survey 3's "not found" for `ValidityAt` did not cover that folder; this survey's search did.
- Still Missing after a re-search with each survey's terms: Survey 1 items 2 (jump hosts and forwarding), 3 (address-change events: no `NetworkAddressChanged`), 4 (proxies: no `WebProxy`, `IWebProxy` or `SOCKS`), 5 (Wake-on-LAN), 6 (mDNS: the only `UdpClient` is the NTP query) and 7 (delta transfer); Survey 2 items 8 (`check-file`), 9 (SMB signing and encryption: only `SMB2Client` is used), 10 (SSH agent), 11 (range requests), 13 (`~/.ssh/config`: highlighter only), and 14 (Happy Eyeballs: `AddressFamily` only labels addresses); Survey 3 items 17 (REST), 18 (HTTP/2), 19 (Repr-Digest) and 21 (ControlMaster: highlighter only) and 22 (captive portal). Item 15 (throughput) is still Partly present, the loopback benchmark only. Item 20 (TLS details): the only `SslStream` users are `Pop3Client` and `LdapDirectoryClient`, which report no negotiated values.
- Numbering note: the top "Suggested order" list and the status line of 2026-12-11 number the Survey 1 items differently from their own headings (keep-alive is item 1 in Survey 1 and item 5 in the top list; address-change events are item 3 in Survey 1 and item 6 in the top list). This survey cites items by their Survey 1 numbers. The older text is not changed.
