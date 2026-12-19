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
