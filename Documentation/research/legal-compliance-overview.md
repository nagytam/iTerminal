# Legal and compliance overview

This is research that points to sources. It is **not legal advice**, and a question marked **Decision needed** is for the project owner or a lawyer.

- Date: 2026-12-31. Branch `claude/review-agents-file-managers-3d0dee`, commit `61bf425c`.
- Highest finding number used: **LC-21**.
- Method: repository search; `dotnet restore` of `iTerminal` for `win-x64`, `linux-x64` and `osx-arm64`; a run of the project's own notice generator (`iTerminal.ThirdPartyNotices`) on each of those three; a look inside the packages in the NuGet cache; web search and reading of official pages. `osx-x64` was not restored, so its file list comes from the package folder.
- Web pages were read through a summarising fetch tool on 2026-12-31. A claim marked **unverified** rests on a search result or on a page that could not be read.

## Summary

| ID | Severity | Finding |
| --- | --- | --- |
| LC-1 | High | GPL and OpenSSL binaries ship in the Windows packages (and some in the macOS x64 ones) without their licences, source or notices |
| LC-2 | High | A commercial MP3 and the Lena image are published in `Test/FileTypes/iTerminal.zip` |
| LC-3 | Medium | A GPL-3.0 program (`rufus-4.6p.exe`) is committed without licence text or source link |
| LC-4 | Medium | The third-party notices miss native components and give no source offer for the LGPL libraries |
| LC-5 | Medium | A Microsoft proprietary library in the Windows packages asks for end-user terms that do not exist |
| LC-6 | Medium | Free services limited to non-commercial use are called by default |
| LC-7 | Medium | Quotes are read by automated means from Swissquote and Yahoo |
| LC-8 | Medium | The map saves OpenStreetMap tiles for offline use, which the tile policy forbids |
| LC-9 | Medium | Weather data is shown without the CC BY 4.0 credit |
| LC-10 | Medium | Chrome is downloaded without asking |
| LC-11 | Medium | The WinRAR trial is offered at start-up, preselected, and installed with licence acceptance |
| LC-12 | Medium | Third-party requests start without consent and without a switch |
| LC-13 | Medium | YouTube search and playback go through yt-dlp |
| LC-14 | Medium | Two games use trademarked names (Tetris, Risk) |
| LC-15 | Medium | Sponsorship perks may make the project "commercial" under the CRA and the Product Liability Directive |
| LC-16 | Low | Wikipedia text is shown without its licence |
| LC-17 | Low | The deb and rpm licence metadata is incomplete |
| LC-18 | Low | The privacy policy says the project runs no server, but it runs the apt repository |
| LC-19 | Low | Timetable data attribution is partly met |
| LC-20 | Low | AI models are downloaded without showing their licence |
| LC-21 | Low | The name "iTerminal" has not been cleared |

## Findings

### Licences of dependencies and distribution

#### LC-1. GPL and OpenSSL binaries ship with the app (High)

