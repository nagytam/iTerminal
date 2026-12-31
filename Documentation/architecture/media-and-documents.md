### Audio playback (`iTerminal.Application.Media.Audio/`, `iTerminal.Application/Services/Music/` and `iTerminal.Infrastructure/Services/Music/`)
The music player owns its own audio path rather than driving an external player, which is what makes
real pause/seek/volume and a working output-device selector possible on both platforms.

- **Decoders** (`iTerminal.Application.Media.Audio/Decoders/`) normalise everything to signed 16-bit LE PCM (`PcmFormat`): `WaveAudioDecoder` (RIFF, 8/16/24/32-bit + float), `Mp3AudioDecoder` (managed, via the `NLayer` package), and `FfmpegAudioDecoder` which pipes `ffmpeg -f s16le -` for every extension in `AudioDecoderFactory.FfmpegExtensions` (the containers and codecs, the raw and telephony PCM formats, the game-audio streams and the tracker modules). ffmpeg detects the format from the content, so the extension only decides whether the viewer and the library take the file. `TestFiles` holds one short sample per format this ffmpeg could write; `FfmpegAudioFormatsTest` decodes each. `AudioDecoderFactory.IsSupported` distinguishes formats that always work from those needing ffmpeg on PATH.
- **Sinks** (`iTerminal.Application.Media.Audio/Sinks/`) consume that PCM: `WinMmAudioSink` (waveOut P/Invoke, device by index), `PulseAudioSink` (`libpulse-simple` P/Invoke, device by sink name), and `AplayAudioSink` (pipes into `aplay`) as the ALSA fallback. `CoreAudioSink` (AudioQueue, the default output only) serves macOS. Each is wrapped by an `IAudioOutputBackend`; `AudioDeviceService` probes them **at runtime** by `Priority` — the same Linux binary may find PulseAudio on one machine and only ALSA on the next, so this cannot be a registration-time choice like `IPackageManagerService`.
- **`MusicPlayerService`** runs one background pump thread — at `ThreadPriority.AboveNormal`, because it is the only work in the app with a real-time deadline: the device drains its buffer whether or not the thread is scheduled, and being late is an audible gap rather than a slow repaint. It costs the render and task threads nothing, since the pump spends nearly all its life blocked in the sink's write. It owns the decoder and sink. The sink's blocking `Write` *is* the playback clock, so there is no timer; public transport methods only record a request and signal the pump, which keeps key handlers inside the 200 ms budget. Interrupting a write that is waiting on the device is what `IAudioSink.Stop` is for — the one sink member callable from another thread. The sink to stop is read *before* the request is posted (`PlayIndex`, `SetDevice`): read after, it could already be the sink the pump just opened for that request, and stopping it ended the new track after one chunk with "The audio device stopped accepting data". Track advancement happens inside the pump, so a playlist keeps playing after the panel navigates away — and the pump raises `StateChanged` as soon as it sets `Playlist.CurrentIndex`, since `SetState(Playing)` is a no-op from one track to the next and would otherwise leave the playlist panel highlighting the track that finished.
- **Saved playlists and the playing queue are stored differently, on purpose.** A `.m3u8` is a *document* the user made: plain M3U/M3U8 files via `IPlaylistService`, so they interoperate with other players and can be browsed, copied and opened in the panels. The *queue* is session state — no more a document than a panel's last folder — so it lives in SQLite (`MusicPlaylist` table, entity `MusicPlaylistEntry`, keyed by `Position` because a queue is an ordered list) behind `IMusicPlaylistStore`. Rows carry the tags alongside the path, so a restored queue draws itself without re-reading a single tag. `MusicSessionJob` writes session changes back, polling a version stamp (`PollInterval`, 5 s) because the player has no session-changed event and should not grow one — the pump would be raising it from inside playback. The queue used to be an auto-saved `last.m3u8`; the restore still reads that file once, when the table is empty, so an upgrade does not throw the queue away.
- **Restoring the session is `IMusicSessionRestoreService`, not the job**, because two things need it and neither can wait for the other: the job (so the queue comes back whether or not a music panel is ever opened) and `ContentModelMusicPlaylist`'s constructor (so a panel restored from the last session draws the saved queue on its *first* paint — panels are built while the app is still coming up, before the jobs have necessarily started, and waiting to be handed the queue is what made the panel show an empty list first and the queue a moment later). `RestoreOnce` is idempotent: whoever gets there first does the work. It is also exactly once *per run* — after the table has been read, memory is the truth, or clearing the queue and reopening the panel before the next save would hand the old queue straight back.
- **The cued track is restored too, stopped.** `Playlist.CurrentIndex` is saved as the `MusicCurrentIndex` setting rather than in the queue table: it is a cursor into that list, not a property of any row, and it moves every time a track ends while the queue's own version stamp never changes — so `MusicSessionJob` watches it in the settings signature, alongside the volume, not with the queue. It comes back cued and not playing: a restored session shows where the user was, it does not start making noise at start-up. An index that no longer fits the queue is dropped by `Playlist` itself.
- **A queue replaced from outside playback goes through `IMusicPlayerService.ReplacePlaylist`.** `Playlist` is a plain data type with no events of its own — every other change to it comes from the pump, which raises `StateChanged` afterwards anyway — so a restore that writes into the list directly leaves every panel drawing the list it was built with until some unrelated transport event repaints it.
- **The music library** (`IMusicLibraryService` → `MusicLibraryService`) is the opposite choice, and deliberately so: the *index* is a SQLite table (`MusicLibrary`, entity `MusicLibraryEntry`) because search must not re-read tags. `MusicLibraryIndexJob` (Background) calls `Preload()` immediately — reading the cached table is what makes the catalog panel usable, and leaving it to the lazy load would put a full SQLite read on whichever key handler opened the panel first — then walks the music folder when the music catalog is opened (or as `BackgroundStart.MusicLibrary` is set: on demand by default, immediately, or after 30 s) and every 15 minutes after that, re-reading tags only for files whose size or timestamp moved; the steady-state cost is a directory enumeration. Durations are probed only for WAV/MP3, by constructing the managed decoders directly rather than through `AudioDecoderFactory`, so a scan can never fork one ffmpeg per file.
- **The table is what the catalog panel draws, not the scan.** `EnsureLoaded` fills the in-memory copy from `MusicLibrary` before anything else touches it, so a panel opened in a session that has not scanned yet still lists the previous run's index. (This only became visible once the database stopped being recreated at every start-up — see the schema-stamp note above; until then the table was empty at every launch and the catalog could not fill until a scan finished, however early it read.) That load is marked done only when it *succeeds* — a database being recreated at start-up or held by a second instance would otherwise leave the catalog empty for the whole session, with nothing left to trigger another look — and a failed attempt is retried no more often than `LoadRetryInterval` (5 s), because the panel reads this on every repaint.
- **A scan publishes as it goes, in both directions.** Every `ScanFlushBatchSize` (250) freshly read files, or every `ScanFlushInterval` (2 s), `FlushScan` writes that batch to the table *and* folds it into the in-memory snapshot. So a first scan of a large folder fills the panel while it runs (the panel rebuilds from `Entries` on each progress report), and an app closed mid-scan keeps what had been indexed. Deletions are the exception: a row is only dropped once the whole walk is over, since until then "not seen yet" and "gone" look the same — which is also why the running snapshot is seeded from the cached library rather than from what the scan has read, and can therefore never shrink under a user who is looking at it.
- **A scan runs in two reported stages**, because "indexed 120 files" means nothing without a denominator: *discovery* (the recursive folder walk, which can only report a rising count) then *indexing* (the per-file pass, which knows the total). `MusicIndexingProgress` is the immutable snapshot of that — `Phase`, `DiscoveredFiles`, `IndexedFiles`, and `IsDiscoveryComplete`, which is true exactly from the indexing stage on. `DiscoveredFiles` counts *audio* files, never files: a real music folder is mostly artwork cache (a stock `~/Music` with an iTunes library is ~2 700 `.itc2` files around ~30 tracks), and a denominator counting those could never be reached — the UI says "audio files" for that reason. Discovery enumerates with `IgnoreInaccessible = true` and guards the file listing, the directory listing and each sub-folder separately, so one unreadable entry costs that folder and not the sub-tree under it. `IsIndexing` is derived from it rather than kept alongside it. Progress arrives on `IndexingProgressChanged` (rate-limited to `ProgressReportInterval`, 250 ms, with stage changes and the end of the scan always published) — `LibraryChanged` only fires once the whole scan has landed, so the progress event is the one a panel needs to repaint while work is still running. The catalog panel puts it in the two places that frame the listing and must agree: the footer, and the panel title — where `GetHeader` reserves the state on the right and shrinks only the path, because `Shrink` elides a line's *middle*, which is exactly where the counts would be. It is deliberately *not* a row: the title and footer are on screen for every listing, so a progress row would spend a line of the catalog repeating them.
- The **music folder** comes from the `MusicFolder` setting (`SettingsMusicTabPage`, tab 4 of the settings dialog), defaulting to `Environment.SpecialFolder.MyMusic`. The job polls that setting rather than subscribing to it — `ISettingsService` is a plain key/value store with no change notification — so changing the folder in Settings is enough to trigger a re-index.
- Search runs against an in-memory copy of the table, so the catalog panel calls `Search` straight from the key handler.
- **Tag reading** has two shapes off one parser. `MusicTagReader.Read` returns title/artist/album for the playlist and the library index; `MusicTagReader.ReadAll` returns the whole ID3 block (every text frame, comments, cover-art size, numeric genres resolved) for the F3 viewer. `FlacTagReader` covers what ID3 cannot: FLAC's Vorbis comments *and* its STREAMINFO, which is also where a FLAC's duration and bit depth come from without forking ffmpeg. Ogg/Opus/M4A tags are not read — those files show their name, size and "needs ffmpeg" instead of inventing metadata.
- **`IMusicMetadataService`** (→ `MusicMetadataService`) is what the viewer actually calls: it picks the tag reader by container and probes duration/format with the managed decoders only, for the same reason `MusicLibraryService.ProbeDuration` does. Async by contract; the dialog awaits it on a background task and repaints when it lands.

