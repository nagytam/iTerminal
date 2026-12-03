# Network features overview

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
