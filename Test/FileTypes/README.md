# File type examples

One small example file for each format iTerminal reads, named `example.<extension>` (compound archive endings keep
their full name, such as `example.tar.gz`). The original files in this folder (`iTerminal.zip`, `PDF-Test.pdf`,
`test.sh`, `test.cmd`, `test.ps1`) are used by the tests and are kept as they are. `iTerminal.zip` holds `iterminal-sample.mp3`, a short tune written for iTerminal (tagged as such), and `iterminal-sample.png`, a generated picture, in place of a commercial recording and a photograph.

What is here:

- **Archives:** zip, 7z, rar, iso, tar and its compressed forms (gz, tgz, bz2, tbz2, tbz, xz, txz), and single-file
  streams (gz, bz2, xz, lzma). The archives contain `example.txt`, `example.csv` and `example.png`.
- **Images:** png, jpg, jpeg, gif, bmp, webp, tif, tiff (each shows the text "iTerminal example"), svg, ico, cur, heic
  and heif (a 64x64 picture of the same image), and dng (a TIFF with the DNG tags and a 16-bit RGGB mosaic).
- **Video:** mp4, m4v, mkv, avi, mov, webm, wmv, flv, mpg, mpeg, ogv, 3gp, mts, m2ts. Two seconds each, 320x240.
- **Audio:** wav, mp3, flac, ogg, opus, m4a, aac, wma, aiff and the other containers and telephony formats listed in
  `AudioDecoderFactory`, each a two-second 440 Hz tone. Written by ffmpeg: gsm, g723_1, aptxhd, thd, truehd, mlp and
  dts (5.1). Also dsf and dff (1-bit DSD, one second), qoa and vag (both decoded by ffmpeg back to the samples the
  encoder produced).