### What the F3 viewer reads (`iConsole/Services/`)
F3 on a file that is not music, video, a picture or a solution opens `FileViewerDialog`, which asks
`FileToTextConverterService` for lines. Each format has a reader, and every reader takes the file's bytes
rather than a path, so a document on an SSH, archive or memory drive reads the same as one on disk:

- **Bank and card downloads** (`iTerminal.Application.Formats/Ofx/`, `iTerminal.Application.Formats/Qif/`): `.ofx` and `.qfx` (Quicken's OFX) are read by `OfxDocumentReader`, which takes both the OFX 1.x SGML form, where leaf tags are not closed, and the 2.x XML form. An `OfxElement` tree is built from the `OfxTokenizer` tokens; a tag followed directly by text is a leaf, so the two forms share one reader. Statements (bank, credit card and investment) give the institution, the account, the period, the ledger and available balances, and the signed transactions. F3 shows a **Summary** and a **Transactions** table across all statements. `.qif` is read by `QifDocumentReader` into sections (each `!` header) and records (each ended by `^`), kept as the one-letter fields they were written with, because QIF has no fixed date order or number format. F3 shows a **Summary**, an **Accounts** table (the `!Account` blocks) and a **Transactions** table over the `!Type:` sections, excluding `Cat`, `Class`, `Security` and `Prices`; a split transaction shows its split count. Samples: `Test/FileTypes/example.ofx`, `example.qfx`, `example.qif`; reader tests in `iTerminal.Application.Formats.Test/Ofx` and `Qif`, viewer tests in `FormatDocumentFinanceTest`.
- **OpenXML and OpenDocument** (`OfficeTextRenderer`): every variant of the three families. Word covers `.docx`,
  `.docm`, `.dotx`, `.dotm`; Excel `.xlsx`, `.xlsm`, `.xltx`, `.xltm`; PowerPoint `.pptx`, `.pptm`, `.potx`, `.potm`,
  `.ppsx`, `.ppsm`. OpenDocument covers `.odt`/`.ott`, `.ods`/`.ots`, `.odp`/`.otp`, and the flat XML forms `.fodt`,
  `.fods`, `.fodp`, `.fodg`, which hold the same XML with no zip around it.
- **Office 97–2003** (`LegacyOfficeTextRenderer`): `.doc`/`.dot`, `.xls`/`.xlt`, `.ppt`/`.pot`/`.pps`. These are OLE2 compound files, opened
  with OpenMcdf. The reader takes the text streams only: the piece table and text stream of a `.doc`, the BIFF8
  cell records and shared-string table of an `.xls` (dates and stored errors shown as they are in the sheet), and
  the text atoms of a `.ppt` reached through its persist directory, with the notes list for speaker notes.
  A password-protected workbook says so.
- **RTF** (`RtfTextReader`): a hand-written reader. Destinations that are not body text (fonts, colours, styles,
  metadata, pictures, objects, headers and footers, list numbering) are skipped whole; `\'hh` is decoded with the
  declared `\ansicpg` and `\uN` skips its fallback.
- **EPUB** (`EpubTextReader`): `container.xml` names the OPF, the spine orders the XHTML chapters. The markup goes
  through `HtmlTextExtractor`, shared with the e-mail and Kindle readers.
- **OpenDocument drawings** (`.odg`, `.otg`): one section per page, as presentations are.
- **XPS and OpenXPS** (`XpsTextReader` and `XpsDocumentReader` in `iTerminal.Application.Formats`, the models in `iTerminal.Application.Formats/Xps/XpsDocument.cs`, `.xps`, `.oxps`): the package's
  `fixedrepresentation` relationship names the `FixedDocumentSequence`, which gives the documents, each
  `FixedDocument` its pages, and a page's `Glyphs` runs are grouped into lines by their origin. Parts are matched by
  local name, so an OpenXPS package reads the same as an XPS one. F3 opens these files in the page-aware
  `XpsViewerDialog` (see `dialogs.md`); this reader keeps the flat text the generic viewer and the document index use.
- **E-mail** (`MimeMessageReader`, `.eml`): the headers unfolded and their RFC 2047 words decoded, the body from
  base64 or quoted-printable in its charset, the plain part preferred over HTML. Attachments are listed by name. The
  topmost `Authentication-Results` header (RFC 8601, `AuthenticationResultsReader`) becomes one line after the Subject:
  the receiving server's name and the `method=result` checks it recorded (spf, dkim, dmarc ...). It is read and not
  checked, and the line says that any sender can write the header (a forged one is the topmost when the receiver added none); a message with no such header shows no line.
- **Windows shortcuts** (`ShellLinkReader`, `.lnk`, MS-SHLLINK): F3 shows the target (from the link info), relative path,
  arguments, working folder, description and icon as text, with hints (not a verdict) for a command interpreter as the
  target and for arguments. Nothing is resolved, followed or launched, every read is
  bounds-checked, and control characters are dropped from the text. The target ID list is skipped, not decoded.
- **Outlook messages** (`OutlookMessageReader`, `.msg`): the MAPI property streams of the compound file, Unicode
  when present, and the attachment storages' names.
- **FictionBook 2** (`Fb2TextReader`, `.fb2`): sections as headings, paragraphs, verses, tables, notes bodies.
- **Kindle MOBI, AZW and AZW3** (`MobiTextReader`, `.mobi`, `.azw`, `.azw3`): the Palm database's text records, with the
  trailing entries the MOBI header declares stripped, then PalmDOC- or Huffman-decompressed, and the markup read by
  `HtmlTextExtractor`. The extra-record flags are at 0xF2 from the start of record 0; a book whose text is only pictures
  says so. Huffman decoding (`MobiTextReaderTest`) is ported from the MIT-licensed lingo-reader table walk and is
  tested on synthetic HUFF/CDIC records; the sample books used during development were all PalmDOC.
- **macOS packages** (`DiskImageReader`, `FlatPackageReader`, `iTerminal.Application.Formats/MacOs/`): a `.dmg` (UDIF) is read from its `koly` trailer and its XML partition table, so the view shows the image size, the checksums, the encryption and each partition's size and block compression; the file system inside (HFS+, APFS) is not read, so its files are not listed. A `.pkg` (flat xar) is read from its zlib-compressed table of contents: `PackageInfo` (identifier, version, install location), `Distribution` (title) and the file list with sizes. Payloads and scripts are not extracted. A file without the header is shown as text.
- **Apple binary and compiled formats** (`iTerminal.Application.Formats`, routed through the `AppleSummaries` table in `FileToTextConverterService`; each summary is read from the bytes and a file that is not its format falls back to text):
  - **Font collections** (`Fonts/TrueTypeCollection.cs`, `.ttc`): the `ttcf` header's faces, each read by `FontFileReader.Read(bytes, faceOffset)` from its own table directory, so the faces that share table data are each shown; a face with a damaged directory is reported on its own line.
  - **Mac resource-fork fonts** (`MacOs/ResourceForkFontSummary.cs`, `.dfont`): the resource map (types, references, names) is walked and checked against the data area; each `sfnt` resource is read as a font, and other types are counted.
  - **Icon files** (`MacOs/IcnsSummary.cs`, `.icns`): each picture with its type, its size (a PNG's from its header, else the type's nominal size) and its encoding; the pictures are not decoded.
  - **Compiled AppleScript** (`MacOs/CompiledScriptSummary.cs`, `.scpt`, `FasdUAS` header): the language version and the readable text the compiled form keeps. The code is not decompiled.
  - **Mail messages** (`Mail/EmlxReader.cs`, `.emlx`): the length line is read, and the message goes through `MimeMessageReader` as an `.eml` does; the property list trailer is not shown.
  - **Web archives** (`WebArchive/WebArchiveReader.cs`, `.webarchive`): the main resource's address, type and encoding, the sub-resource count, and the page's text through `HtmlTextExtractor`.
  - **Binary property lists** (`Plist/BinaryPropertyList.cs`, `bplist00`): the reader for the web archive and the storyboard's `Info.plist`; every offset and count is checked and nesting is limited.
  - **Compiled asset catalogs** (`AssetCatalog/AssetCatalogSummary.cs`, `.car`): the BOMStore's named blocks and the CoreUI header (the CoreUI and storage versions, the rendition count, the writer). Renditions are not decoded, so no image is listed.
  - **Nibs** (`Nib/NibArchiveSummary.cs`, `.nib`): the format version and the key names the objects use. The key table is walked and must end where the object table begins; the objects and classes are not decoded.
  - **Compiled storyboards** (`Nib/CompiledStoryboardSummary.cs`, `.storyboardc`): a `.storyboardc` is a folder, so F3 reads the files inside it: a scene nib as a nib and `Info.plist` as an outline. A single file under that name is read as a nib or a property list, and anything else as text.
  - Samples are in `Test/FileTypes` (`example.ttc`, `example.dfont`, `example.icns`, `example.scpt`, `example.emlx`, `example.webarchive`, `example.car`, `example.nib`, `example.storyboardc/`), with tests in `iTerminal.Application.Formats.Test` (`Fonts/TrueTypeCollectionTest`, `MacOs/AppleFormatSummaryTest`, `AssetCatalog/`, `Nib/`, `Plist/`).
- **iWork** (`IWorkTextReader`, `iTerminal.Application.Formats/IWork/`, `.pages`, `.numbers`, `.key`): the zip's `Index/*.iwa` archives, each a run
  of Snappy chunks (`SnappyDecompressor`) of protobuf messages read by field number (`ProtobufWire`, `IwaDocument`). A
  Pages or Keynote document is its `TSWP.StorageArchive` text storages, the body first; a Numbers document is its sheets,
  each with the text cells of its tables (`TST` string list, reached sheet → table info → model → data store). Numeric and
  formula cells are not read. A `.key` that is not a zip is shown as plain text, as before; an iWork '09 or encrypted
  document says so.
- **Access** (`AccessDatabaseTextReader`, `.mdb`, `.accdb`): JetDatabaseReader (MIT, managed, no Access or ACE driver)
  lists each user table with its row count and its first 200 rows as a grid. The reader opens the file by path, so like the
  SQLite viewer it reads only a local file.
- **OpenDocument formula and master** (`.odf`, `.odm`): a formula's MathML is written out as a line, with the StarMath
  source below it when the file has it (`OfficeTextRenderer.RenderOpenDocumentFormula`). A master document shows its own
  text, then the text of each document its sections link to, read from the same folder; a link that is missing is named,
  and a master inside a master is not expanded, so a loop of links stays finite.
- **vCard** (`VCardTextReader`, `.vcf`): one block per contact, with the structured name, organization and address spelled
  out, TYPE parameters in brackets, and a photo shown as a note. **iCalendar** (`ICalendarTextReader`, `.ics`): each event,
  task, journal and alarm under its summary, dates as they read (`2026-03-05 09:00 UTC`), organizers without `mailto:`, and
  folded and multi-line values unfolded (`ContentLines`, shared by both). **mbox** (`MboxTextReader`, `.mbox`): split at its
  `From ` lines, quoting undone, and each message read by `MimeMessageReader`.
- **Log files** (`.log`) are plain text, coloured by the `Log` syntax language (severity words as keywords). YAML, TOML and
  INI files were already coloured by extension in the highlighter.
- **Log history in the F3 viewer.** Each local `.log` file the viewer shows is recorded in `LogFileHistoryService` (the app's `ILogFileHistory`, a singleton, so the list lasts for the run), newest first, and Ctrl+PageUp / Ctrl+PageDown (`ViewerOlderLogCommand` / `ViewerNewerLogCommand`) show the older or newer one in place (`FileViewerDialog.ShowLogAsync`). The switch is not an open, so it does not reorder the list. The history holds `LogViewer.HistorySize` logs (a settings key, default 10, clamped to 1..100, read at each recorded log), skips files that no longer exist, and is bound to the commands' keys in `keymap.json` like any other command. Only text view counts: in hex view the steps are unavailable.
- **SVG** (`.svg`): drawn by `Svg.Skia` onto white at about 480 pixels across (`FileToTextConverterService.RenderSvg`) and shown as text art by the same `AppendAsciiArt` the pictures use. A document the renderer rejects is shown as its text.
- **TrueType, OpenType and WOFF** (`.ttf`, `.otf`, `.woff`, `.woff2`): a WOFF file is first unwrapped to the sfnt font it carries. WOFF 1.0 (`iTerminal.Application.Formats/Fonts/WoffFile.cs`) inflates each zlib-compressed table. WOFF 2.0 (`Woff2File.cs`) decompresses one Brotli stream and rebuilds the transformed `glyf`, `loca` and `hmtx` tables (`Woff2Transforms.cs`, a port of the transform rules in the WOFF 2.0 specification, checked against fontTools on real fonts); both write the result through `SfntBuilder`, so names and preview are those of the installed font. Font collections are refused. `FontFileReader` reads the name, head, maxp, OS/2 and cmap tables by hand (names, outline type, glyph count, character-map coverage, weight, width class, dates, embedding rights). The metadata page is followed by a preview: two lines of sample text drawn by SkiaSharp and shown as text art. The font is never installed or run.
- **WebAssembly modules** (`iTerminal.Application.Formats/Wasm/WasmModuleSummary.cs`, `.wasm`): a summary read from the bytes, never compiled or run: version, section count, types, imports (module.field and kind), functions defined plus imported, tables, memories, globals, exports, the start function, data segments and custom section names. A module is binary, so no source text follows.
- **Debug symbols** (`iTerminal.Application.Formats/Pdb/PdbFileSummary.cs`, `.pdb`): F3 shows a summary of the file, which is binary and never shown as text. A **portable PDB** (`PortablePdbReader`, the .NET format with a `BSJB` signature) is read with `System.Reflection.Metadata`: the metadata version, the id (GUID and stamp), the entry point, the source documents (the first 20, then a count) and how many methods carry sequence points. A **Windows PDB** (`MsfPdbReader`, an MSF 7.00 container) is read from its superblock, stream directory and PDB info stream: the block count and size, the streams and the largest one, the format version, the timestamp, the age, the GUID and the named streams. Every block index is checked against the file's length, so a truncated container is refused. Bytes that are neither format are shown as text, as before. The summary is added by `ReadPdbForViewerAsync`, which only `FileViewerDialog` calls, so the preview and the F4 editor keep the plain text and never save the summary into the file. Tests: `PdbFileSummaryTest`, on `Test/FileTypes/example.pdb` (a portable PDB built from a small console app) and `Test/FileTypes/example-msf.pdb` (an MSF container written to the published layout, since no Windows PDB was available). `.gitignore` allows `Test/FileTypes/*.pdb` past its `*.pdb` rule.
- **CAD drawings and 3D models** (`iTerminal.Application.Formats/Cad/ModelFileSummary.cs`, `.dxf`, `.obj`, `.stl`): a summary above the file. A DXF gives its version, extents, layers and entities by type; an OBJ its vertices, texture coordinates, normals, faces, groups, objects, materials, libraries and bounds; an STL its format, name, triangle count and bounds. ASCII files keep their source below the summary; a binary file shows the summary alone (binary DXF lists no entities). A binary STL is recognised by its length matching its triangle count, not by the word "solid". Anything the summary cannot read is shown as text.
- **Photoshop** (`.psd`, and `.psb` headers): `PsdDocument` reads the header, the layer count and the merged picture. The picture is drawn for 8- and 16-bit RGB and grayscale data that is raw or RLE compressed (PackBits, `UnpackBits`). ZIP, CMYK, Lab, indexed and the rest are reported on the page, not decompressed. Layers are counted, not read.
- **HTML, PDF, plain text and images as ASCII art** are read as before. A PDF with embedded signatures also gets a "Digital signatures" section above its text (below). **.dll, .exe and .so** show the metadata page as before
  (`ReadFileAsync`, which the preview and the F4 editor also use), and F3 adds a **Disassembly** section below it.
- **Disassembly of binaries** (`iTerminal.Application.Formats/Services/Disassembly/`, F3 only): `IFileToTextConverterService.BuildDisassemblyAsync` reads
  the file's bytes, never loads or runs it, and returns lines. A managed assembly gets its IL, method by method, with metadata tokens
  resolved to names (`ManagedIlDisassembler`, `System.Reflection.Metadata`); any other PE or ELF gets its executable sections swept
  linearly with Iced (`NativeDisassembler`, x86 and x86-64 only; ARM, AArch64 and the rest print a "not supported" note, and so do
  big-endian ELF and stripped ELF without section headers). Because the file is untrusted, `DisassemblyBudget` caps it: 2,000 methods,
  5,000 instructions per method, 100,000 lines, 4 MB of code and 5 s; a cut-off listing ends with a "truncated" line. Parsing is bounds-checked
  and a parser failure ends as a note. `FileViewerDialog` shows the metadata page at once, adds a "Disassembling…" line, builds the listing
  on a `Task.Run` worker and lands it from `OnIdle` with one `Lines.ReplaceAll` (the worker never touches the text model); `Close()` cancels it,
  and a result for another `Url` is dropped. Metadata labels and explanatory diagnostics are localized through the six iConsole
  `Strings*.resx` files; raw file metadata, architecture and instruction tokens, and parser or OS exception details remain unchanged.
  Versioned names such as `libc.so.6`, `.sys`, `.ocx`, `.dylib` and Mach-O are not covered by this text view. F3 on a local PE, ELF or Mach-O file opens the executable analysis instead, which offers the same listing on F5 through `ExecutableDisassembly.Build` (reads the file whole, capped at 256 MB).
- **Signed PDFs show their signatures in F3** (`iTerminal.Application.Formats/Pdf/PdfSignatureReader.cs`, `IFileToTextConverterService.BuildPdfSignatureLinesAsync`). Like the disassembly it is kept out of `ReadFileAsync`, which the preview and the F4 editor read through, so they never carry the section. `FileViewerDialog` starts the check on a `Task.Run` worker after the text is on screen (separate task, cancellation source and `Url` guard from the disassembly), lands it from `OnIdle` with one `Lines.ReplaceAll` above the text, shifts cursor and scroll down by the section's height unless the reader is still at the top, and `Close()` cancels it.
  The bytes come from `IFileSystem.ReadFileAsync` (a PDF on an archive, SSH or memory drive is checked too, and the PDF text is read from the same bytes). The reader scans for `/ByteRange [a b c d]`, requires the ranges to start the file and bracket exactly the `<hex>` of `/Contents`, and verifies the CMS (`adbe.pkcs7.detached`, `ETSI.CAdES.detached`, and `adbe.pkcs7.sha1` against the SHA-1 of the ranges) with `SignedCms` over the covered bytes. Other sub-filters (`adbe.x509.rsa_sha1`) are "not supported", never "invalid".
  **Integrity, coverage and trust are separate lines.** Integrity says whether the signed bytes still match; coverage says whether the last range reaches the end of the file (trailing whitespace ignored) or changes were appended after signing; trust says whether the signer's certificate chains to a root the platform trusts. A self-signed or unknown signer is "integrity OK, not trusted", not "invalid". Revocation is never checked, no issuer is downloaded (`DisableCertificateDownloads`, `RevocationMode.NoCheck`), and the section says so. Tests use `X509ChainTrustMode.CustomRootTrust` through the `configureChain` seam, never the machine's store.
  Limits: a file over 64 MB is not read (one line says so), 32 signatures are shown and the rest counted, a signature inside a compressed object stream (PDF 1.5) is not found, a `/Contents` written as a literal string is "unreadable", and the signer name, `/Name` and sub-filter come from the file so control and format characters (escape sequences, bidi overrides) are stripped and the text is cut at 200 characters. A `/Contents` string over 512 KB of hex is "unreadable" and is not decoded; the file is read through a capped stream, so one over the limit is refused without being loaded whole. Each signature's `/Name` and `/SubFilter` are read only from its own indirect object, a UTF-16BE `/Name` is decoded, and the signing time comes only from the CMS signing-time attribute (never from `/M`). Certificate expiry is judged at the current time, not at the signing time: the signing time is claimed by the signer, so a signature made while the certificate was valid reads "not trusted: expired" once it lapses. Detached `.asc`/`.sig` signatures beside a PDF stay in the signature dialog (Ctrl+Shift+F7).

The document search index reads e-mail (`.eml`, `.emlx`, `.msg`, `.mbox`), e-books (`.epub`, `.fb2`, `.mobi`, `.azw`,
`.azw3`), XPS and OpenXPS, web archives, iWork documents, vCard and iCalendar files through these same readers (see the
extractors below). The other summaries of this section (shortcuts, bank downloads, Access, the Apple binary formats) do
not feed it.

### Network, security, software-bill, key, mail, R and event-log summaries (`iTerminal.Application.Formats/`)

The F3 viewer shows a summary above the text of these files, which are read by `FileToTextConverterService` before the
PDF branch. Binary formats are summarized and never shown as hex; a file the reader cannot parse falls back to text. That covers any exception from a reader, not only `FormatException` (`IsReaderFailure`): a damaged file can reach an index, a date or a decompressor first. A PDF that cannot be read says whether it is encrypted or damaged, and a picture that cannot be decoded (TIFF has no codec) or declares more than 16384 × 16384 pixels says so.

- **Packet captures** (`Network/PacketCaptureSummary.cs`, `.pcap`, `.cap`, `.pcapng`): the format, link type, packet
  count, protocols (IPv4, IPv6, ARP, TCP, UDP, ICMP, DNS), the top talkers, the first packets one line each and the DNS
  names. Big-endian and nanosecond captures are read from the magic number.
- **Certificate containers** (`Security/PkiContainerSummary.cs`, `.crl`, `.csr`, `.p7b`, `.p7s`, `.p7m`, `.p12`, `.pfx`):
  built on `Asn1/DerReader.cs` (the tag-length-value reader) and `Asn1/PemReader.cs`. A CRL lists the revoked serials
  and reasons; a PKCS #10 request its subject, key and names; a PKCS #7 message its certificates and signers; a PKCS #12
  archive its safe contents and MAC. The PKCS #12 summary never opens the archive or asks for a password.
- **Software bills of materials** (`Sbom/SbomSummary.cs`, `.cdx.json`, `.spdx.json`, `.spdx`): CycloneDX and SPDX, in JSON
  or tag-value form, with the components or packages, their licences and the tools that wrote them.
- **SSH keys and configs** (`Ssh/SshKeySummary.cs`, `.pub`, `.ppk`): the key type, size and SHA-256 fingerprint of a
  public key. An OpenSSH private key shows its header only (the encryption and the public key), never its key material.
  `ssh_config`, `sshd_config`, `authorized_keys` and `known_hosts` are highlighted by name in `SyntaxHighlighter`.
- **Mail headers** (`Mail/MailHeaderSummary.cs`, `.headers`, `.mailheader`): the addresses and subject (RFC 2047 words
  decoded), the route through the `Received` headers, the `Authentication-Results`, `Received-SPF` and DKIM results, and a
  note when the `Reply-To` domain differs from the sender.
- **R serializations** (`R/RSerializationSummary.cs`, `.rds`, `.rdata`, `.rda`): the format (XDR, ASCII or native), the
  writer and reader versions and the native encoding. Gzip-compressed files are inflated only as far as the header; the
  objects are never decoded.
- **BibTeX** (`Bibliography/BibTexSummary.cs`, `.bib`): the entries by type, the string macros, duplicate keys, and the
  entries without a title, author or year.
- **Windows event logs** (`EventLog/EventLogSummary.cs`, `.evtx`): the EVTX version, the chunks, the record identifiers
  and times, and the channels, providers, event IDs and levels. `EventLog/BinXmlReader.cs` decodes the binary XML of each
  record; the message text is not resolved.

Gnuplot (`.gp`, `.gnu`, `.gnuplot`, `.plt`), Julia (`.jl`), mail-header files and patches (`.patch`, `.diff`, coloured
by line: added and removed lines in green and red, hunk and file headers as keywords) are syntax-highlighted by
`SyntaxHighlighter`. The text extensions for the plain-text extractor include these and the public key, PPK and SPDX
files. Tests: `iTerminal.Application.Formats.Test` (`PacketCaptureSummaryTest`, `PkiContainerSummaryTest`, `SbomSummaryTest`,
`SshKeySummaryTest`, `MailHeaderSummaryTest`, `RSerializationSummaryTest`, `BibTexSummaryTest`, `EventLogSummaryTest`),
which read the examples in `Test/FileTypes`, and `SyntaxLanguagesTest` in `iConsole.Test`.

### Code pages in the viewer and the editor (`TextEncodings`)
**F8 / Shift+F8** in the F3 viewer and the code editor (`TextFileEditorDialog`) re-read the text under the next / previous code page (UTF-8, UTF-16, Windows-1250/1251/1252/1253/1254/1257, ISO-8859-1/2/15, DOS 437/852/866, KOI8-R, Shift-JIS, GBK, Korean, Big5); the status bar's encoding indicator shows the current one and the editor saves with it.

- **A file nobody chose a code page for is decoded by `TextEncodings.Decode`**: a BOM decides, else UTF-8 if the bytes are valid UTF-8, else the system's ANSI code page (Latin-1 where there is none). It used to be `Encoding.Default`, i.e. UTF-8 *with replacement characters*, which showed a Windows-1250 file as `�` and — worse — saved it back that way.
- **The XAML F4 editor (`EditorModel`) detects and preserves, but does not switch**: it reads with `TextEncodings.Decode` and saves in the same encoding, byte order mark and line ending, so an unedited save writes the same bytes. It refuses a save that would lose something: a character the encoding cannot hold (the encoder throws, it never best-fits), a file that does not encode back to its own bytes, or a file that could not be read. F4's hex view still edits the bytes.
- **The CSV viewer switches too**: F8 / Shift+F8 re-decode the grid from the file's bytes (`CsvViewerDialog.SwitchEncoding`), not through `Reinterpret`. `TextEncodings.Available` is built after the code page provider is registered by a field initializer ahead of it; a static constructor would register it too late and leave every legacy page out of the cycle.
- **Switching is `TextEncodings.Reinterpret`, in memory**: the lines are turned back into the bytes the current encoding made of them and decoded under the new one. That is exact for what `Decode` yields (valid UTF-8 and single-byte pages round-trip), needs no second read of the file (any drive), and keeps the editor's unsaved edits; the editor counts the file as changed because saving now writes other bytes. Only text is switchable (`FileToTextConverterService.IsEncodingRelevant`): not a hex dump, PDF, Office document, image or binary.

### The F3 music file viewer
F3 on a local audio file opens `MusicViewerDialog` (`iTerminal.Presentation.Xaml/Dialogs/MediaDialogs.cs`): artist, title,
album and format at the top, a progress bar (`ProgressText`) and every tag in a scrollable list
(Space play/pause, Enter from the start, `s` stop, ←/→ seek, +/- volume, `m` mute).

- It plays through the **shared `IMusicPlayerService`**, never a private decoder — otherwise viewing a
  track would start a second stream over whatever the music panels are playing. Starting a file that
  is not queued appends it to the playlist, the same thing choosing it in a panel does, and closing
  the viewer leaves it playing.
- The transport applies only while the player is loaded with *this* file (`CurrentTrack.Path` match),
  so seeking in a viewer opened over a different playing track cannot move that other track.
- The progress bar needs no timer: `Dialog.OnIdle` marks the dialog changed every idle pass, and
  `Draw` reads the player's live position.
- `ViewFileDialogCommand` routes to it only when the file exists locally (`File.Exists`), like the
  Development studio — the player decodes from a path, so an `ssh://` track has nothing to open.

### The music player is two panel drives, not a dialog
Ctrl+F7 (or Ctrl+Shift+M) runs `MusicPanelsCommand`, which points the left panel at `musiccatalog://`
and the right panel at `musicplaylist://`. There is no music dialog: the library and the queue are
drives, so "add this album" is the same F5 that copies a file between any other two panels.

- **`ContentModelMusicPlaylist`** lists the queue, preceded by three control folders — `[Transport]`,
  `[Volume]` and `[Output]` — reachable with the cursor and `Enter`. Every control the dialog
  bound to a key is a row in one of them, which is what makes the drive usable without memorising
  anything. The header carries now-playing plus a progress bar and the footer the volume, repeat,
  shuffle and output device. `Delete` drops a track from the queue (`F8`, "delete the file", stays
  what it always was and is not bound here). `Alt+<text>` filters it, the same type-to-search the
  file panels use: the model overrides the `Filter` setter and rebuilds the listing with only the
  matching tracks — artist, album, title or file name, every word having to match, in any order —
  rather than dimming the rest, because the row wanted among a few hundred tracks is as likely to be
  off-screen as on it. Rows keep their queue position (`PlaylistIndex`, and the number they show), so
  `Enter` and `Delete` still act on the real track; the three control folders stay listed, since they
  are how the panel is operated at all; `Esc` clears it.
- **`ContentModelMusicCatalog`** lists artists at the root, albums one level down, tracks below that.
  Search is the panel's own type-to-search: `Alt+<text>` sets `Filter`, and the model overrides the
  setter to replace the listing with library-wide hits rather than dimming non-matching rows — the
  point of searching a catalog is to reach rows that are not in the current folder. `Esc` clears it.
  The listing is nothing but the folder's own rows: the indexing state lives in the header and the
  footer, which are drawn for every listing anyway. `Ctrl+R` (`Refresh(forceRefresh: true)`) starts a
  re-index on a background task — the footer names that key, since no row does — and the panel
  repaints from `LibraryChanged`.
- **Marking is the catalog's only stateful UI.** `Insert` (`ToggleMusicSelectionCommand`) marks the
  row and steps down, F5 then adds every marked row instead of the cursor row, and the operation
  consumes the marks. The marks live in the *model* as a set of keys (`track <path>` /
  `Artist|Album <artist> <album>`), never on the `MusicEntry` rows: the listing is rebuilt from the
  library on every refresh — several times a second while a scan runs — so anything stored on a row
  would not survive a repaint. `MusicEntry.IsSelected` is projected onto each row as it is built.
  Rows that stand for no tracks (`..`) are stepped over rather than marked, and
  navigating or searching clears the marks, so F5 can never add rows the user cannot see.
- **Navigating clears the filter on both music drives** (`ContentModelMusicBase.SetUrl`). This is not
  cosmetic housekeeping the way it is for a file panel: both models build their *listing* from the
  filter, so one left set across a navigation would have the panel draw the old hits under the new URL.
- Both models derive from `ContentModelMusicBase`, are read-only, refresh synchronously (a playlist
  and an in-memory index cannot approach the 200 ms budget), and are `IDisposable` — they subscribe
  to singletons that outlive them, so `ContentModelService.AddContentModel` disposes the model it
  replaces. That is the only reason content models have a lifecycle at all.
- Artist and album URL segments are percent-escaped (`Uri.EscapeDataString`). This is not cosmetic:
  without it "AC/DC" would parse as an album inside an artist called "AC".
- The commands live in `iTerminal.Presentation/Commands/Music/` and are attached to *every* `ContentBrowser`,
  ahead of the file-system ones. `MusicPanelCommand.FocusedMusicModel` gates them: the focused model
  must be a music model **and** be this browser's own model. Both halves matter — a control-tree walk
  offers a key to the focused control first but then to every control, so without the identity check
  a key the focused panel declined would be picked up by the other panel.

### Document management (`iTerminal.Application/Documents/`, `Services/Documents/`, `iTerminal.Presentation.Xaml/Dialogs/DocumentsDialog.cs`)
Alt+F3 (`DocumentManagerDialogCommand`) opens `DocumentManagerDialog`: a search box, the results, and
an optional preview. Behind it, `DocumentLibraryIndexJob` walks the configured documents folder,
extracts text from every file an extractor understands, and stores both the metadata and the text.

- **Three stores, not one, and the split is the design.** `DocumentEntry` (table `Documents`) is the
  metadata and is mirrored in memory — it is what lists, counts and sorts. `DocumentContentEntry`
  (table `DocumentContents`) is the extracted text, read one row at a time for the preview and never
  held in memory. `DocumentSearchIndex` is a SQLite **FTS5 virtual table** (`DocumentSearch`) and is
  what search actually runs against. The music library keeps everything in memory and searches there;
  that cannot work here, because a music tag is tens of bytes and a document's text is tens of
  kilobytes — the same design over a real documents folder would hold hundreds of megabytes of prose
  in the heap to answer a query SQLite answers from an index. **Consequently `SearchAsync` is
  asynchronous** where `IMusicLibraryService.Search` is not: it hits the database, so the dialog runs
  it on a background task and never from a key handler.
- **The FTS table is invisible to EF Core**, which is why `DocumentSearchIndex` exists as a class
  rather than three methods on the service. The app has no migrations — a model change drops and
  recreates the database — and `EnsureCreated` knows nothing about a virtual table, so every entry
  point calls `EnsureCreated` first, and it rebuilds the index from `DocumentContents` when the
  metadata survived something the index did not. Without that, search would come back empty until the
  next full rescan re-extracted every PDF, which is minutes of work to rebuild something derived from
  what is already stored. There is a LIKE fallback for a SQLite built without FTS5; only that specific
  failure is remembered, so a locked database does not switch full-text search off for the session.
- **The FTS table has a `Meta` column and a key table.** `Meta` holds the file name, relative folder, title and author,
  so one query word can come from the name and another from the text. `DocumentSearchKeys` maps each path to its
  rowid, because FTS5 can delete quickly only by rowid; deleting by the unindexed path read the whole index for every
  document written. A table of the earlier shape is dropped and rebuilt from `DocumentContents`.
- **Paths are compared exactly (`Ordinal`)**, as the database key is. Ignoring case made two files that differ only in
  case, or a case-only rename, produce a duplicate key that failed every later scan.
- **Name and metadata hits are matched in memory and always sort ahead of content hits.** Someone who
  types a file name wants that file, not the twenty documents that mention it. Only the body search
  goes to the database. Both ignore accents.
- **Extractors** (`Documents/Extractors/`) implement `IDocumentTextExtractor` and are chosen by
  extension through `DocumentTextExtractorFactory`. `PlainTextExtractor` (sniffs UTF-8, falls back to
  Latin-1 — never to UTF-8 with replacement characters, since a token containing U+FFFD is one no
  query can match), `MarkupTextExtractor` (a scanner, not a parser: the input is whatever is in the
  folder, and a parser would reject exactly the half-saved files most in need of being searchable),
  `OfficeTextExtractor` (OOXML and OpenDocument are zips of XML — no interop, no package),
  `BinaryOfficeTextExtractor` (the 97–2003 binaries, RTF and the flat `.fod*` files, read by the same
  renderers the F3 viewer uses, so the index and the viewer agree), `PdfTextExtractor`, and the scientific
  readers: `NotebookTextExtractor` (a Jupyter notebook's cells and outputs), `NumPyTextExtractor` (the header of each
  `.npy` array and of each member of an `.npz` archive: type, shape and order, no values) and `MatlabTextExtractor`
  (the variables of a level 5 MAT-file, class and size, zlib elements inflated; a 7.3 file is HDF5 and is reported as
  unsupported). LaTeX, BibTeX, Mathematica and Matrix Market files are plain text for the index. The formats read by the
  viewer's readers share `ReaderTextExtractor` (size cap, the zip-bomb limit for packages, a reader's "[Could not read
  …]" line turned into `Failed` or, after some text, into a note): `MailTextExtractor` (subject as title, sender as
  author; attachments are listed by name, not opened), `EbookTextExtractor`, `XpsTextExtractor` (title, creator, page
  count), `WebArchiveTextExtractor`, `IWorkTextExtractor` (a file that is not a zip is not indexed, because `.key` is also
  a PEM private key) and `ContactCalendarTextExtractor`. None of them returns `Unsupported`, which would make the library
  read the file again on every scan. Extraction is deliberately **synchronous**: it is CPU and disk work with nothing
  to await, and what keeps it off the render thread is that only the indexing job calls it.
