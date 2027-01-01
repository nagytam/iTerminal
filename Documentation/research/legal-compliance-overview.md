# Legal and compliance overview

This is research that points to sources. It is **not legal advice**, and a question marked **Decision needed** is for the project owner or a lawyer.

- Date: 2027-01-01. Branch `feature/sun-quake-swiss-air-widgets`, commit `56c1c4fc`.
- Highest finding number used: **LC-27**.
- Method: repository search; `dotnet restore` of `iTerminal` for `win-x64`, `linux-x64` and `osx-arm64`; a run of the project's own notice generator (`iTerminal.ThirdPartyNotices`) on each of those three; a look inside packages in the NuGet cache; web search and reading of official pages. `osx-x64` was not restored, so its file list comes from the package folder. No release artefact was opened.
- Web pages were read through a summarising fetch tool on 2027-01-01 unless a finding gives another date. A claim marked **unverified** rests on a search result or on a page that could not be read.

## Summary

| ID | Severity | Finding |
| --- | --- | --- |
| LC-1 | High | GPL and OpenSSL binaries ship in the Windows and macOS x64 packages without their licences, source or notices |
| LC-2 | High | A commercial MP3 and the Lena image are published in `Test/FileTypes/iTerminal.zip` |
| LC-3 | Medium | A GPL-3.0 program (`rufus-4.6p.exe`) is committed without licence text or source link |
| LC-4 | Medium | The third-party notices miss native components and give no source offer for the LGPL libraries |
| LC-5 | Medium | A Microsoft proprietary library in the Windows packages asks for end-user terms that do not exist |
| LC-6 | Medium | Free services limited to non-commercial use are called by default |
| LC-7 | Medium | Quotes are read by automated means from Swissquote and Yahoo |
| LC-8 | Medium | The map saves OpenStreetMap tiles for offline use, which the tile policy forbids |
| LC-9 | Medium | Weather and air-quality data are shown without the required credit |
| LC-10 | Medium | Chrome is downloaded without asking |
| LC-11 | Medium | The WinRAR trial is offered at start-up, preselected, and installed with licence acceptance |
| LC-12 | Medium | Third-party requests start without consent and without a switch |
| LC-13 | Medium | YouTube search and playback go through yt-dlp |
| LC-14 | Medium | Two games use trademarked names (Tetris, Risk) |
| LC-22 | Medium | The privacy policy omits the new hazard and air-quality requests and the MCP servers |
| LC-23 | Medium | California's age-signal law applies from today and the app has no handling for it |
| LC-24 | Medium | The winget manifests give no privacy policy address |
| LC-25 | Medium | MeteoAlarm warnings are reused without the licence notice, and its extra terms were not read |
| LC-15 | Low | Sponsorship tiers under the CRA and the Product Liability Directive |
| LC-16 | Low | Wikipedia text is shown without its licence |
| LC-17 | Low | The deb and rpm licence metadata is incomplete |
| LC-18 | Low | The privacy policy says the project runs no server, but it runs the apt repository |
| LC-19 | Low | Timetable data attribution is partly met |
| LC-20 | Low | AI models are downloaded without showing their licence |
| LC-21 | Low | The name "iTerminal" has not been cleared |
| LC-26 | Low | VirusTotal's free API may not be used commercially, and the app does not say so |
| LC-27 | Low | Built-in radio stations link broadcasters' streams whose terms were not confirmed |

## Findings

### Licences of dependencies and distribution

#### LC-1. GPL and OpenSSL binaries ship with the app (High)