- **Tracker modules:** mod (ProTracker), m15 and stk (15-sample files, the same bytes), nst (a 31-sample file with the
  NoiseTracker `N.T.` signature), s3m (Scream Tracker 3), xm (FastTracker 2), it and mptm (Impulse Tracker; an MPTM is
  OpenMPT's IT-based format, so the mptm file is an IT file under that name), and stm (Scream Tracker 2). Each was
  loaded by libopenmpt, which named the format and played a note.
- **Documents:** pdf, docx, docm, dotx, dotm, xlsx, xlsm, xltx, xltm, pptx, pptm, potx, potm, ppsx, ppsm, odt, ott, ods,
  ots, odp, otp, odg, otg, and the older binary formats doc, xls, ppt (converted by LibreOffice), rtf, xps, oxps and epub.
- **macOS packages:** dmg (a compressed disk image, UDZO, made with `hdiutil create` from a folder of two small files; the
  partition table is shown, and the APFS partition's files are not listed) and pkg (a flat installer package made with
  `pkgbuild` from a payload of two files and a preinstall script: the identifier `org.example.iterminal.sample`, version
  1.0, install location `/`). Both were written by Apple's own tools.
- **Apple binary and compiled formats:** ttc (a collection of two faces, the sample TrueType font and the sample OpenType
  font, with the table data each face shares; built from `example.ttf` and `example.otf` by a script that writes the
  `ttcf` header), dfont (a Mac resource fork with the two fonts as `sfnt` resources, named `Sample Sans` and unnamed, and
  one `STR ` resource, in the resource-fork layout), icns (an icon file made with
  `iconutil -c icns` from an iconset of four generated PNG pictures, 16 to 128 pixels, with their @2x forms), scpt (an
  AppleScript compiled with `osacompile` from a short script with a handler and a dialog), webarchive (a Safari web archive
  made with `textutil -convert webarchive` from a small HTML page with a list), car (an asset catalog, the BOMStore with its
  CoreUI header and named blocks; written by a script, because `actool` is not on the machine that made the set), nib
  (an Interface Builder nib, the NIBArchive header and key table; written by a script, because `ibtool` is not there
  either), emlx (an Apple Mail message: the length line, an RFC 822 message and a property list trailer; written by a
  script, not by Mail), and storyboardc (a compiled storyboard folder: a binary `Info.plist` and one scene nib, written
  by a script like the nib).
- **E-mail and e-books:** eml, msg (an Outlook message in an OLE compound file, with subject, body, sender and
  recipient), fb2, epub, mobi and azw (an uncompressed MOBI book, the same bytes under both names).
- **Databases:** sqlite, sqlite3, db and db3 (a SQLite file with one table of two rows).
- **Personal finance:** ofx (an OFX 1.02 SGML bank statement from Example Bank: a checking account with four transactions, a check number, a memo, an `&amp;` in a payee name, and the ledger and available balances), qfx (an OFX 2.2 XML credit-card statement in the Quicken form, in EUR, with three transactions and the sign-on's `INTU.BID`) and qif (a Quicken Interchange Format file: the `!Account` block, bank transactions in US date form with a split transaction, and a category list). All three were written by hand from the format descriptions, not exported from a bank or Quicken, and the names and numbers are made up. F3 shows the summary, the accounts and the transactions.
- **Network logs:** har (an HTTP Archive 1.2 export: a page, a JSON API call with a query string, a failed login POST, a base64 PNG, a 404 and a stylesheet; F3 shows it as a list of requests).
- **Columnar data:** parquet (an Apache Parquet file written by pyarrow: five rows, with an integer, a string with a null, a float with a null, a boolean, a date and a list column; F3 shows it as a grid of its first rows).
- **Scientific data:** h5, hdf5, hdf, he5 (the same HDF5 file under each extension: an HDF5 file with a 3 x 4 x 5 cube whose cells are `100 i + 10 j + k`, an integer vector, two strings and a matrix in a group; F3 shows it as a grid).
- **Binaries:** dll and exe (a small .NET library and console program), and so (a small ELF shared library).
- **Text, code and markup:** the plain text and source formats the text extractor reads (txt, md, csv, json, yaml,
  srt, vtt, the programming languages listed in `PlainTextExtractor`, and so on), and the markup formats (html, xml,
  xaml, rss, atom, csproj, slnx, config, xsd, xsl, xslt, props, targets, nuspec, resx, plist, sln).
- **Fonts:** ttf (TrueType outlines) and otf (CFF outlines), each a font named Sample Sans with three glyphs (A, B and a space)
  made for these tests by fontTools, so no third-party font is redistributed. F3 shows its names, metrics and a preview.
- **Photoshop:** psd, a 6 x 4 RGB picture, 8-bit, RLE compressed, with one layer. F3 shows its header and the picture as text art.
- **dBase tables:** dbf, a dBase III table with text, number, date, logical and memo fields, a Windows-1252 language byte, and
  one record marked deleted (not shown). F3 shows the records as a grid.
- **Proofs:** lean, a Lean 4 file (the core library only, no Mathlib) that defines the sum of the first n odd numbers and
  proves by induction that it is n squared, with a checked example for n = 10. F3 colours it with the Lean highlighting.
- **Playlists:** m3u, m3u8.
- **Notebooks and arrays:** ipynb (a Jupyter notebook: a markdown cell, two code cells with output, an error with colour codes, and a raw cell; F3 shows it as JSON, and the document index reads its cells and outputs), npy (a 3 x 4 float64 array written by NumPy) and npz (a compressed archive with `weights`, a float32 2 x 3 array, and `labels`, an int64 vector of five).
- **MATLAB:** mat (a level 5 MAT-file, zlib-compressed, written by SciPy: a 3 x 3 double matrix, the char string `iTerminal`, an int32 scalar and a 1 x 2 cell array). The document index lists the variables; MATLAB 7.3 files, which are HDF5, are read by the HDF5 viewer.
- **Mathematics and logic:** tex (a LaTeX article with sections, equations, a proof, a list and a bibliography), bib (a BibTeX file with a book, an article, an inproceedings entry and a misc entry, with a `@string` macro), mtx (a Matrix Market coordinate file written by SciPy: a 4 x 4 sparse matrix with six entries), wl (a Wolfram Language package with a public function, a private helper and a check) and nb (a Mathematica notebook with a title, a text cell, two input cells and an output cell). The `.nb` and `.wl` files were written by hand and were not opened in Mathematica, so they are examples of the syntax, not of a file that Mathematica saved.
- **Checksums and signatures:** `example.zip.md5`, `.sha1`, `.sha256`, and detached signatures of `example.txt`
  (`.asc`, `.sig`, `.gpg`, `.sign`). The signing key was temporary, so the signatures cannot be verified by a keyring.

Not included (the viewer lists these, but no example could be produced without faking the file):

- **Tracker modules** the libopenmpt decoder reads but this folder has no writer for: mtm (libopenmpt names the format,
  but the sample plays silent), 669, amf, ams, dbm, digi, dmf, dsm, dtm, far, gdm, imf, j2b, mdl, med, mms, mt2, plm,
  psm, ptm, sfx, sfx2, st26, stp, ult, umx, wow, and the compressed wrappers mmcmp, mo3 and xpk. Oktalyzer (okt) was
  written and named by libopenmpt, but it plays silent, so it was left out. pt36 has the same bytes as mod.
- **Decoder-only audio and game formats** (no encoder or spec-level writer here): ape, mpc, ac4, dtshd, tak, oma, omg,
  aa, aa3, aax, acm, aea, afc, apc, avr, mca, dss, lc3, msbc, tco, rco, g728, g729, ivr, laf, wa, genh, brstm, bfstm,
  bcstm, hca, binka, bonk, xvag, wsd, xmd, vqf, vql, vqe, rka, mtaf.
- **msg:** written (see above). **cab:** no CAB writer was available.

Network, security, software-bill, key, mail, R, Julia, Gnuplot and event-log examples (all synthetic; the names and
addresses are documentation values, such as `example.test`, `192.0.2.0/24` and `example.org`):

- **example.pcap, example.pcapng:** the same 13 packets (ARP, DNS, TCP, ICMP and IPv6 UDP) written in the libpcap and
  pcapng layouts. The pcapng file carries an interface block, an interface statistics block and a packet comment.
- **example.crl, example.csr, example.p7b, example.p7s, example.p7m, example.p12:** a revocation list with one revoked
  serial (reason keyCompromise), a PKCS #10 request with DNS and IP names, a PKCS #7 certificate bundle, a detached
  signed message, an enveloped message and a PKCS #12 archive holding certificates only. They were made with `openssl`
  from a throwaway example CA. Its private keys are not in the repository, and the PKCS #12 file has no key bag.
- **example.cdx.json, example.spdx.json, example.spdx:** a CycloneDX 1.5 document, an SPDX 2.3 JSON document and the
  same SPDX document in tag-value form.
- **example.pub** (Ed25519) and **example-rsa.pub** (RSA, 2048 bits): OpenSSH public keys with comments. No private key is
  committed; the private key summary is tested with a synthetic unencrypted key built in the test.
- **example.sshconfig, example.headers, example.gp, example.jl:** an OpenSSH client configuration, a mail header block
  (three hops, SPF, DKIM and DMARC results, an RFC 2047 encoded subject and a Reply-To domain that differs from the
  sender), a Gnuplot script and a Julia file.
- **example.rds, example.rdata:** R serializations in XDR form, gzip-compressed. The headers record R 4.3.2 as the writer.
  The objects are not decoded.
- **example.evtx:** one chunk of 175 records from the Microsoft-Windows-Time-Service channel. The computer name in the
  records was replaced with `EXAMPLE`, so the chunk checksums no longer match; the summary does not verify them.