- **`PdfTextExtractor` is hand-written for the same reason the ID3 and FLAC readers are.** It scans
  for `stream … endstream` pairs rather than following the xref, which reads damaged and
  incrementally-updated files a strict walk rejects; it inflates Flate streams (with the PNG
  predictor, which object streams use); and it reads the strings the text operators draw. The
  declared `/Length` is only ever a hint, verified against an `endstream` — producers get it wrong.
  A large negative `TJ` adjustment becomes a space, which is how most producers write one. What it
  *cannot* do is map a subset CID font's glyph indices back to characters; rather than index the
  mojibake, `LooksLikeText` checks the result and the document is recorded `Empty` with a note. The
  same note covers scanned PDFs, whose answer is OCR.
- **Images contribute text from two places, kept separate on purpose.** `ImageMetadataReader` reads
  PNG text chunks, JPEG comments, EXIF descriptions and XMP straight from the header bytes — free,
  always works, and for a photograph usually the only text worth finding. OCR is the other, and runs
  only when an `IOcrEngine` reports itself installed. `TesseractOcrEngine` shells out to `tesseract`,
  the same bargain the audio decoders strike with ffmpeg, and probes availability **once** — a scan
  asks per file. It is registered behind `SettingsGatedOcrEngine`, so the extractor only ever asks
  "can this run", never "does the user want it to"; the engine's `DisplayName` distinguishes "off"
  from "not installed", because only one of those is fixed in the settings dialog.
