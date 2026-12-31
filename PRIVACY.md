# Privacy Policy

Last updated: 31 December 2026

This policy says what iTerminal stores on your computer, what it sends over the network, and what
you can do about both. It describes the application as built from this repository. Builds that
other people changed, plug-ins and external tools are not covered.

## In short

- iTerminal has no account, no telemetry, no analytics, no advertising and no crash reporting. The
  project runs no server that receives your data.
- Indexes, histories and settings stay on your computer. **The main database is not encrypted.**
- The default AI provider is Ollama on your own computer. If you choose a remote AI provider, what
  you ask and what the assistant looks up is sent to that provider.
- Some network requests are made **without you asking**: a connectivity check, a weather lookup
  based on your IP address, cryptocurrency quotes and an update check. See
  [Requests made automatically](#requests-made-automatically).

## Where data is stored

Everything iTerminal keeps for itself is in one data folder:

| System | Folder |
| --- | --- |
| Windows | `%APPDATA%\iTerminal` |
| macOS | `~/Library/Application Support/iTerminal` |
| Linux | `~/.config/iTerminal` |

The `DataDirectory` configuration key moves it.

| Item | What it holds |
| --- | --- |
| `iTerminal.sqlite` | Settings, indexes, histories, caches and personal records (below). Not encrypted. |
| `passwords.sqlite` and `keys/` | Saved passwords and tokens, encrypted, and the keys that open them. |
| `iTerminal.log` | The application log. |
| `known_hosts.json` | Fingerprints of the servers you connected to. |
| `backups/` | Unsaved text from the editor, so a crash does not lose it. |
| `playlists/`, `maps/`, `travel/` | Your playlists, map data and timetable data. |
| `runtimes/`, `plugins/`, `keymap.json` | Downloaded components, plug-ins and your key bindings. |

Files you create with a feature, such as voice recordings, evidence notebooks, exports, archives
or git worktrees, are written where that feature or you put them.

### What the database holds

- **Document index**: path, name, title, author, size and dates of the files in your documents
  folder, **the text extracted from them**, and, if meaning search is on, numeric vectors derived
  from that text.
- **Music and folder indexes**: paths, tags, durations and cached folder listings.
- **Histories**: visited folders, web pages visited in the built-in browser, recent commands and
  recently played radio stations.
- **Personal records you enter**: contacts, calendar meetings, to-do tasks, recipes, file labels,
  bookmarks, saved places, watchlists, mail account settings, database connections (server, database
  and user name, but no password) and debugger breakpoints.
- **Caches**: the last weather and quote values, including the town the weather is for.

Anyone who can read your user account's files can read this database. Use full-disk encryption if
that matters to you.

## Document index

- The folder indexed is your Documents folder, or the folder set in Settings. On Windows the
  Documents folder may be synchronised by OneDrive or a similar service.
- By default the scan starts only when you first open the document manager. It then rescans while
  the application runs. You can set it to start earlier in Settings.
- Subfolders are included. Dot-files, Office lock files and folders such as `.git`,
  `node_modules`, `bin` and `obj` are skipped. Files over 64 MB are listed but their text is not
  extracted.
- Text is extracted on your computer. OCR of images is **off** by default; when you turn it on it
  uses the Tesseract program installed on your computer.
- **Meaning search is off** unless `AI:EmbeddingModelId` is set. When it is on, the text of **every
  indexed document** is sent to the endpoint in `AI:ApiBaseUrl`, not only the text you search for.
  With Ollama on your computer it stays there. With a remote endpoint it leaves your computer.

To remove the index, delete `iTerminal.sqlite` while iTerminal is closed. This also removes your
settings and the other records listed above. Passwords are in a separate file and are kept.

## AI features

### Which provider receives your data

`AI:Provider` in `appSettings.json` is `Ollama` (the default, on your computer), `OpenAI` (any
OpenAI-compatible service) or `None` (AI off). The AI model dialog can switch the chat to another
local server or to a remote endpoint you configured. **A remote provider handles what you send
under its own privacy policy**, including how long it keeps it and whether it trains on it.

The API key is read from an environment variable, or from the password manager, and is sent only
to the endpoint it belongs to.

### What is sent

| Feature | What the model receives |
| --- | --- |
| AI bar | Your messages and the conversation so far, the instructions to the assistant, and the results of the tools the assistant uses. |
| Panel tools | **Without a separate approval**: paths, file and folder names, sizes, dates, checksums, properties and search results, including which files contain a given text. |
| Reading a file | The preview of the file, only after you approve it in a dialog. |
| Grid query helper | Your question, table and column names, column types and row counts. No cell values. |
| Translator | The text to translate, if the AI model is the engine used. |
| Meaning search | The text of your indexed documents (see above). |

File changes the assistant proposes are carried out only after you approve them in a dialog. The
conversation is kept in memory and is not saved to disk.

### Development studio Copilot

The Copilot chat runs the GitHub Copilot command line tool. It can read your source code and
project files, and it sends what it works with to its model: by default your local Ollama model
when the AI bar uses Ollama, otherwise your GitHub Copilot account. You can also point it at an
OpenAI-compatible endpoint. Actions other than reads ask for approval unless you change the
approval mode. The tool keeps its own data and is covered by GitHub's privacy terms.

### Voice

Speech is transcribed on your computer with Whisper. Audio is not sent to a speech service. Voice
input in the AI bar turns speech into text, and that text is then handled like a typed message.
The voice recorder saves the audio and the transcript as files.

## Network requests

Any server you contact sees your IP address.

### Requests made automatically

| Destination | What is sent | When | How to stop it |
| --- | --- | --- | --- |
| `1.1.1.1:443`, `8.8.8.8:53` | A TCP connection with no data. | Every 60 seconds (15 while offline). | No setting. Hiding the Online indicator does not stop it. |
| `ip-api.com` | A request that reveals your IP address, to find your town. **Sent over plain HTTP, so others on the network can read it.** | At start-up. | No setting. Hiding the weather indicator does not stop it. |
| `api.open-meteo.com` | The latitude and longitude found above. | Every 15 minutes. | No setting. |
| `swissquote.ch` | Loads of the Bitcoin and Ethereum quote pages in a headless Chrome or Chromium. | About every 15 seconds. | No setting. |
| Google's Chrome for Testing download | A download of Chrome, for the quotes above. | When no Chrome or Chromium is found. | Install Chrome or Chromium yourself to avoid the download. |
| `github.com` / `api.github.com` | A query for the latest release. | By default 30 seconds after start-up. | Set *Update check* to *On demand* in Settings. |
| Your AI endpoint | A query for the list of models, with your API key if one is set in the environment. | At start-up, and again while no model answers. | `AI:Provider` = `None`. |

If you need iTerminal to make none of these requests, block them with a firewall.

### Requests made when you use a feature

| Feature | Destination and data |
| --- | --- |
| Weather, map | Open-Meteo, OpenStreetMap and Nominatim: place names you search and the area you view. |
| Stocks, currency | Yahoo Finance: the symbols you follow. European Central Bank: a rate download. |
| Encyclopedia | The selected wiki: your search terms. |
| Translator | The LibreTranslate-compatible server you configured, or your AI provider: the text. |
| Web browser | The sites you visit; searches go to DuckDuckGo by default. |
| Radio, YouTube | The station's or YouTube's servers. |
| Timetables | The publisher of the feed you download. |
| Remote drives | The SSH, SMB, FTP, WebDAV, NFS or cloud (OneDrive, Google Drive, Dropbox, S3, Azure) server you connect to: your sign-in and your files. |
| Mail, directory | Your mail and LDAP servers: your sign-in, messages and queries. |
| Database connections | The database server you connect to: your sign-in and your queries. |
| BitTorrent | Trackers and peers see your IP address and what you share. |
| Network tools and benchmark | The hosts you enter; the speed test uses `speed.cloudflare.com`. |
| Network time | `pool.ntp.org` by default. |
| File reputation | VirusTotal: the SHA-256 hash of a file, with your own API key. The file is not uploaded. |
| Trusted timestamps | The timestamp authority (`freetsa.org` by default): a hash, not the content. |
| Downloads of components | GitHub, NuGet, Hugging Face, the Ollama model library, Microsoft, Adoptium and package managers: the component requested. |

Git, Docker, package managers, ffmpeg and the other tools iTerminal runs make their own network
requests under their own settings.

## Passwords and credentials

- Passwords, API keys you save and cloud refresh tokens are encrypted in `passwords.sqlite`.
- By default the password store opens without a password, because its key is kept in the data
  folder. **Treat it as readable by any program or person that can read your files.**
- You can protect the store with a YubiKey. It then needs the key and a touch to open.
- iTerminal does not copy your SSH private keys.

## Logs and diagnostics

- `iTerminal.log` records errors and activity, including **folder paths, file addresses and server
  names**. It is not deleted automatically. You can delete it at any time.
- Logs stay on your computer. Check a log for private information before you attach it to a bug
  report.
- Two developer switches record much more. `ITERMINAL_KEY_TRACE=1` writes **every key you press,
  including passwords**, to a file in the temporary folder. `ITERMINAL_RENDER_DUMPS=1` writes
  copies of the screen. Both are off by default.

## Plug-ins

Plug-ins are written by others and can run programs with your permissions. What they collect or
send is up to them. Install only those you trust.

## Your choices

- **See your data**: open `iTerminal.sqlite` with any SQLite tool.
- **Delete your data**: close iTerminal and delete the data folder. Uninstalling may leave the
  folder in place. Also delete files you saved elsewhere and the data of external tools.
- **Keep AI local or off**: keep Ollama on your computer, leave `AI:EmbeddingModelId` empty, or
  set `AI:Provider` to `None`.

The project holds no copy of your data, so there is nothing for the maintainer to export, correct
or delete. Data you sent to a third party is handled by that party.

## Changes and contact

Changes to this policy are made in this file, and the Git history shows them.

Questions: [mail@tamas-nagy.net](mailto:mail@tamas-nagy.net). Report security problems privately
as described in [SECURITY.md](SECURITY.md).