- **What applies.** A recipient of a GPL or LGPL binary must get the licence text and the corresponding source or an offer of it ([GPL-3.0, section 6](https://www.gnu.org/licenses/gpl-3.0.en.html); the page was not fetched in this run, the text is in `iTerminal.ThirdPartyNotices/Licenses/GPL-3.0.txt`). GNU readline is GPL-3.0-or-later and `usbmuxd` is GPL-2.0 or GPL-3.0 ([Debian copyright file for readline](https://tracker.debian.org/media/packages/r/readline/copyright-8.3-3), [for usbmuxd](https://metadata.ftp-master.debian.org/changelogs/main/u/usbmuxd/stable_copyright), read as search results on 2026-12-31: **unverified** for the exact builds in the package). OpenSSL 1.1.1 has its own licence with an acknowledgement requirement (**unverified**: the licence page returned 404).
- **State: not met.** `iMobileDevice-net` 1.3.17 puts 50 native files into a `win-x64` publish (seen in `project.assets.json`), among them `readline.dll`, `usbmuxd.exe`, `usbmuxd.dll`, `iproxy.exe`, `getopt.dll`, `iconv-2.dll`, `libusb0.dll`, `libcurl.dll`, `libcrypto-1_1-x64.dll` (OpenSSL 1.1.1i, December 2020) and some twenty `idevice*.exe` tools. `iTerminal.Installer/Package.wxs` packs everything the publish produces, and the portable zip is the same publish. The package folder also holds `osx-x64` files, including `usbmuxd` and `iproxy`. The generated Windows notice names `iMobileDevice-net` as LGPL-2.1 only; a search of it for `readline`, `OpenSSL`, `usbmuxd`, `libplist`, `curl` and `libxml` found nothing.
- **Security side effect.** OpenSSL 1.1.1i is old and out of support.
- **Smallest action.** Remove from the publish output every native file the MTP and iOS drive does not load (at least the `*.exe` tools and `readline.dll`; which libraries are needed has to be tested with a device). For what stays, add each library's licence, copyright and source link to the notices. If a GPL library must stay, that is a **Decision needed**.

#### LC-4. Notices miss native components and a source offer (Medium)

- **What applies.** MIT, BSD and Apache-2.0 need the copyright and licence text to travel with the binary; LGPL also needs the library's source or an offer of it ([LGPL-3.0](https://www.gnu.org/licenses/lgpl-3.0.html), local copy in `iTerminal.ThirdPartyNotices/Licenses/`).
- **State: partly met.** `THIRD-PARTY-NOTICES.txt` is generated on publish and lists 110 packages on Windows and 109 on Linux and macOS, with licence texts (`iTerminal/Build/ThirdPartyNotices.targets`). It reads only the files at a package's root, so:
  - `Whisper.net.Runtime` ships whisper.cpp and ggml with no licence file, and the `Whisper.net` licence names only its own author ([LICENSE](https://github.com/sandrohanea/whisper.net/blob/main/LICENSE)). The notice contains no "ggml".
  - `Microsoft.Mxc.Sdk` ships native libraries with no third-party file; what they link in is **unverified**.
  - For `SMBLibrary` (LGPL-3.0-or-later) and `iMobileDevice-net` (LGPL-2.1) the notice gives a project address but no statement of where the source of the shipped version is.
- **Smallest action.** Add the whisper.cpp and ggml notices as extra files the generator includes, and a short "source code" paragraph with a link to the exact version of each LGPL and MPL package (`OpenMcdf`).

#### LC-5. Microsoft SNI library terms (Medium, Decision needed)

- **What applies.** `Microsoft.Data.SqlClient.SNI.runtime` 8.0.0 is under Microsoft Software License Terms. A distributor must require end users to agree to terms protecting the library at least as much, and must indemnify Microsoft (`LICENSE.txt` in the [package](https://www.nuget.org/packages/Microsoft.Data.SqlClient.SNI.runtime/8.0.0), read from the NuGet cache).
- **State: not met.** It ships in the Windows publish only. The project's terms are the MIT `LICENSE`, the MSI skips the licence page (`Package.wxs`), and no file states terms for this library. The text is reproduced in the notices, which is not an agreement.
- **Smallest action.** Decide between a short end-user paragraph in the notices and the MSI licence page, or using the managed SNI of `Microsoft.Data.SqlClient` and leaving the native package out.

#### LC-17. deb and rpm licence metadata (Low)

- **What applies.** Distributions expect the licences in the package metadata and, for Debian, in `/usr/share/doc/<package>/copyright` ([Debian Policy 12.5](https://www.debian.org/doc/debian-policy/ch-docs.html#copyright-information), not re-read in this run: **unverified**).
- **State: partly met.** The files are in `/usr/share/iterminal`. The RPM licence field is `MIT` only (`iTerminal.Packaging.Linux.proj`, `RpmLicense`) although Apache-2.0, LGPL, MPL-2.0 and MS-PL code ships. No search hit for `usr/share/doc` in `iTerminal.csproj` or the packaging project.
- **Smallest action.** Set the RPM field to the combined SPDX expression and install a `copyright` file in the deb. It matters only if the packages go to a distribution.

### Content in the repository

#### LC-2. Third-party works in `iTerminal.zip` (High)

- **What applies.** Publishing a protected work needs the rights holder's permission ([Berne Convention](https://www.wipo.int/treaties/en/ip/berne/), general rule). The Lena image is a 1972 Playboy photograph, and IEEE stopped accepting it in 2024 ([404 Media](https://www.404media.co/lena-test-image-ieee-policy/), [Wikipedia](https://en.wikipedia.org/wiki/Lenna); search results, **unverified** as to its current copyright enforcement).
- **State: not met.** The repository is public. `Test/FileTypes/iTerminal.zip` holds `Lena.png` and a 2.4 MB file named `Maite Kelly - Das tut sich doch keiner freiwillig an.mp3`, a commercial artist's song going by its name (the audio was not played). A search of `*.cs` and `*.csproj` found no use of the zip, although `Test/FileTypes/README.md` says the tests use it. It has been there since the first public commit.
- **Smallest action.** Replace the zip with one built from generated files. Removing it from the Git history too is a **Decision needed**.

#### LC-3. Rufus binary in the repository (Medium)

- **What applies.** Rufus is GPL-3.0 ([project README](https://raw.githubusercontent.com/pbatard/rufus/master/README.md)); conveying the binary needs the licence and the matching source (GPL-3.0, section 6).
- **State: not met.** `Test/FileTypes/rufus-4.6p.exe` is committed. No licence file or source link for it was found (search for `rufus`, `GPL`, `FileTypes`), and no test names it.
- **Smallest action.** Delete it; `example.exe` already covers the format.

### Components downloaded on demand

#### LC-10. Chrome downloaded without asking (Medium)

- **What applies.** Chrome for Testing is a Google build; the user should know a download happens and under whose terms. The [download page](https://googlechromelabs.github.io/chrome-for-testing/) states no licence, so the applicable terms are **unverified**.
- **State: not met.** When no Chrome or Chromium is found, `iTerminal.Presentation.Widgets/Jobs/OnlineQuoteJob.cs` (`RequestChromeInstall`) starts the install itself, without the dialog. `PRIVACY.md` discloses it.
- **Smallest action.** Only offer the download in the Runtime Dependencies dialog; let the job wait until the user accepts.

#### LC-11. WinRAR trial installed with one Enter (Medium)

- **What applies.** WinRAR may be used free for 40 days and then needs a paid licence ([RARLAB licence](https://www.rarlab.com/license.htm)).
- **State: not met.** `RarRuntimeDependency` and `UnrarRuntimeDependency` keep the default `OfferAtStartup` (`true`), the dialog's ticks start on (`runtime-dependencies.md`), and `SystemPackageInstallPlan.cs` passes `--accept-package-agreements` to winget. The purpose text ("Creating RAR archives") does not mention the trial or its price. The same accept flags apply to every winget install (`GitRuntimeDependency.cs`, `WinGetPackageManagerService.cs`).
- **Smallest action.** Say "trial software, licence needed after 40 days" in the purpose text, start that tick off, and show the licence link before accepting agreements. On Windows, UnRAR alone should not pull in WinRAR without saying so.

#### LC-20. AI model licences not shown (Low)

- **What applies.** Each downloaded model has its own licence, set by its publisher ([Ollama library](https://ollama.com/library), not re-read per model: **unverified**).
- **State: not met.** A search for `licen` in `iTerminal.Presentation.Xaml` (which holds the AI model dialog) found nothing. The default model is `qwen3.5:0.8b` (`appSettings.json`); its licence is **unverified**.
- **Smallest action.** Show the licence name and model page link in the AI model dialog before a download.

### Third-party services

#### LC-6. Non-commercial free tiers called by default (Medium, Decision needed)

- **What applies.** The free ip-api endpoint does not allow commercial use and has no HTTPS ([ip-api docs](https://ip-api.com/docs/api:json)). The free Open-Meteo API is for non-commercial use; donations still count as non-commercial ([Open-Meteo terms](https://open-meteo.com/en/terms)).
- **State: not met for commercial users.** `WeatherJob.cs` calls both at start-up and every 15 minutes, including on a work computer. No text tells the user about the limit (search for `commercial` and `Open-Meteo` in `AppStrings.resx` found nothing about terms).
- **Smallest action.** Make the status bar weather opt-in with a one-line notice of the limit, or choose providers that allow commercial use.

#### LC-7. Quotes read from Swissquote and Yahoo (Medium, Decision needed)

- **What applies.** Yahoo's terms forbid collecting data by automated means without permission, commercial reuse and redistribution ([Yahoo Terms of Service, section 2](https://legal.yahoo.com/us/en/yahoo/terms/otos/index.html)). Swissquote's legal notice reserves copyright in the site ([legal information](https://www.swissquote.com/legal-information); the page could not be fetched, **unverified**).
- **State: not met for Yahoo, unknown for Swissquote.** `YahooStockQuoteProvider.cs` calls `query1.finance.yahoo.com` with a `Mozilla/5.0 (compatible; iTerminal)` agent. `OnlineQuoteJob.cs` loads two Swissquote pages in a headless browser about every 15 seconds, for every user.
- **Smallest action.** Use a source whose terms allow this (an API with a key the user enters), or make both features opt-in with the terms linked. Reading the Swissquote terms for the quote pages would settle its status.

#### LC-8. Offline saving of OpenStreetMap tiles (Medium)

- **What applies.** The [tile usage policy](https://operations.osmfoundation.org/policies/tiles/) prohibits offline download and prefetching on `tile.openstreetmap.org`. A breach can get the application blocked for everyone.
- **State: not met.** `MapModel.StartSavingForOffline` saves the view and two zoom levels in, capped at `MaxDownloadTiles`; the default server is `tile.openstreetmap.org` (`MapStore.DefaultTileUrl`). Attribution (`MapPageModel.cs`), local caching and an identifying agent are present; the agent starts with `Mozilla/5.0 (compatible; ...)`, which the policy may read as imitating a browser. The [Nominatim policy](https://operations.osmfoundation.org/policies/nominatim/) is met as far as checked: searches are user-triggered.
- **Smallest action.** Allow the save command only when the tile URL is not the OSM default (offline `.mbtiles` files already work).

#### LC-9. No weather attribution (Medium)

- **What applies.** Open-Meteo data is CC BY 4.0: credit, licence link and a note of changes ([Open-Meteo licence](https://open-meteo.com/en/licence)).
- **State: not met.** No "Open-Meteo" string in the weather XAML pages or in `AppStrings.resx`; the name appears in code and comments only.
- **Smallest action.** Add "Weather data by Open-Meteo.com (CC BY 4.0)" to the weather dialog.

#### LC-13. YouTube through yt-dlp (Medium, Decision needed)

- **What applies.** YouTube's terms bar downloading content and automated access except as the service permits or with written permission ([Terms of Service](https://www.youtube.com/t/terms), dated 2022-01-05, fetched in German).
- **State: not met as written.** `YtDlpYouTubeService.cs` searches and resolves audio streams with yt-dlp.
- **Smallest action.** Keep it off unless the user installs yt-dlp knowingly with a notice, or use the official API and embedded player, or remove playback.

#### LC-16. Wikipedia licence not shown (Low)

- **What applies.** Wikipedia text is mostly CC BY-SA 4.0; reuse needs credit and the licence ([Wikimedia content reuse](https://www.mediawiki.org/wiki/Wikimedia_APIs/Content_reuse)).
- **State: partly met.** The source name is shown and the page can be opened in the browser; a search for `CC BY`, `creativecommons` and `licen` in the widget projects found nothing. The User-Agent follows the [Wikimedia policy](https://foundation.wikimedia.org/wiki/Policy:Wikimedia_Foundation_User-Agent_Policy).
- **Smallest action.** One line under an article: source address and "CC BY-SA 4.0".

#### LC-19. Timetable data attribution (Low)

- **What applies.** opentransportdata.swiss must be cited as the source and data refreshed regularly ([terms](https://opentransportdata.swiss/en/terms-of-use/)). The BKK page read states no licence ([BKK developer page](https://bkk.hu/bkk-partnerek/egyeb/gtfs-menetrendi-adatok-programozoknak/)).
- **State: partly met for Switzerland, unknown for BKK.** The feed name "Switzerland (opentransportdata.swiss)" is in `TravelFeedCatalog.cs`; whether the address is shown with results was not checked. No refresh rule was checked.
- **Smallest action.** Show the source with its address in the Travel dialog; read BKK's terms of use.

### Privacy and data protection

#### LC-12. Requests without consent or a switch (Medium, Decision needed)

- **What applies.** Data protection by default ([GDPR article 25](https://eur-lex.europa.eu/eli/reg/2016/679/oj)) and, where the maintainer decides the purposes of a transfer, information duties (article 13). Whether the project is a controller for requests a user's copy makes is a lawyer's question.
- **State: partly met.** `PRIVACY.md` (2026-12-31) lists the requests. It also records that the `ip-api.com` lookup goes over plain HTTP and that the lookup, weather and crypto quotes have no setting.
- **Smallest action.** One setting each, off by default or asked at first start, for the location and weather lookup and for the quotes.

#### LC-18. The apt repository is a project server (Low)

- **What applies.** A privacy notice must be accurate ([GDPR article 13](https://eur-lex.europa.eu/eli/reg/2016/679/oj)).
- **State: partly met.** `PRIVACY.md` says the project runs no server that receives your data. `release.yml` publishes an apt repository to `tnagy.app`, whose web server receives the IP address of each `apt update`; what it logs is **unverified**.
- **Smallest action.** Add one sentence about `tnagy.app` and its logs.

### Regulation

#### LC-15. Sponsorship and the CRA and Product Liability Directive (Medium, Decision needed)

- **What applies.** Free software outside a commercial activity is outside the Cyber Resilience Act ([Regulation (EU) 2024/2847](https://eur-lex.europa.eu/eli/reg/2024/2847/oj/eng), recitals 18 to 20) and the Product Liability Directive ([Directive (EU) 2024/2853](https://eur-lex.europa.eu/eli/dir/2024/2853/oj/eng), article 2). Both official pages returned no text to the fetch tool, so their wording is **unverified**. Secondary sources say CRA reporting duties for manufacturers started on 2026-09-11 ([Goodwin](https://www.goodwinlaw.com/en/insights/publications/2026/09/alerts-lifesciences-technology-preparing-for-eu-cyber-resilience-act)) and the Directive applies to products placed on the market after 2026-12-08 ([CMS](https://cms.law/en/int/publication/the-new-eu-product-liability-directive-eu-2024-2853)).
- **State: unknown.** The software is free and MIT licensed. `FUNDING.md` offers paid tiers with "priority triage", logos and calls; `SPONSORS.md` lists no sponsor and the sponsor address is still a placeholder. `SECURITY.md` gives a private reporting route and response times.
- **Smallest action.** Before opening sponsorship, have the tiers checked, or keep them to thanks without services.

### Names and content

#### LC-14. Game names (Medium, Decision needed)

- **What applies.** The Tetris Company licenses the Tetris mark and has acted against clones ([Wikipedia](https://en.wikipedia.org/wiki/The_Tetris_Company), search result, **unverified**). "Risk" is a Hasbro board game mark (**unverified**).
- **State: not met if the marks apply.** The Tools menu shows "Tetris" and "Risk" (`AppStrings.resx`, `TetrisGame.cs`, `RiskGame.cs`).
- **Smallest action.** Rename to descriptive names, and change the Tetris block colours and field if they copy the original's look.

#### LC-21. The product name (Low, Decision needed)

- **What applies.** A name close to another mark for similar goods can be challenged.
- **State: unknown.** A web search found no registration tying "iTerminal" to terminal software; it found [I.TERMINAL](https://trademark.justia.com/771/00/i-77100482.html) (US registration 3421430, goods not checked) and the well-known program [iTerm2](https://iterm2.com/).
- **Smallest action.** Search the USPTO, EUIPO and Swiss registers before promoting the name widely.

## Checked, no finding

- **Attribution files.** `LICENSE.txt` and `THIRD-PARTY-NOTICES.txt` are added on publish (`ThirdPartyNotices.targets`); that they are inside the released packages was taken from `build-and-packaging.md` and not checked on a release.
- **Vendored skills.** `.claude/skills/NOTICE.md` keeps the MIT notice of dotnet/skills.
- **Fonts and example files.** The sample fonts are made for the project (`Test/FileTypes/README.md`). The promotion screenshots looked at (`web-browser.png`, `music-player.png`) show made-up content; the other five were not viewed.
- **Encryption export.** The app uses standard algorithms. Under [15 CFR 742.15(b)](https://www.law.cornell.edu/cfr/text/15/742.15) publicly available source needs an e-mail notice only for non-standard cryptography. Dependencies were not audited for non-standard cryptography, and EU and Swiss export rules were not checked.
- **Accessibility law.** A free file manager does not appear to be a product or service listed in the European Accessibility Act ([Directive (EU) 2019/882](https://eur-lex.europa.eu/eli/dir/2019/882/oj), article 2; reading of secondary sources, **unverified**).
- **Build tools.** The [WiX maintenance fee](https://docs.firegiant.com/wix/osmf/) applies from US$10,000 yearly revenue. `SonarAnalyzer.CSharp` is under the Sonar Source-Available License and is build-only, not shipped. `Moq` (BSD-3-Clause), `MSTest` and `coverlet` (MIT) and `ArchUnitNET` (Apache-2.0) are test-only.

## Dependency licence table

Shipped packages of the `win-x64`, `linux-x64` and `osx-arm64` publishes, as the notice generator reads their `.nuspec` files. The .NET runtime pack (MIT, with its own third-party notices) ships too.

| Package or component | Version | Licence | Shipped or downloaded |
| --- | --- | --- | --- |
| iMobileDevice-net | 1.3.17 | LGPL-2.1 (override file); its natives include GPL parts (LC-1) | Shipped |
| Microsoft.Data.SqlClient.SNI.runtime | 8.0.0 | Microsoft Software License Terms (proprietary, LC-5) | Shipped (Windows only) |
| Microsoft.Mxc.Sdk | 1.3.0 | MIT (bundled file) | Shipped |
| Mono.Nat | 3.0.0 | MIT (bundled file) | Shipped |
| MonoTorrent | 3.0.2 | MIT (bundled file) | Shipped |
| OpenMcdf | 3.4.0 | MPL-2.0 | Shipped |
| ReusableTasks | 4.0.0 | MIT (bundled file) | Shipped |
| SMBLibrary | 1.5.8.1 | LGPL-3.0-or-later (LC-4) | Shipped |
| SQLite | 3.53.4 | Public domain (bundled file) | Shipped |
| Svg.Custom | 6.0.0 | MS-PL | Shipped |
| TNagy.AIRuntime | 0.0.0.56 | MIT | Shipped |
| TNagy.Webwright | 0.0.0.12 | MIT | Shipped |
| Whisper.net | 1.9.6 | MIT (bundled file) | Shipped |
| BouncyCastle.Cryptography 2.7.0, CommunityToolkit.HighPerformance 8.4.2, DocumentFormat.OpenXml 3.5.1, DocumentFormat.OpenXml.Framework 3.5.1, ExCSS 4.3.2, FluentFTP 55.1.0, HarfBuzzSharp 14.4.0, HarfBuzzSharp.NativeAssets.Linux 14.4.0, HarfBuzzSharp.NativeAssets.macOS 14.4.0, HarfBuzzSharp.NativeAssets.Win32 14.4.0, HtmlAgilityPack 1.13.2, Iced 1.22.0, JetDatabaseReader 3.0.0, K4os.Compression.LZ4 1.3.8, Microsoft.AspNetCore.Cryptography.Internal 11.0.1, Microsoft.AspNetCore.DataProtection 11.0.1, Microsoft.AspNetCore.DataProtection.Abstractions 11.0.1, Microsoft.AspNetCore.DataProtection.Extensions 11.0.1, Microsoft.Bcl.Cryptography 11.0.1, Microsoft.Copilot.SDK 2.0.16, Microsoft.Data.SqlClient 8.0.0, Microsoft.Data.SqlClient.Extensions.Abstractions 8.0.0, Microsoft.Data.SqlClient.Internal.Logging 8.0.0, Microsoft.Data.Sqlite 11.0.1, Microsoft.Data.Sqlite.Core 11.0.1, Microsoft.EntityFrameworkCore 11.0.1, Microsoft.EntityFrameworkCore.Abstractions 11.0.1, Microsoft.EntityFrameworkCore.Relational 11.0.1, Microsoft.EntityFrameworkCore.Sqlite 11.0.1, Microsoft.EntityFrameworkCore.Sqlite.Core 11.0.1, Microsoft.Extensions.AI 11.1.0, Microsoft.Extensions.AI.Abstractions 11.1.0, Microsoft.Extensions.AI.OpenAI 11.1.0, Microsoft.Extensions.Caching.Memory 11.0.1, Microsoft.Extensions.Configuration 11.0.1, Microsoft.Extensions.Configuration.Binder 11.0.1, Microsoft.Extensions.Configuration.CommandLine 11.0.1, Microsoft.Extensions.Configuration.EnvironmentVariables 11.0.1, Microsoft.Extensions.Configuration.FileExtensions 11.0.1, Microsoft.Extensions.Configuration.Json 11.0.1, Microsoft.Extensions.Configuration.UserSecrets 11.0.1, Microsoft.Extensions.DependencyInjection 11.0.1, Microsoft.Extensions.DependencyModel 11.0.1, Microsoft.Extensions.Diagnostics 11.0.1, Microsoft.Extensions.FileProviders.Physical 11.0.1, Microsoft.Extensions.FileSystemGlobbing 11.0.1, Microsoft.Extensions.Hosting 11.0.1, Microsoft.Extensions.Logging 11.0.1, Microsoft.Extensions.Logging.Configuration 11.0.1, Microsoft.Extensions.Logging.Console 11.0.1, Microsoft.Extensions.Logging.Debug 11.0.1, Microsoft.Extensions.Logging.EventLog 11.0.1, Microsoft.Extensions.Logging.EventSource 11.0.1, Microsoft.Extensions.Options.ConfigurationExtensions 11.0.1, Microsoft.FeatureManagement 4.8.0, Microsoft.IO.RecyclableMemoryStream 3.0.1, Microsoft.SqlServer.Server 1.0.0, NfsSharp.Client 2.2.0, NfsSharp.Protocol 2.2.0, NLayer 3.1.1, OpenAI 2.15.0, Parquet.Net 6.1.0, PureHDF 2.2.0, SharpZipLib 1.4.2, ShimSkiaSharp 6.0.0, SkiaSharp 4.159.0, SkiaSharp.NativeAssets.Linux.NoDependencies 4.159.0, SkiaSharp.NativeAssets.macOS 4.159.0, SkiaSharp.NativeAssets.Win32 4.159.0, SSH.NET 2026.0.1, Svg.Animation 6.0.0, Svg.Model 6.0.0, Svg.SceneGraph 6.0.0, Svg.Skia 6.0.0, System.ClientModel 1.16.0, System.CommandLine 3.0.1, System.Configuration.ConfigurationManager 10.0.15, System.Diagnostics.EventLog 11.0.1, System.IO.Packaging 10.0.2, System.Memory.Data 10.0.10, System.Numerics.Tensors 11.0.1, System.Security.Cryptography.Pkcs 11.0.1, System.Security.Cryptography.ProtectedData 10.0.15, System.Security.Cryptography.Xml 11.0.1, System.Threading.RateLimiting 10.0.15, YamlDotNet 18.1.2, ZstdSharp.Port 0.9.1 | as listed | MIT | Shipped |
| ModelContextProtocol 2.5.0, ModelContextProtocol.Core 2.5.0, PdfPig 0.1.16, Serilog 4.4.2, Serilog.Sinks.File 8.0.0, SQLitePCLRaw.config.e_sqlite3 3.0.5, SQLitePCLRaw.core 3.0.5, SQLitePCLRaw.provider.e_sqlite3 3.0.5 | as listed | Apache-2.0 | Shipped |
| Tomlyn 2.11.6 | as listed | BSD-2-Clause | Shipped |
| Snappier 1.3.1 | as listed | BSD-3-Clause | Shipped |
| Native libraries inside `iMobileDevice-net` | 1.3.17 | LGPL, GPL, OpenSSL and others (LC-1) | Shipped (Windows, macOS x64) |
| Chrome for Testing | not pinned | Google terms (unverified) | Downloaded (LC-10) |
| Ollama, llama.cpp and models | varies | Ollama and llama.cpp MIT (unverified); models vary (LC-20) | Downloaded |
| Whisper model `ggml-base.bin` | pack 1.0.0 | MIT (unverified) | Downloaded |
| PowerShell, .NET SDKs, JDKs | varies | publisher's terms (unverified) | Downloaded |
| git, ffmpeg, yt-dlp, rar, unrar | system | GPL, LGPL, Unlicense, proprietary (unverified) | Installed by the system package manager (LC-11, LC-13) |
| GitHub Copilot CLI | user's own | GitHub terms ([additional terms](https://docs.github.com/en/site-policy/github-terms/github-terms-for-additional-products-and-features)) | Not shipped, not downloaded |

## Suggested order

1. LC-2 and LC-3: delete or replace two files.
2. LC-1: trim the native files from the publish and fix the notices; do LC-4 in the same change.
3. LC-8, LC-9, LC-16: small changes that keep access to OpenStreetMap, Open-Meteo and Wikipedia clean.
4. LC-10, LC-11, LC-12: ask before downloading, installing and sending.
5. Decisions: LC-5, LC-6, LC-7, LC-13, LC-14, LC-15, LC-21.
6. LC-17 to LC-20.