- **Extraction status is stored, not re-derived.** A scanned PDF, a file no extractor handles and a
  file that threw all yield an empty string, and an index that recorded them identically would be
  lying. `DocumentExtractionStatus` plus `ExtractionNote` is what lets the preview pane say *why*
  there is nothing to show instead of drawing a blank the user reads as "still loading".
- **A rescan re-extracts only what moved** (size or last-write time), which matters far more than it
  does for music: re-reading every tag in a music folder is a second, re-extracting every PDF and
  re-OCR'ing every scan is minutes — and the job would do it on every pass. That is also why
  `DocumentLibraryIndexJob`'s intervals are much longer than `MusicLibraryIndexJob`'s (1 hour rescan),
  and why the job polls the folder setting rather than subscribing to it (`ISettingsService` has no
  change notification). Its first scan is on demand, not timed: nothing is walked until the document
  manager is opened (`DocumentManagerDialog.ShowAsync` calls `IDocumentLibraryService.RequestIndexing`).
  The cached table is still read at start-up, so the dialog opens with what was indexed last time.
- An unchanged file is read again when its cached row is stale anyway: the documents folder moved above or below it, an
  extractor now handles its type, or OCR is available for an image that was read without it (the extraction note records
  that OCR ran).
- A linked folder is not followed when it leads into the documents folder, to a folder above it, or to a target another
  link already led to.