- **What applies.** A recipient of a GPL or LGPL binary must get the licence text and the corresponding source or an offer of it ([GPL-3.0, section 6](https://www.gnu.org/licenses/gpl-3.0.en.html), version 3 of 2007; the text is also in `iTerminal.ThirdPartyNotices/Licenses/GPL-3.0.txt`). GNU readline is GPL-3.0-or-later and `usbmuxd` is GPL-2.0 or GPL-3.0 ([Debian copyright file for readline](https://tracker.debian.org/media/packages/r/readline/copyright-8.3-3), [for usbmuxd](https://metadata.ftp-master.debian.org/changelogs/main/u/usbmuxd/stable_copyright), search results of 2026-12-31: **unverified** for the exact builds in the package). OpenSSL 1.1.1 has its own licence with an acknowledgement requirement (**unverified**: the licence page was not reachable).
- **State: not met.**
  - Windows: `iMobileDevice-net` 1.3.17 puts 50 native files into a `win-x64` publish (`project.assets.json`), among them `readline.dll`, `usbmuxd.exe`, `usbmuxd.dll`, `iproxy.exe`, `getopt.dll`, `iconv-2.dll`, `libusb0.dll`, `libcurl.dll`, `libcrypto-1_1-x64.dll` and some twenty `idevice*.exe` tools. The MSI and the portable zip pack the whole publish (`Package.wxs`, `release.yml`).
  - macOS x64: `release.yml` builds the `osx-x64` archive and disk image on a macOS runner, where `Directory.Build.targets` keeps the Apple natives, so `usbmuxd`, `iproxy`, `inetcat`, the `idevice*` tools and their `.dylib` files ship. Windows builds now leave the macOS files out.
  - The generated notices name `iMobileDevice-net` as LGPL-2.1 only. A search of all three for `readline`, `OpenSSL`, `usbmuxd`, `libplist`, `curl` and `libxml` found nothing.
- **Security side effect.** The OpenSSL 1.1.1 build is old and out of support.
- **Done (GPL part).** `DropGplNativeAssets` in `Directory.Build.targets` removes every `iMobileDevice-net` executable (`.exe`, and the extensionless macOS and Linux tools) and `readline.dll` from the publish, for every runtime. Checked by publishing `win-x64` and `linux-x64`: no tool and no `readline.dll` remains, and the libraries the wrapper loads (`imobiledevice`, `plist`, `usbmuxd`, `irecovery`, `ideviceactivation`) and their imports stay. The macOS publish was not built here. The app starts no tool (no `Process` call names one). Not yet tested against a device.
- **Still open.** `getopt.dll` (Windows) is not imported by anything the app loads; its licence is **unverified**, so it could be removed too. The LGPL libraries that stay need a source offer (LC-4). `OpenSSL` 1.1.1 stays with `libcrypto`/`libssl` (LC-1 above). The GPL-3.0 text in the notices comes from the LGPL-3.0 licence of SMBLibrary, not from a shipped GPL binary.

#### LC-4. Notices miss native components and a source offer (Medium)

- **What applies.** MIT, BSD and Apache-2.0 need the copyright and licence text to travel with the binary; LGPL also needs the library's source or an offer of it ([LGPL-3.0](https://www.gnu.org/licenses/lgpl-3.0.html), version 3 of 2007; local copy in `iTerminal.ThirdPartyNotices/Licenses/`).
- **State: partly met.** `THIRD-PARTY-NOTICES.txt` is generated on publish and lists 110 packages on Windows and 109 on Linux and macOS (`iTerminal/Build/ThirdPartyNotices.targets`). It reads only the files at a package's root, so:
  - `Whisper.net.Runtime` ships whisper.cpp and ggml with no licence file, and the `Whisper.net` licence names only its own author ([LICENSE](https://github.com/sandrohanea/whisper.net/blob/main/LICENSE)). The notices contain no "ggml" and no "whisper.cpp".
  - `Microsoft.Mxc.Sdk` ships native libraries and, on Windows, `mxc-wslc-gateway.tar`, a Linux container image holding one program (`gateway`). The package has an MIT `LICENSE.md` and no third-party file; what these binaries link in is **unverified**.
  - For `SMBLibrary` (LGPL-3.0-or-later) and `iMobileDevice-net` (LGPL-2.1) the notices give a project address but no statement of where the source of the shipped version is.
- **Smallest action.** Add the whisper.cpp and ggml notices as extra files the generator includes, and a short "source code" paragraph with a link to the exact version of each LGPL and MPL package (`OpenMcdf`).

#### LC-5. Microsoft SNI library terms (Medium, Decision needed)

- **What applies.** `Microsoft.Data.SqlClient.SNI.runtime` 8.0.0 is under Microsoft Software License Terms. A distributor must require end users to agree to terms protecting the library at least as much, and must indemnify Microsoft (`LICENSE.txt` in the [package](https://www.nuget.org/packages/Microsoft.Data.SqlClient.SNI.runtime/8.0.0), read from the NuGet cache).
- **State: not met.** It ships in the Windows publish only. The project's terms are the MIT `LICENSE`, the MSI skips the licence page (`Package.wxs`), and no file states terms for this library. The text is reproduced in the notices, which is not an agreement.
- **Smallest action.** Decide between a short end-user paragraph in the notices and the MSI licence page, or using the managed SNI of `Microsoft.Data.SqlClient` and leaving the native package out.

#### LC-17. deb and rpm licence metadata (Low)

- **What applies.** Distributions expect the licences in the package metadata and, for Debian, in `/usr/share/doc/<package>/copyright` ([Debian Policy 12.5](https://www.debian.org/doc/debian-policy/ch-docs.html#copyright-information), not re-read: **unverified**).
- **State: partly met.** The files are in `/usr/share/iterminal`. The RPM licence field is `MIT` only (`iTerminal.Packaging.Linux.proj`, `RpmLicense`) although Apache-2.0, LGPL, MPL-2.0 and MS-PL code ships. Searches for `usr/share/doc` and `copyright` in `iTerminal.csproj` and the packaging project found nothing.
- **Smallest action.** Set the RPM field to the combined SPDX expression and install a `copyright` file in the deb. It matters most if the packages go to a distribution.

#### LC-24. winget manifests without a privacy address (Medium)

- **What applies.** A product that accesses or transmits personal information should keep a privacy policy, and the submission should carry it in `PrivacyUrl` ([winget repository policies 1.5.1](https://learn.microsoft.com/en-us/windows/package-manager/package/windows-package-manager-policies), dated 2021-05-22). Policy 1.5.2 also asks for opt-in consent before personal information goes to a third party, and 1.5.7 for a setting where location comes from the Windows Location Service (the app does not use that service as far as checked).
- **State: not met for `PrivacyUrl`.** `TamasNagy.iTerminal.locale.en-US.yaml` (0.0.0.735) has no `PrivacyUrl`. `winget.yml` uses `wingetcreate update`, which copies the existing manifest, so the field stays absent. For 1.5.2 see LC-12.
- **Smallest action.** Add `PrivacyUrl` pointing to `PRIVACY.md` to the next manifest submitted to winget-pkgs and to the copy in `iTerminal.Packaging.WinGet`.

### Content in the repository

#### LC-2. Third-party works in `iTerminal.zip` (High)

- **What applies.** Publishing a protected work needs the rights holder's permission ([Berne Convention](https://www.wipo.int/treaties/en/ip/berne/), general rule). The Lena image is a 1972 Playboy photograph, and IEEE stopped accepting it in 2024 ([404 Media](https://www.404media.co/lena-test-image-ieee-policy/), [Wikipedia](https://en.wikipedia.org/wiki/Lenna); search results of 2026-12-31, **unverified** as to current enforcement).
- **State: not met.** `Test/FileTypes/iTerminal.zip` holds `Lena.png`, a 2.4 MB file named `Maite Kelly - Das tut sich doch keiner freiwillig an.mp3` (a commercial artist's song going by its name; not played) and `urls.txt`. `iConsole.Test/Data/UrlTest.cs` uses the zip's path and the name `Lena.png` as strings when it parses addresses.
- **Smallest action.** Replace the zip with one built from generated files, keeping an entry named `Lena.png` or changing the test strings. Removing it from the Git history too is a **Decision needed**.

#### LC-3. Rufus binary in the repository (Medium)

- **What applies.** Rufus is GPL-3.0 ([project README](https://raw.githubusercontent.com/pbatard/rufus/master/README.md), read 2026-12-31); conveying the binary needs the licence and the matching source (GPL-3.0, section 6).
- **State: not met.** `Test/FileTypes/rufus-4.6p.exe` is committed. No licence file or source link for it was found (search for `rufus`, `GPL`, `FileTypes`). `Test/FileTypes/README.md` says the tests use it, but a search of `*.cs` and `*.csproj` for `rufus` found nothing.
- **Smallest action.** Delete it; `example.exe` already covers the format.

### Components downloaded on demand

#### LC-10. Chrome downloaded without asking (Medium)

- **What applies.** Chrome for Testing is a Google build; the user should know a download happens and under whose terms. The [download page](https://googlechromelabs.github.io/chrome-for-testing/) states no licence (read 2026-12-31), so the applicable terms are **unverified**.
- **State: not met.** When no Chrome or Chromium is found, `OnlineQuoteJob.cs` (`RequestChromeInstall`) starts the install itself, without the dialog. `PRIVACY.md` discloses it.
- **Smallest action.** Only offer the download in the Runtime Dependencies dialog; let the job wait until the user accepts.

#### LC-11. WinRAR trial installed with one Enter (Medium)

- **What applies.** WinRAR may be used free for 40 days and then needs a paid licence ([RARLAB licence](https://www.rarlab.com/license.htm), read 2026-12-31).
- **State: not met.** `RarRuntimeDependency` and `UnrarRuntimeDependency` keep the default `OfferAtStartup` (`true`), the dialog's ticks start on (`runtime-dependencies.md`), and `SystemPackageInstallPlan.cs` passes `--accept-package-agreements` to winget. The purpose text ("Creating RAR archives") does not mention the trial or its price. The same accept flags apply to the other winget installs (`GitRuntimeDependency.cs`, `WinGetPackageManagerService.cs`).
- **Smallest action.** Say "trial software, licence needed after 40 days" in the purpose text, start that tick off, and show the licence link before accepting agreements.

#### LC-20. AI model licences not shown (Low)

- **What applies.** Each downloaded model has its own licence, set by its publisher ([Ollama library](https://ollama.com/library), not re-read per model: **unverified**).
- **State: not met.** A search for `licen` in `iTerminal.Presentation.Xaml` (which holds the AI model dialog) found nothing. The default model is `qwen3.5:0.8b` (`appSettings.json`); its licence is **unverified**.
- **Smallest action.** Show the licence name and model page link in the AI model dialog before a download.

### Third-party services

#### LC-6. Non-commercial free tiers called by default (Medium, Decision needed)

- **What applies.** The free ip-api endpoint is limited to non-commercial purposes in a non-commercial environment ([ip-api legal](https://ip-api.com/docs/legal)). The free Open-Meteo API is for non-commercial use, with daily, hourly and minute limits; voluntary donations still count as non-commercial ([Open-Meteo terms](https://open-meteo.com/en/terms), undated).
- **State: not met for commercial users.** `WeatherJob.cs` calls both at start-up and every 15 minutes, including on a work computer. The weather and air-quality dialogs also call Open-Meteo. No text tells the user about the limit.
- **Smallest action.** Make the status bar weather opt-in with a one-line notice of the limit, or choose providers that allow commercial use.

#### LC-7. Quotes read from Swissquote and Yahoo (Medium, Decision needed)

- **What applies.** Yahoo's terms forbid collecting data from its services with automated tools without prior permission ([Yahoo Terms of Service](https://legal.yahoo.com/us/en/yahoo/terms/otos/index.html)). Swissquote's legal notice reserves copyright in the site ([legal information](https://www.swissquote.com/legal-information); the page could not be fetched, **unverified**).
- **State: not met for Yahoo, unknown for Swissquote.** `YahooStockQuoteProvider.cs` calls `query1.finance.yahoo.com` with a `Mozilla/5.0 (compatible; iTerminal)` agent. `OnlineQuoteJob.cs` loads two Swissquote pages in a headless browser about every 15 seconds, for every user.
- **Smallest action.** Use a source whose terms allow this (an API with a key the user enters), or make both features opt-in with the terms linked. Reading the Swissquote terms for the quote pages would settle its status.

#### LC-8. Offline saving of OpenStreetMap tiles (Medium)

- **What applies.** The [tile usage policy](https://operations.osmfoundation.org/policies/tiles/) (undated) does not permit offline use or prefetch features on `tile.openstreetmap.org`, and asks for a distinct User-Agent that does not imitate a browser. A breach can get the application blocked for everyone.
- **State: not met.** `MapModel.StartSavingForOffline` saves the view and two zoom levels in, capped at `MaxDownloadTiles` (120); the default server is `tile.openstreetmap.org` (`MapStore.DefaultTileUrl`). Attribution (`MapPageModel.cs`) and local caching are present. Tiles are fetched with `WebFetcher.UserAgent`, which names the app and its address but starts with `Mozilla/5.0 (compatible; ...)`.
- **Smallest action.** Allow the save command only when the tile URL is not the OSM default (offline `.mbtiles` files already work), and give map requests an agent without the `Mozilla` prefix.

#### LC-9. Data shown without credit (Medium)

- **What applies.** Open-Meteo data is CC BY 4.0: credit, licence link and a note of changes ([Open-Meteo licence](https://open-meteo.com/en/licence), read 2026-12-31). Its air-quality data additionally needs clear attribution to CAMS ENSEMBLE and a reference to Open-Meteo ([Air Quality API docs](https://open-meteo.com/en/docs/air-quality-api)). USGS data is public domain and the agency asks for a credit line ([crediting USGS](https://www.usgs.gov/information-policies-and-instructions/crediting-usgs)); that one is a request.
- **State: not met.** Searches for `Open-Meteo`, `CC BY`, `CAMS` and `USGS` in the widget XAML pages, `ReportTexts.cs` and `AppStrings.resx` found no text shown to the user. This covers the weather dialog, the status bar weather, the Air Quality and UV report and the Earthquakes report and alarm.
- **Smallest action.** Add a source line, as the Swiss Alerts report has: "Weather data by Open-Meteo.com (CC BY 4.0)", "Air quality: CAMS ENSEMBLE via Open-Meteo.com" and "Earthquake data courtesy of the U.S. Geological Survey".

#### LC-25. MeteoAlarm reuse terms (Medium)

- **What applies.** The Swiss feed states that it is licensed on terms equivalent to CC BY 4.0, with additional redistribution requirements in MeteoAlarm's Terms and Conditions ([feed header](https://feeds.meteoalarm.org/feeds/meteoalarm-legacy-atom-switzerland)). The [terms page](https://meteoalarm.org/en/live/page/terms-and-conditions) loads its text by script and could not be read, so the additional requirements are **unverified**.
- **State: partly met.** The report ends with "Source: MeteoAlarm, with MeteoSwiss's warnings" (`ReportTexts.cs`). It names no licence and no time of issue. The alarm notification (`SwissWarningAlarmJob.cs`) names no source. The app checks every 15 minutes, so a shown warning can be late, and no text says so.
- **Smallest action.** Read the terms page in a browser. In any case add the licence to the source line, the time of the last fetch, a link to the official warning, and the source in the notification.

#### LC-13. YouTube through yt-dlp (Medium, Decision needed)

- **What applies.** YouTube's terms bar downloading content and access by automated means except as the service permits or with written permission ([Terms of Service](https://www.youtube.com/t/terms), dated 2022-01-05, fetched in German).
- **State: not met as written.** `YtDlpYouTubeService.cs` searches and resolves audio streams with yt-dlp.
- **Smallest action.** Keep it off unless the user installs yt-dlp knowingly with a notice, or use the official API and embedded player, or remove playback.

#### LC-16. Wikipedia licence not shown (Low)

- **What applies.** Wikipedia text is mostly CC BY-SA 4.0; reuse needs credit and the licence ([Wikimedia content reuse](https://www.mediawiki.org/wiki/Wikimedia_APIs/Content_reuse), read 2026-12-31).
- **State: partly met.** The source name is shown and the page can be opened in the browser; searches for `CC BY`, `creativecommons` and `licen` in the widget projects found nothing. The User-Agent names the app and its address.
- **Smallest action.** One line under an article: source address and "CC BY-SA 4.0".

#### LC-19. Timetable data attribution (Low)

- **What applies.** opentransportdata.swiss must be cited as the source and data refreshed regularly ([terms](https://opentransportdata.swiss/en/terms-of-use/), read 2026-12-31). The BKK page read states no licence ([BKK developer page](https://bkk.hu/bkk-partnerek/egyeb/gtfs-menetrendi-adatok-programozoknak/)).
- **State: partly met for Switzerland, unknown for BKK.** The feed name "Switzerland (opentransportdata.swiss)" is in `TravelFeedCatalog.cs`; whether the address is shown with results was not checked. No refresh rule was checked.
- **Smallest action.** Show the source with its address in the Travel dialog; read BKK's terms of use.

#### LC-26. VirusTotal public API (Low)

- **What applies.** The public API must not be used in commercial products or services, or in business workflows that contribute no new files ([public and premium API](https://docs.virustotal.com/reference/public-vs-premium-api), undated). The user brings their own key.
- **State: partly met.** `PRIVACY.md` says only the hash is sent with the user's key. A search for `commercial` in `AppStrings.resx` found nothing.
- **Smallest action.** One line where the key is set up: the free key is not for business use.

#### LC-27. Built-in radio stations (Low, Decision needed)

- **What applies.** A broadcaster can limit how its streams are used by other software. The BBC's terms could not be fetched, and a search found only unofficial or old material on third-party players ([bbc.co.uk/terms](https://www.bbc.co.uk/terms), **unverified**). The [SomaFM linking page](https://somafm.com/linktous/) does not address software. No other station's terms were read.
- **State: unknown.** `DefaultRadioStations.cs` ships stream addresses, including BBC ones, which its comment says were taken from radio-browser.info.
- **Smallest action.** Read the terms of the broadcasters in the default list, or ship no default list and let the user search for stations.

### Privacy and data protection

#### LC-12. Requests without consent or a switch (Medium, Decision needed)

- **What applies.** Data protection by default ([GDPR article 25](https://eur-lex.europa.eu/eli/reg/2016/679/oj)) and, where the maintainer decides the purposes of a transfer, information duties (article 13). Whether the project is a controller for requests a user's copy makes is a lawyer's question. winget's opt-in rule is in LC-24.
- **State: partly met.** `PRIVACY.md` records that the `ip-api.com` lookup goes over plain HTTP and that the lookup, weather and crypto quotes have no setting. The two new alarms are on by default (`AlarmSettings.IsOn`), can be switched off in their dialogs, and send requests only after the user sets a home place; they download whole feeds, so no location is sent.
- **Smallest action.** One setting each, off by default or asked at first start, for the location and weather lookup and for the quotes.

#### LC-22. Privacy policy is behind the code (Medium)

- **What applies.** A privacy notice must say who receives data ([GDPR article 13](https://eur-lex.europa.eu/eli/reg/2016/679/oj)), and the project's own policy claims to describe the application as built from the repository.
- **State: partly met.** `PRIVACY.md` (31 December 2026) has no mention (search for `mcp`, `usgs`, `earthquake`, `meteoalarm`, `air quality`) of:
  - the requests to `earthquake.usgs.gov` (every 5 minutes) and `feeds.meteoalarm.org` (every 15 minutes) once a home place is set;
  - the home coordinates sent to Open-Meteo's air-quality API;
  - MCP servers the user configures for the AI bar, which receive the arguments of the tools the model calls (`McpConnector.cs`), and the agent and skill folders whose instructions go to the model.
- **Smallest action.** Add the three to the tables and the AI section, and update the date.

#### LC-18. The apt repository is a project server (Low)

- **What applies.** A privacy notice must be accurate ([GDPR article 13](https://eur-lex.europa.eu/eli/reg/2016/679/oj)).
- **State: partly met.** `PRIVACY.md` says the project runs no server that receives your data. `release.yml` publishes an apt repository to `tnagy.app`, whose web server receives the IP address of each `apt update`; what it logs is **unverified**.
- **Smallest action.** Add one sentence about `tnagy.app` and its logs.

### Regulation

#### LC-23. California Digital Age Assurance Act (Medium, Decision needed)

- **What applies.** From 2027-01-01, a developer must request an age-bracket signal from the operating system or application store when a covered application is downloaded and launched, use it, and collect no more than needed; for apps already installed, by 2027-07-01 (Civil Code 1798.500 and following, [AB 1043](https://leginfo.legislature.ca.gov/faces/billTextClient.xhtml?bill_id=202520260AB1043) as amended by [AB 1856](https://leginfo.legislature.ca.gov/faces/billTextClient.xhtml?bill_id=202520260AB1856)). Both official pages refused the fetch, so this rests on [LexLint's summary](https://lexlint.io/l/us-ca-assembly-bill-1856-2025-2026-regular-sessi) and a search result reporting AB 1856 signed on 2026-09-10 ([Digital Policy Alert](https://digitalpolicyalert.org/event/43656-california-governor-signed-age-verification-signals-software-applications-act-ab-1856-into-law-chapter-184-statutes-of-2026)): **unverified**. The amendment is reported to exempt distributors of openly licensed software from the **operating system provider** duties and to limit "application" to programs offered through a covered application store. No source read showed an exemption for an open-source **developer**.
- **State: not met if the law applies.** Searches for `age signal`, `AgeSignal`, `age bracket` and `AB 1043` found no handling. The app includes games, a web browser, radio and YouTube and is offered through winget, which may count as a covered store. Whether any desktop operating system offers the signal to a console program yet is **unverified**.
- **Smallest action.** Read the chaptered text and decide whether winget, the apt repository or GitHub Releases make the app a covered application. Similar laws in other places were not researched.

#### LC-15. Sponsorship and the CRA and Product Liability Directive (Low, Decision needed)

- **What applies.** Free software that its publisher does not monetise is outside the Cyber Resilience Act ([Regulation (EU) 2024/2847](https://eur-lex.europa.eu/legal-content/EN/TXT/HTML/?uri=CELEX:32024R2847), recitals 15 and 18). The Commission's [guidance C/2026/6013](https://eur-lex.europa.eu/eli/C/2026/6013) of 2026-11-17 says donations and sponsorship do not by themselves change that (paragraphs 61 to 65), and optional paid support does not either while the software stays freely downloadable (paragraphs 55 and 56); payment as a condition of access or of a version does. The Product Liability Directive does not apply to free software developed or supplied outside a commercial activity ([Directive (EU) 2024/2853](https://eur-lex.europa.eu/legal-content/EN/TXT/HTML/?uri=CELEX:32024L2853), article 2); it covers products placed on the market after 2026-12-09, the date by which states must transpose it. Only the first part of each long text was read.
- **State: likely outside, not confirmed.** The software is free and MIT licensed. `FUNDING.md` offers "priority triage", logos and calls, and states that the licence stays MIT and triage guarantees nothing; `SPONSORS.md` lists no sponsor and the sponsor address is still a placeholder.
- **Smallest action.** Keep every release and security fix free to all. Before opening the paid tiers, have "priority triage" and "case study" checked.

### Names and content

#### LC-14. Game names (Medium, Decision needed)

- **What applies.** The Tetris Company licenses the Tetris mark and has acted against clones ([Wikipedia](https://en.wikipedia.org/wiki/The_Tetris_Company), search result of 2026-12-31, **unverified**). "Risk" is a Hasbro board game mark (**unverified**).
- **State: not met if the marks apply.** The Tools menu shows "Tetris" and "Risk" (`AppStrings.resx`, `TetrisGame.cs`, `RiskGame.cs`).
- **Smallest action.** Rename to descriptive names, and change the Tetris block colours and field if they copy the original's look.

#### LC-21. The product name (Low, Decision needed)

- **What applies.** A name close to another mark for similar goods can be challenged.
- **State: unknown.** A web search on 2026-12-31 found no registration tying "iTerminal" to terminal software; it found [I.TERMINAL](https://trademark.justia.com/771/00/i-77100482.html) (US registration 3421430, goods not checked) and the well-known program [iTerm2](https://iterm2.com/).
- **Smallest action.** Search the USPTO, EUIPO and Swiss registers before promoting the name widely.

## Checked, no finding

- **Attribution files.** `LICENSE.txt` and `THIRD-PARTY-NOTICES.txt` are added on publish (`ThirdPartyNotices.targets`); that they are inside the released packages was not checked on a release.
- **Vendored skills.** `.claude/skills/NOTICE.md` keeps the MIT notice of dotnet/skills.
- **Fonts, examples and screenshots.** The sample fonts are made for the project (`Test/FileTypes/README.md`). The seven promotion screenshots were viewed in this or the previous run and show no third-party works.
- **EU AI Act.** Article 50(1) has applied since 2026-08-02 and needs no notice where the AI nature is obvious from the context ([Article 50](https://artificialintelligenceact.eu/article/50/), an unofficial copy). The AI bar is labelled "AI" with the model name. Whether the machine-readable marking duty of article 50(2) reaches an app that passes on a model's output was not checked.
- **Encryption export.** The app uses standard algorithms. Under [15 CFR 742.15(b)](https://www.law.cornell.edu/cfr/text/15/742.15) publicly available source needs an e-mail notice only for non-standard cryptography. Swiss university pages say software published without restriction is not subject to export checks, but the Goods Control Ordinance itself was not read (**unverified**, [SECO export controls](https://www.seco.admin.ch/seco/en/home/Aussenwirtschaftspolitik_Wirtschaftliche_Zusammenarbeit/Wirtschaftsbeziehungen/exportkontrollen-und-sanktionen/exportkontrolle_industriegueter.html)). Dependencies were not audited for non-standard cryptography.
- **Accessibility law.** A free file manager does not appear to be a product or service listed in the European Accessibility Act ([Directive (EU) 2019/882](https://eur-lex.europa.eu/eli/dir/2019/882/oj), article 2; secondary sources, **unverified**).
- **Build and test tools.** The [WiX maintenance fee](https://docs.firegiant.com/wix/osmf/) applies from US$10,000 yearly revenue. `SonarAnalyzer.CSharp` is under the Sonar Source-Available License and is build-only. `Moq`, `MSTest`, `coverlet` and `ArchUnitNET` are test-only. The CI's Windows job can download an ffmpeg build for the run; it is not shipped.

## Dependency licence table

Shipped packages of the `win-x64`, `linux-x64` and `osx-arm64` publishes, as declared in their `.nuspec` files. The .NET runtime pack (MIT, with its own third-party notices) ships too.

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
| TNagy.AIRuntime | 0.0.0.63 | MIT | Shipped |
| TNagy.Webwright | 0.0.0.16 | MIT | Shipped |
| Whisper.net | 1.9.6 | MIT (bundled file) | Shipped |
| BouncyCastle.Cryptography 2.7.0, CommunityToolkit.HighPerformance 8.4.2, DocumentFormat.OpenXml 3.5.1, DocumentFormat.OpenXml.Framework 3.5.1, ExCSS 4.3.2, FluentFTP 55.1.0, HarfBuzzSharp 14.4.0, HarfBuzzSharp.NativeAssets.Linux 14.4.0, HarfBuzzSharp.NativeAssets.macOS 14.4.0, HarfBuzzSharp.NativeAssets.Win32 14.4.0, HtmlAgilityPack 1.13.2, Iced 1.23.0, JetDatabaseReader 3.0.0, K4os.Compression.LZ4 1.3.8, Microsoft.AspNetCore.Cryptography.Internal 11.0.1, Microsoft.AspNetCore.DataProtection 11.0.1, Microsoft.AspNetCore.DataProtection.Abstractions 11.0.1, Microsoft.AspNetCore.DataProtection.Extensions 11.0.1, Microsoft.Bcl.Cryptography 11.0.1, Microsoft.Copilot.SDK 2.0.16, Microsoft.Data.SqlClient 8.0.0, Microsoft.Data.SqlClient.Extensions.Abstractions 8.0.0, Microsoft.Data.SqlClient.Internal.Logging 8.0.0, Microsoft.Data.Sqlite 11.0.1, Microsoft.Data.Sqlite.Core 11.0.1, Microsoft.EntityFrameworkCore 11.0.1, Microsoft.EntityFrameworkCore.Abstractions 11.0.1, Microsoft.EntityFrameworkCore.Relational 11.0.1, Microsoft.EntityFrameworkCore.Sqlite 11.0.1, Microsoft.EntityFrameworkCore.Sqlite.Core 11.0.1, Microsoft.Extensions.AI 11.1.0, Microsoft.Extensions.AI.Abstractions 11.1.0, Microsoft.Extensions.AI.OpenAI 11.1.0, Microsoft.Extensions.Caching.Memory 11.0.1, Microsoft.Extensions.Configuration 11.0.1, Microsoft.Extensions.Configuration.Binder 11.0.1, Microsoft.Extensions.Configuration.CommandLine 11.0.1, Microsoft.Extensions.Configuration.EnvironmentVariables 11.0.1, Microsoft.Extensions.Configuration.FileExtensions 11.0.1, Microsoft.Extensions.Configuration.Json 11.0.1, Microsoft.Extensions.Configuration.UserSecrets 11.0.1, Microsoft.Extensions.DependencyInjection 11.0.1, Microsoft.Extensions.DependencyModel 11.0.1, Microsoft.Extensions.Diagnostics 11.0.1, Microsoft.Extensions.FileProviders.Physical 11.0.1, Microsoft.Extensions.FileSystemGlobbing 11.0.1, Microsoft.Extensions.Hosting 11.0.1, Microsoft.Extensions.Logging 11.0.1, Microsoft.Extensions.Logging.Configuration 11.0.1, Microsoft.Extensions.Logging.Console 11.0.1, Microsoft.Extensions.Logging.Debug 11.0.1, Microsoft.Extensions.Logging.EventLog 11.0.1, Microsoft.Extensions.Logging.EventSource 11.0.1, Microsoft.Extensions.Options.ConfigurationExtensions 11.0.1, Microsoft.FeatureManagement 4.8.0, Microsoft.IO.RecyclableMemoryStream 3.0.1, Microsoft.SqlServer.Server 1.0.0, NfsSharp.Client 2.2.0, NfsSharp.Protocol 2.2.0, NLayer 3.1.1, OpenAI 2.15.0, Parquet.Net 6.1.0, PureHDF 2.2.0, SharpZipLib 1.4.2, ShimSkiaSharp 6.0.0, SkiaSharp 4.159.0, SkiaSharp.NativeAssets.Linux.NoDependencies 4.159.0, SkiaSharp.NativeAssets.macOS 4.159.0, SkiaSharp.NativeAssets.Win32 4.159.0, SSH.NET 2026.0.1, Svg.Animation 6.0.0, Svg.Model 6.0.0, Svg.SceneGraph 6.0.0, Svg.Skia 6.0.0, System.ClientModel 1.16.0, System.CommandLine 3.0.1, System.Configuration.ConfigurationManager 10.0.15, System.Diagnostics.EventLog 11.0.1, System.IO.Packaging 10.0.2, System.Memory.Data 10.0.10, System.Numerics.Tensors 11.0.1, System.Security.Cryptography.Pkcs 11.0.1, System.Security.Cryptography.ProtectedData 10.0.15, System.Security.Cryptography.Xml 11.0.1, System.Threading.RateLimiting 10.0.15, YamlDotNet 18.1.2, ZstdSharp.Port 0.9.1 | as listed | MIT | Shipped |
| ModelContextProtocol 2.5.0, ModelContextProtocol.Core 2.5.0, PdfPig 0.1.16, Serilog 4.4.2, Serilog.Sinks.File 8.0.0, SQLitePCLRaw.config.e_sqlite3 3.0.5, SQLitePCLRaw.core 3.0.5, SQLitePCLRaw.provider.e_sqlite3 3.0.5 | as listed | Apache-2.0 | Shipped |
| Tomlyn | 2.11.6 | BSD-2-Clause | Shipped |
| Snappier | 1.3.1 | BSD-3-Clause | Shipped |
| Native libraries and tools inside `iMobileDevice-net` | 1.3.17 | LGPL, GPL, OpenSSL and others (LC-1) | Shipped (Windows, macOS x64) |
| Chrome for Testing | not pinned | Google terms (unverified) | Downloaded (LC-10) |
| Ollama, llama.cpp and models | varies | Ollama and llama.cpp MIT (unverified); models vary (LC-20) | Downloaded |
| Whisper model `ggml-base.bin` | pack 1.0.0 | MIT (unverified) | Downloaded |
| PowerShell, .NET SDKs, JDKs | varies | publisher's terms (unverified) | Downloaded |
| git, ffmpeg, yt-dlp, rar, unrar | system | GPL, LGPL, Unlicense, proprietary (unverified) | Installed by the system package manager (LC-11, LC-13) |
| GitHub Copilot CLI | user's own | GitHub terms ([additional terms](https://docs.github.com/en/site-policy/github-terms/github-terms-for-additional-products-and-features)) | Not shipped, not downloaded |

## Suggested order

1. LC-2 and LC-3: delete or replace two files.
2. LC-1: trim the native files from the publish and fix the notices; do LC-4 in the same change.
3. LC-9, LC-25, LC-16, LC-26: source and licence lines in the dialogs. LC-8 in the same pass.
4. LC-22, LC-18, LC-24: bring `PRIVACY.md` and the winget manifest up to date.
5. LC-10, LC-11, LC-12: ask before downloading, installing and sending.
6. Decisions: LC-23 first (it has dates), then LC-5, LC-6, LC-7, LC-13, LC-14, LC-27, LC-15, LC-21.
7. LC-17, LC-19, LC-20.