- The scan runs in the same two reported stages as the music one (`DocumentIndexingProgress`:
  `Discovering` → `Indexing`), flushes in batches so the dialog fills while a first scan runs, and
  only drops rows for missing files once the whole walk is over. Unlike the music scan, discovery
  counts **every** file rather than only supported ones: an unsupported file is still listed and
  still searchable by name, so hiding it from the denominator would make the count disagree with the
  folder. Progress carries the current file name — the counts alone cannot show which document is
  taking the seconds. Build output, VCS internals, dot-files and Office `~$` lock files are skipped.
- The **documents folder** comes from the `DocumentsFolder` setting (`SettingsDocumentsTabPage`, tab 5
  of the settings dialog), defaulting to the user's Documents folder: the Documents known folder on
  Windows, `Documents` under the home folder elsewhere (`DocumentLibraryService.ResolveDocumentsFolder`).
- **Meaning search (Shift+Alt+F6 in the document manager; Ctrl+Q is not used, because the terminal driver takes it for XON flow control) is a second index beside the FTS table, not a replacement for
  it.** `DocumentVectorIndex` keeps one float32 vector per passage in two raw SQL tables, `DocumentEmbeddings` and
  `DocumentEmbeddingState`, created on demand like the FTS table so the EF model and its stamp are untouched. The
  state table names the model each document was embedded with; a document is pending when it has no state row or
  another model's, so changing `AI:EmbeddingModelId` re-embeds the library and nothing else needs a sweep.
- **Passages are fixed windows, not sentences**: 1,000 characters with 200 overlapping, at most 24 per document
  (`DocumentChunker`), so the first ~19,000 characters of a long document are searchable by meaning and the rest
  are not. A document scores by its best passage, and the result snippet is the start of that passage.
- **The embedding stage runs after the text scan, outside its gate** (`RefreshAsync` → `ScanAsync`, then
  `EmbedPendingAsync`). One document is embedded and saved at a time, inside a transaction that re-checks the text,
  so a file re-extracted meanwhile is dropped and pending again. A failing model sets `SemanticMessage` and stops the
  run; it does not fail the scan or retry each document. `SemanticMessage` never reads the database, so the render
  path may call it. Changed or removed files lose their vectors in `Persist`, in the same transaction as their text.
- **Search is brute force and holds the vectors in memory** once a meaning query has loaded them: about 120 MB for
  10,000 documents at four passages each and 768 dimensions. A snapshot is reused until a write invalidates it, and
  a search that loaded its snapshot before a write does not store it. An approximate index would be the next step if
  the library grows past that.
- **The model is configuration, not a setting, and is never downloaded.** `AI:EmbeddingModelId` (empty = off) goes to
  the same OpenAI-compatible endpoint as the chat model, through `AiChatClientFactory.CreateEmbeddingGenerator`, and
  needs `/v1/embeddings`: Ollama serves it, the Anthropic API does not. Once it is set, the text of every indexed document is
  sent there on each scan, so it is left empty unless that endpoint may see the documents. Without a model `NullDocumentEmbedder` is
  registered, nothing is sent, and the dialog says so.
- **The dialog shows meaning results as a separate list**: name hits are not merged in, and no score cut-off is
  applied, so the top results are the closest passages even when none is close. A meaning search that finds nothing
  because the index is still being built says so beside the count.
- **Tests:** `DocumentChunkerTest`, `DocumentVectorIndexTest` (ranking, model filter, pending, removal, snapshot
  invalidation), `DocumentMeaningSearchTest` (a topic-vector fake embedder: meaning without shared words, incremental
  re-embedding, model change, removal, no model, failing model), `DocumentManagerDialogTest` (Shift+Alt+F6) and
  the original end-to-end test `DialogsTest.ShiftAltF6SwitchesTheDocumentManagerToMeaningSearchAndSaysWhenItIsOff` (removed with the original suite; in git history at `f5e810fe`) in the real app.

### The F3 video and image viewers (`iTerminal.Application.Media.Video/`, `iTerminal.Presentation.Xaml/Dialogs/MediaDialogs.cs`)
F3 on a video (`VideoFileTypes`) opens `VideoFileViewerDialog`; F3 on a picture (`ImageFileTypes`) opens `ImageFileViewerDialog`. Both draw the picture as ASCII art, both need a real local file and ffmpeg/ffprobe on PATH, and `ViewFileDialogCommand` routes video ahead of audio because `.mp4` and `.webm` are in the audio list too.

- **The image viewer draws a real bitmap where the terminal can (Sixel).** Both viewers fall back to ASCII art; only `ImageFileViewerDialog` (and the splash emblem) use Sixel. See "Sixel pictures" in [ui-framework.md](ui-framework.md).
- **ffmpeg does the scaling.** `FfmpegVideoDecoder` pipes `-f rawvideo -pix_fmt rgb24` after a `scale=<columns>:<rows>:flags=area,fps=<rate>` filter, so a frame is exactly the character grid's size (a few kilobytes) and the app never touches full-resolution pixels. The rate is capped at `MaxFrameRate` (24). Seeking and resizing restart the process with `-ss`, like `FfmpegAudioDecoder`. To ffmpeg a picture is a one-frame video, which is why the image viewer reuses the decoder (an animated GIF shows its first frame).
- **`AsciiArt` turns pixels into characters.** The picture is carried by the character — a 70-step luma ramp, dense = bright — because the console only has 16 colours. `Mono` uses white/grey; `Color` picks one of the 16 console colours from which channels are strong (`ColorOf`). `Fit` keeps the picture's shape on cells that are about twice as tall as wide.
- **`VideoPlayer` is one thread and a clock, and the UI never waits on it.** Transport methods record a request and wake the thread; `Draw` reads the latest immutable `VideoFrame`. The clock is the player's own stopwatch, and it is **re-based on the first frame after every reopen**, because starting ffmpeg takes a moment that must not be replayed as a burst of late frames. After a reopen a paused or stopped player reads exactly one frame so the picture follows a seek. A stream that never delivers its first frame is reported as an error and is *not* reopened (end-of-stream otherwise goes back to a stopped first picture, which would loop on a broken file).
- **Sound follows the picture.** `VideoSoundtrack` is a second thread that decodes the audio track with `FfmpegAudioDecoder` into a sink from `IAudioDeviceService`. The dialog's model hands it `VideoPlayer.Clock` on each idle pass: it plays only while the clock runs with a picture on screen, and a new generation (seek, stop, resize) restarts it at the new position, skipping the audio that passed while ffmpeg started. It takes the volume and mute of the shared music player (`m` also mutes the video alone) and pauses the music player when it starts. A file without an audio track, or a machine without an output, shows "no sound".
- **Resizing is driven from `Draw`**: it fits the picture to the room and calls `Resize`, which is a no-op when nothing changed. The image dialog does the same by starting a background load for the newest size only.
- **The transport buttons are mouse-only** (`CanFocus = false`) with the keys bound on the dialog (Space, ←/→, Shift+←/→, Home, `s`, `c`); a focusable button would make Space mean "press the focused button". Clicking the progress bar seeks.
- Tests use `FakeVideoDecoder` (in `iConsole.Test.Core`, internal to the test assemblies), so they need no ffmpeg; the real decoder's output parsing (`ParseProbe`) is tested separately.

#### Picture formats, rotate, flip and stepping through a folder
- **Formats routed in `PictureVideoDecoderFactory`.** Photoshop (`.psd`, `.psb`) is read in-process by `PsdVideoDecoder` / `PsdComposite`: the composite picture after the layers, 8 or 16 bits, RGB, grey, CMYK and indexed colour, raw or PackBits data. ZIP-compressed and other colour modes are refused with a message. Camera raw (`ImageFileTypes.RawExtensions`) is shown as the JPEG preview the camera embedded: `RawPreviewVideoDecoder` takes the largest embedded JPEG that decodes, and sensor data is never demosaiced, so a raw file with no preview is refused. JPEG 2000 (`.jp2`, `.j2k`, `.j2c`, `.jpf`, `.jpx`) goes to ffmpeg with the other bitmaps. HEIC and HEIF (`.heic`, `.heif`, `ImageFileTypes.HeifExtensions`) also go to ffmpeg, which reads the container and decodes the primary HEVC picture; a multi-picture file shows its primary picture only. The netpbm family (`.ppm`, `.pgm`, `.pbm`, `.pam`), PCX, SGI, XBM and XPM, Targa, OpenEXR, Radiance HDR, DPX, QOI, WBMP, JPEG XL and AVIF are in `ImageFileTypes.FfmpegBitmapExtensions` and go to ffmpeg too: `FfmpegBitmapFormatsTest` writes one sample of each with ffmpeg and decodes it, and is inconclusive where this ffmpeg cannot write the format (XPM, here). AVIF and JPEG XL depend on the ffmpeg build having the decoder. The three in-process decoders derive from `BitmapStillDecoder`, which draws one bitmap as a single fitted frame.
- **Rotate and flip are a view, never a write.** `PictureOrientation` is quarter turns plus two mirrors, applied to the decoded pixels after the decoder has drawn the picture. The decoder is asked for the box the turn ends in, transposed, so the picture keeps its shape. Keys: `r` / `l` rotate clockwise / anticlockwise, `h` / `v` mirror horizontally / vertically. A turn redoes the decode (`_requested` reset), and a new picture starts unturned.
- **Previous and next** (Left / Right, Space / Backspace) step through `PictureFolder.PicturesBeside`: the picture files of the same folder by name, without case, wrapping at either end. The folder is listed on a worker thread at `ShowFile`, and `StepAsync` awaits that listing, so a remote or archive path (which fails the `File.Exists` routing) never reaches it. A folder with one picture beeps. The header shows the position (`3/12`).
- **Tests:** `PsdCompositeTest` (synthetic files: raw, RLE, 16-bit, grey, CMYK, indexed, version 2, refusals, the decoder on disk), `RawPreviewVideoDecoderTest` (JPEG candidates, the largest decodes, no preview), `PictureOrientationTest` (every turn and mirror on known pixels), `PictureFolderTest`, `ImageFileTypesTest`, and `ImageFileViewerTurnAndStepTest` (the keys, the redraw, wrapping, the beep). `Test/FileTypes/example.dng` has no embedded JPEG, so it is refused; no real Photoshop file was available, so PSD is verified against the specification-based synthetic files only.

### Viewer navigation, image metadata and audio tags
- **Wrap (F2)**: `TextViewerControl.WrapLines` breaks long lines to the view's width. Its vertical scroll counts screen
  rows (`ScreenRows`), the cursor stays on its line, and a line's rows are highlighted together. Only the viewer wraps; the
  editor keeps lines whole. Hex mode has no wrap.
- **Go to line (F5)**: `GoToLineDialog` takes a number and calls `TextViewerControl.ShowLine`, which puts the line a third
  of the way down the view. A number past the end goes to the last line.
- **Search hits**: F3 and Ctrl+F3 step through the hits and reveal them through `ShowLine`, so a wrapped hit is shown on its
  own row. The status bar's counter reads "Hit n/N": n is the hit the cursor is on, or the last one before it.
- **Scrolling**: Down stops with the last line at the bottom of the view (no blank rows below it), the wheel moves the
  *view* three rows (the cursor only goes along when the view would leave it behind), Home / End (Ctrl+Home / Ctrl+End in
  the editor, where they belong to the line) go to the top and the bottom of the file, and `SyncScrollableSize` keeps the
  scrollable size in step with text that arrives after the layout or is re-read under another code page.
- **Syntax colouring**: `SyntaxHighlighter.ForFile` picks a `SyntaxLanguage` from the file name (`Dockerfile`,
  `Makefile`, `.bashrc`, `.gitignore`) or else the extension, and `Tokenize` splits a line into keyword / string /
  comment / number spans; the viewer and the editor both set `Syntax` from the file's path. A block comment is looked for
  in the 400 lines above the first row on screen, so drawing never reads the whole file. **Wrapped text is coloured too**
  (`DrawWrapped`): a line is tokenized once however many rows it wraps to and each row takes the part of the spans that is
  its own; the cursor's row keeps the cursor colours in both views.
- **Editor history, replace and bookmarks** (`TextEditorControl`): Ctrl+Z undo, Ctrl+Y / Ctrl+Shift+Z redo — every key is
  recorded as a before/after text snapshot, typing that runs on is one step, 200 steps are kept. Ctrl+R opens
  `ReplaceTextDialog` (Replace = next occurrence from the cursor, wrapping; Replace all = one undo step; Match case).
  Ctrl+F2 sets or clears a bookmark on the cursor's line, F9 / Shift+F9 go to the next / previous one; bookmarks move with
  their lines (`ShiftBookmarks` compares the text before and after) and are drawn as a coloured row.
- **Editor basics** (`TextEditorControl`, `TextFileEditorDialog`): **Tab** puts spaces up to the next multiple of 4 (a tab
  character is drawn one cell wide) and, with a selection, indents every line it touches; **Shift+Tab** takes one step off.
  The dialog forwards Tab to the editor, so it never moves focus to the status bar. **Enter keeps the indent** of the line
  it splits (only the part before the cursor). **Ctrl+S** saves as F2 does; **F5** goes to a line.
- **Saving keeps the file as it was read.** `LineEndings.Detect` records the break the file uses most (`\r\n`, `\n`, `\r`) in
  `ITextModel.LineEnding` and `SaveCommand.WriteAsync` joins with it, with the code page the file was read with. It used to
  join with `Environment.NewLine`, so opening an LF file on Windows and saving it rewrote every line as CRLF.
- **Line commands** (`TextEditorControl`): Ctrl+Shift+U / Ctrl+Shift+J upper- or lower-case the selection (nothing selected, nothing
  changes); Ctrl+Shift+S / Ctrl+Shift+D sort the selected lines, or the whole file with nothing selected (ordinal, stable);
  both are one undo step. Ctrl+Shift+E moves the line ending CRLF → LF → CR; it is not in the undo history, and the title shows
  the current one (`LineEndingName`). Ctrl+Shift+H marks every match of the selection (one line) or of the last search with a
  `DecorationSet` source `MarkAllSource`; a second press on the same text clears it, and any edit clears it. These keys are
  consumed even when they do nothing, so they never reach another control.
- **Hex view** (`HexEditorControl`, F4 inside the editor). F4 switches between the text and the bytes of the file. Typing a hex digit overwrites the high nibble of the byte under the cursor, the next digit the low one; the length never changes. The bytes shown are the file's, or, when the text has unsaved edits, the bytes that text would be saved as. Saving in the hex view writes the bytes as they are. Leaving the hex view after an edit decodes the bytes as text only when encoding that text again gives the same bytes (`TextFileEditorDialog.TryDecodeExactly`: the byte order mark and the line break kept as the file had them, mixed breaks and bytes invalid in the code page refused); otherwise the editor stays in the hex view and the title says why. Overwriting is the only edit: there is no insert or delete, and no undo in the hex view. Backups (`EditorBackupStore`) are not kept while bytes are edited.
- **Binaries open in the hex view.** F4 on a local file the text editor does not take (not on the `SupportedExtensions` list, and no editor plug-in) opens it as bytes, up to `TextFileEditorDialog.MaxHexBytes` (64 MiB, the whole file is held in memory). A binary's text is never read, and it is never saved as the text of its decoding: it leaves the hex view only when it reads back unchanged.
- **Reload when the file changes on disk** (`TextFileEditorDialog.OnIdle` → `CheckDiskAsync` / `ApplyDiskChange`): every 2 s
  a worker stats the file (`StampOf`: write time and size, local `file://` files only) and reads it only when the stamp moved.
  The text is put in on the UI thread. A clean editor reloads (`ReplaceAllText`, which drops the history and bookmarks); an
  edited one keeps its edits and its title says "changed on disk" until it is saved. A save records the new stamp, so the
  editor's own write is not read back.
- **Closing a changed file asks** (`UnsavedChangesDialog`: S save, D discard, C or Esc cancel). `TextFileEditorDialog.Close`
  is the one place Esc, the Close button and F10 reach; a read-only editor closes at once. A save that fails keeps the editor
  open with the reason in the title. `PendingClose` is the test seam.
- **Image metadata (`i` in the image viewer)**: `ImageInfoReader` reads a 1 MB prefix of a PNG, JPEG, GIF, BMP, WebP or
  TIFF file: its format and dimensions, PNG text chunks and JPEG comments, and the EXIF fields (make, model, lens,
  exposure, aperture, focal length, ISO, date taken, GPS position and altitude). Nothing is decoded; the dialog scrolls the
  list with the arrow and page keys.
- **Image text (`e` in the metadata view)**: `ImageMetadataEditorDialog` edits the description, artist, copyright and comment
  of a JPEG or PNG, prefilled from `ImageMetadataEdit.From`, which maps the EXIF tags and the PNG keywords (Author is the
  artist). `ImageMetadataWriter` rebuilds the file in memory: in a JPEG it rewrites the three EXIF text tags of the first
  directory and the COM comment, and re-serialises the rest of the EXIF block (camera, exposure, GPS) with its offsets moved;
  in a PNG it drops the tEXt/iTXt chunks with those keywords and writes new ones before the first IDAT, as tEXt for Latin-1
  text and as iTXt in UTF-8 otherwise, with the CRC-32 computed. The picture data is copied byte for byte. EXIF and comment
  text are UTF-8. Other formats are refused. The file is replaced through `FileReplacement`, and the metadata is read again
  after a save.
- **Strip Metadata (Edit menu)** runs `ImageMetadataWriter.Strip` over the marked pictures in one run; see file-operations.md.
- **Audio tags (`e` in the music viewer)**: `MusicTagEditorDialog` edits title, artist, album, year, track, genre and
  comment of an MP3 or FLAC. `AudioTagWriter` rewrites only the tag block: in an MP3 the ID3v2 block (other frames such as
  cover art, and comments with a description, are kept, and the audio is copied byte for byte); in a FLAC the Vorbis comment
  block (other comments and metadata blocks are kept). The file is written beside the original and moved over it, so a
  failed save leaves the original intact. ID3v2.2 tags and other formats are not written.
- **Volume keys** (`MusicVolumeCommand`): `+`/`=` and `-` change the volume whether or not Shift is held, as on most layouts the main-row + is Shift with =; the keypad's + and - work too.

### Voice input (`iTerminal.Application.Media.Speech/`, `iTerminal.Infrastructure/Speech/`)
- **The engine is `iTerminal.Application.Media.Speech/`:** the microphone recorders (`ProcessMicrophoneCapture` for parecord, arecord and ffmpeg on macOS; `WinMmMicrophoneCapture` for waveIn), the PCM format in `Pcm`, and `WhisperRecognizer` (whisper.cpp through Whisper.net, on the CPU). It references only `iConsole` and the two Whisper packages, which ship with the application.
- **The service stays in `iTerminal.Infrastructure/Speech/`:** `SpeechToTextService` runs one recording at a time, transcribes it and hands the text to the AI prompt bar, with `ISpeechToTextService` and `SpeechState`. It uses Serilog and the notification service, so it is app behaviour.
- **The seams:** `WhisperRecognizer` reads the model through `IWhisperModelLocator`, which `WhisperRuntimeDependency` implements (the model is a runtime dependency, see [runtime-dependencies.md](runtime-dependencies.md)). `MicrophoneCaptureFactory` takes the program finder as a constructor argument, and the application passes `GitRuntimeDependency.FindOnPath`. On macOS the Homebrew directories are searched after the PATH.
- **Tests:** `iTerminal.Application.Media.Speech.Test` covers the recorders, the Whisper marker filter, the missing-model refusal and the macOS finder. `SpeechToTextServiceTest` stays in `iTerminal.Core.Test`. The end-to-end suite replaces the recogniser and the factory with sandbox services, so `WhisperRecognizer` is never built there.
