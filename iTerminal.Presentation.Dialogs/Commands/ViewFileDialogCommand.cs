using iTerminal.Presentation.Services.DialogCommands;
using iTerminal.Presentation.Dialogs.Viewers;
using iTerminal.Application.Formats.Certificates;
using iConsole.Commands;
using iConsole.Data;
using iTerminal.Application.Formats.Csv;
using iTerminal.Application.Formats.Executables;
using iTerminal.Application.Formats.Hdf;
using iTerminal.Application.Formats.Har;
using iConsole.Dialogs;
using iTerminal.Application.Formats.Json;
using iTerminal.Application.Formats.Parquet;
using iTerminal.Application.Formats.Markdown;
using iTerminal.Application.Formats.Dbf;
using iTerminal.Application.Formats.Yaml;
using iTerminal.Application.Formats.Toml;
using iTerminal.Application.Formats.Sqlite;
using iTerminal.Application.Formats.Xml;
using iTerminal.Application.Formats.Xps;
using iConsole.Interfaces;
using iConsole.Viewers;
using iTerminal.Application.Media.Audio;
using iTerminal.Application.Extensions;
using iTerminal.Presentation.Dialogs.Music;
using iTerminal.Presentation.Dialogs.Video;
using iTerminal.Presentation.Dialogs.Web;
using iTerminal.Presentation.Model.ContentModels;
using iTerminal.Domain.Model.ContentModels;
using iTerminal.Presentation.Model.Web;
using iTerminal.Application.Media.Video;

namespace iTerminal.Presentation.Commands;

[CommandKind(DialogCommandKind.ViewFileDialog)]
public class ViewFileDialogCommand(
    FileViewerDialog fileViewerDialog,
    IContentModelService contentModelService,
    ISolutionDialogFactory? solutionDialogFactory = null,
    MusicFileViewerDialog? musicFileViewerDialog = null,
    VideoFileViewerDialog? videoFileViewerDialog = null,
    ImageFileViewerDialog? imageFileViewerDialog = null,
    XmlViewerDialog? xmlViewerDialog = null,
    JsonViewerDialog? jsonViewerDialog = null,
    CsvViewerDialog? csvViewerDialog = null,
    WebBrowserDialog? webBrowserDialog = null,
    SqliteViewerDialog? sqliteViewerDialog = null,
    HdfViewerDialog? hdfViewerDialog = null,
    ExecutableAnalysisDialog? executableAnalysisDialog = null,
    XpsViewerDialog? xpsViewerDialog = null,
    CertificateViewerDialog? certificateViewerDialog = null,
    HarViewerDialog? harViewerDialog = null,
    ParquetViewerDialog? parquetViewerDialog = null,
    iTerminal.Presentation.Dialogs.Viewers.MarkdownViewerDialog? markdownViewerDialog = null,
    iTerminal.Presentation.Dialogs.Viewers.YamlViewerDialog? yamlViewerDialog = null,
    iTerminal.Presentation.Dialogs.Viewers.TomlViewerDialog? tomlViewerDialog = null,
    iTerminal.Presentation.Dialogs.Viewers.DbfViewerDialog? dbfViewerDialog = null,
    FileViewerRegistry? fileViewers = null) : Command
{
    private readonly FileViewerRegistry? _fileViewers = fileViewers;
    private readonly HarViewerDialog? _harViewerDialog = harViewerDialog;
    private readonly iTerminal.Presentation.Dialogs.Viewers.MarkdownViewerDialog? _markdownViewerDialog = markdownViewerDialog;
    private readonly iTerminal.Presentation.Dialogs.Viewers.YamlViewerDialog? _yamlViewerDialog = yamlViewerDialog;
    private readonly iTerminal.Presentation.Dialogs.Viewers.TomlViewerDialog? _tomlViewerDialog = tomlViewerDialog;
    private readonly iTerminal.Presentation.Dialogs.Viewers.DbfViewerDialog? _dbfViewerDialog = dbfViewerDialog;
    private readonly WebBrowserDialog? _webBrowserDialog = webBrowserDialog;
    private readonly VideoFileViewerDialog? _videoFileViewerDialog = videoFileViewerDialog;
    private readonly ImageFileViewerDialog? _imageFileViewerDialog = imageFileViewerDialog;
    private readonly FileViewerDialog _fileViewerDialog = fileViewerDialog;
    private readonly IContentModelService _contentModelService = contentModelService;
    private readonly ISolutionDialogFactory? _solutionDialogFactory = solutionDialogFactory;
    private readonly MusicFileViewerDialog? _musicFileViewerDialog = musicFileViewerDialog;
    private readonly XmlViewerDialog? _xmlViewerDialog = xmlViewerDialog;
    private readonly JsonViewerDialog? _jsonViewerDialog = jsonViewerDialog;
    private readonly CsvViewerDialog? _csvViewerDialog = csvViewerDialog;
    private readonly SqliteViewerDialog? _sqliteViewerDialog = sqliteViewerDialog;
    private readonly HdfViewerDialog? _hdfViewerDialog = hdfViewerDialog;
    private readonly ExecutableAnalysisDialog? _executableAnalysisDialog = executableAnalysisDialog;
    private readonly XpsViewerDialog? _xpsViewerDialog = xpsViewerDialog;
    private readonly CertificateViewerDialog? _certificateViewerDialog = certificateViewerDialog;
    private readonly ParquetViewerDialog? _parquetViewerDialog = parquetViewerDialog;

    public override string Title => "View";
    public override string Description => "Open the selected file in the viewer.";

    public override Key? Key { get; init; } =
        new Key(ConsoleKey.F3, false, false, false);

    public override bool CanExecute()
    {
        if (!string.IsNullOrEmpty(_contentModelService.FocusedFileUrl?.Path))
        {
            try
            {
                var url = _contentModelService.FocusedFileUrl;
                var model = _contentModelService.GetFocusedModel();
                if (url is not null && model is not null && ContentModelListing.FileIsShown(model, url))
                {
                    return IsVideoFile(url) || IsImageFile(url) || IsMusicFile(url) || IsSupportedFileType(url.Extension)
                        || _fileViewers?.HasCandidate(url) == true;
                }
            }
            catch
            {
                // Deliberately ignored: the failure leaves nothing to undo, so the operation is best effort.
            }
        }
        return false;
    }

    private static bool IsSupportedFileType(string extension) =>
        extension.ToLowerInvariant() switch
        {
            "mp3" or "wav" or "ogg" or "flac" or
            "mp4" or "avi" or "mkv" or "mov" or
            "zip" or "tar" or "gz" or "7z" or "rar" or "bz2" or "tbz2" or "tbz" or
            "bin" => false,
            _ => true
        };

    /// <summary>
    /// Audio files open in the music viewer, but only when they resolve to a real local file: the
    /// player decodes from a path, so a track on an SSH or SMB drive has nothing for it to open —
    /// the same restriction the Development studio has.
    /// </summary>
    private bool IsMusicFile(Url url) =>
        _musicFileViewerDialog is not null
        && AudioDecoderFactory.IsAudioFile(url.Path)
        && File.Exists(url.Path);

    /// <summary>Video and pictures are decoded by ffmpeg from a path, so like audio they need a real local file.</summary>
    private bool IsVideoFile(Url url) =>
        _videoFileViewerDialog is not null
        && VideoFileTypes.IsVideoFile(url.Path)
        && File.Exists(url.Path);

    private bool IsImageFile(Url url) =>
        _imageFileViewerDialog is not null
        && ImageFileTypes.IsImageFile(url.Path)
        && File.Exists(url.Path);

    private static bool IsSolutionFile(string extension) =>
        extension.ToLowerInvariant() is "slnx" or "sln";

    public override async Task ExecuteAsync(object? args)
    {
        if (_contentModelService is null)
        {
            return;
        }

        var focusedFileUrl = _contentModelService.FocusedFileUrl;

        // A registered viewer plug-in is offered the file first, so it can take over a format the built-in viewers below read.
        if (focusedFileUrl is not null && await TryOpenWithPluginAsync(focusedFileUrl))
        {
            return;
        }

        // Solution files open in the Development studio (project list + dotnet build/test/run),
        // but only when they resolve to a real local file — dotnet can't act on a remote path.
        if (_solutionDialogFactory is not null
            && focusedFileUrl is not null
            && IsSolutionFile(focusedFileUrl.Extension)
            && File.Exists(focusedFileUrl.Path))
        {
            var solutionDialog = _solutionDialogFactory.Create(focusedFileUrl.Path);
            await (Control?.ShowDialogAsync(solutionDialog) ?? Task.CompletedTask);
            return;
        }

        // An XML document opens in the XML viewer, from any drive: it is read through the file system like text.
        if (_xmlViewerDialog is not null
            && focusedFileUrl is not null
            && XmlFileTypes.IsXmlFile(focusedFileUrl.Path))
        {
            _xmlViewerDialog.Url = focusedFileUrl;
            await (Control?.ShowDialogAsync(_xmlViewerDialog) ?? Task.CompletedTask);
            return;
        }

        // An HTML page (.html, .htm, .xhtml) is meant to be browsed, not read as markup: it opens in the
        // Web Browser. The browser loads it from disk, so it needs a real local file.
        if (_webBrowserDialog is not null
            && focusedFileUrl is not null
            && HtmlFileTypes.IsHtmlFile(focusedFileUrl.Path)
            && File.Exists(focusedFileUrl.Path))
        {
            _webBrowserDialog.StartAddress = iTerminal.Presentation.Model.Web.WebAddress.FileUrl(focusedFileUrl.Path);
            await (Control?.ShowDialogAsync(_webBrowserDialog) ?? Task.CompletedTask);
            return;
        }

        // A CSV or TSV file opens in the grid viewer, from any drive: it is read through the file system like text.
        if (_csvViewerDialog is not null
            && focusedFileUrl is not null
            && CsvFileTypes.IsCsvFile(focusedFileUrl.Path))
        {
            _csvViewerDialog.Url = focusedFileUrl;
            await (Control?.ShowDialogAsync(_csvViewerDialog) ?? Task.CompletedTask);
            return;
        }

        // A HAR file (a browser's network log) opens in the request viewer, from any drive, like JSON: it is read through the file system.
        if (_harViewerDialog is not null
            && focusedFileUrl is not null
            && HarFileTypes.IsHarFile(focusedFileUrl.Path))
        {
            _harViewerDialog.Url = focusedFileUrl;
            await (Control?.ShowDialogAsync(_harViewerDialog) ?? Task.CompletedTask);
            return;
        }

        // A certificate file (.pem, .crt, .cer, .der) opens in the certificate viewer when it is a local file. The command does
        // no read: the viewer reads in the background, and when the file holds no certificate its own apply step closes it and
        // calls back here for the text viewer. A remote file, or a command with no screen, is text as before.
        if (_certificateViewerDialog is not null
            && focusedFileUrl is not null
            && focusedFileUrl.ContainerType == ContainerType.FileSystem
            && CertificateFileTypes.IsCertificateFile(focusedFileUrl.Path)
            && File.Exists(focusedFileUrl.Path)
            && Control is { } control)
        {
            Url certificateUrl = focusedFileUrl;
            _certificateViewerDialog.Url = certificateUrl;
            _certificateViewerDialog.OnFallback = () => ShowTextViewerAsync(certificateUrl);
            await control.ShowDialogAsync(_certificateViewerDialog);
            return;
        }

        // An XPS or OpenXPS package opens in the XPS viewer, from any drive: it is read as bytes like an XML document.
        if (_xpsViewerDialog is not null
            && focusedFileUrl is not null
            && XpsFileTypes.IsXpsFile(focusedFileUrl.Path))
        {
            _xpsViewerDialog.Url = focusedFileUrl;
            await (Control?.ShowDialogAsync(_xpsViewerDialog) ?? Task.CompletedTask);
            return;
        }

        // A SQLite database opens in the database viewer, only when it is a local file: SQLite opens a path, so a remote
        // database falls through to the generic text viewer, as it did before.
        if (_sqliteViewerDialog is not null
            && focusedFileUrl is not null
            && SqliteFileTypes.IsSqliteFile(focusedFileUrl.Path)
            && File.Exists(focusedFileUrl.Path)
            // A .db file that is not SQLite (a Thumbs.db, say) is read by the generic viewer, as it always was. The header read
            // runs on a worker thread.
            && await Task.Run(() => SqliteFileTypes.FileHasSqliteHeader(focusedFileUrl.Path)))
        {
            _sqliteViewerDialog.Url = focusedFileUrl;
            await (Control?.ShowDialogAsync(_sqliteViewerDialog) ?? Task.CompletedTask);
            return;
        }

        // An HDF5 file opens in the HDF5 viewer, only when it is a local file: PureHDF opens a path, so a remote file falls
        // through to the generic text viewer. A .hdf file that is not HDF5 (HDF4 is a different format) is read by the generic
        // viewer, as it always was. The signature read runs on a worker thread.
        if (_hdfViewerDialog is not null
            && focusedFileUrl is not null
            && HdfFileTypes.IsHdfFile(focusedFileUrl.Path)
            && File.Exists(focusedFileUrl.Path)
            && await Task.Run(() => HdfFileTypes.FileHasSignature(focusedFileUrl.Path)))
        {
            _hdfViewerDialog.Url = focusedFileUrl;
            await (Control?.ShowDialogAsync(_hdfViewerDialog) ?? Task.CompletedTask);
            return;
        }

        // A Parquet file opens in the Parquet viewer, only when it is a local file: the reader opens a path, and a remote file
        // with the same path must not open the local one. A file with the ending that does not start with the PAR1 magic (an
        // encrypted one starts with PARE) is read by the generic viewer. The magic read runs on a worker thread.
        if (_parquetViewerDialog is not null
            && focusedFileUrl is not null
            && focusedFileUrl.ContainerType == ContainerType.FileSystem
            && ParquetFileTypes.IsParquetFile(focusedFileUrl.Path)
            && File.Exists(focusedFileUrl.Path)
            && await Task.Run(() => ParquetFileTypes.FileHasSignature(focusedFileUrl.Path)))
        {
            _parquetViewerDialog.Url = focusedFileUrl;
            await (Control?.ShowDialogAsync(_parquetViewerDialog) ?? Task.CompletedTask);
            return;
        }

        // A PE, ELF or Mach-O file opens in the executable analysis view, only when it is a local file: the analyzer opens a
        // path. The name is only a first filter (a known ending, or none at all); the magic bytes decide, and they are read on a
        // worker thread. Anything else, such as a script called .exe, is read by the generic viewer as it always was.
        if (_executableAnalysisDialog is not null
            && focusedFileUrl is not null
            && ExecutableFileTypes.IsCandidate(focusedFileUrl.Path)
            && File.Exists(focusedFileUrl.Path)
            && await Task.Run(() => ExecutableFileTypes.FileHasSignature(focusedFileUrl.Path)))
        {
            _executableAnalysisDialog.Url = focusedFileUrl;
            await (Control?.ShowDialogAsync(_executableAnalysisDialog) ?? Task.CompletedTask);
            return;
        }

        // Markdown opens in the rendered viewer, from any drive: it is read through the file system like text.
        if (_markdownViewerDialog is not null
            && focusedFileUrl is not null
            && MarkdownFileTypes.IsMarkdownFile(focusedFileUrl.Path))
        {
            _markdownViewerDialog.Url = focusedFileUrl;
            await (Control?.ShowDialogAsync(_markdownViewerDialog) ?? Task.CompletedTask);
            return;
        }

        // YAML and TOML documents open as trees, like JSON, from any drive.
        if (_yamlViewerDialog is not null
            && focusedFileUrl is not null
            && YamlFileTypes.IsYamlFile(focusedFileUrl.Path))
        {
            _yamlViewerDialog.Url = focusedFileUrl;
            await (Control?.ShowDialogAsync(_yamlViewerDialog) ?? Task.CompletedTask);
            return;
        }

        if (_tomlViewerDialog is not null
            && focusedFileUrl is not null
            && TomlFileTypes.IsTomlFile(focusedFileUrl.Path))
        {
            _tomlViewerDialog.Url = focusedFileUrl;
            await (Control?.ShowDialogAsync(_tomlViewerDialog) ?? Task.CompletedTask);
            return;
        }

        // A dBase table opens in the grid viewer, from any drive: it is read as bytes like the other binary formats.
        if (_dbfViewerDialog is not null
            && focusedFileUrl is not null
            && DbfFileTypes.IsDbfFile(focusedFileUrl.Path))
        {
            _dbfViewerDialog.Url = focusedFileUrl;
            await (Control?.ShowDialogAsync(_dbfViewerDialog) ?? Task.CompletedTask);
            return;
        }

        // A JSON document opens in the JSON viewer, from any drive, like an XML one.
        if (_jsonViewerDialog is not null
            && focusedFileUrl is not null
            && JsonFileTypes.IsJsonFile(focusedFileUrl.Path))
        {
            _jsonViewerDialog.Url = focusedFileUrl;
            await (Control?.ShowDialogAsync(_jsonViewerDialog) ?? Task.CompletedTask);
            return;
        }

        // Ahead of the music viewer: .mp4 and .webm are in the audio list too, and a file that has a
        // picture is meant to be watched.
        if (_videoFileViewerDialog is not null
            && focusedFileUrl is not null
            && IsVideoFile(focusedFileUrl))
        {
            _videoFileViewerDialog.FilePath = focusedFileUrl.Path;
            await (Control?.ShowDialogAsync(_videoFileViewerDialog) ?? Task.CompletedTask);
            return;
        }

        if (_imageFileViewerDialog is not null
            && focusedFileUrl is not null
            && IsImageFile(focusedFileUrl))
        {
            _imageFileViewerDialog.FilePath = focusedFileUrl.Path;
            await (Control?.ShowDialogAsync(_imageFileViewerDialog) ?? Task.CompletedTask);
            return;
        }

        if (_musicFileViewerDialog is not null
            && focusedFileUrl is not null
            && IsMusicFile(focusedFileUrl))
        {
            _musicFileViewerDialog.FilePath = focusedFileUrl.Path;
            await (Control?.ShowDialogAsync(_musicFileViewerDialog) ?? Task.CompletedTask);
            return;
        }

        await ShowTextViewerAsync(focusedFileUrl);
    }

    /// <summary>
    /// Offers the file to the registered viewer plug-ins in order. The first one that is a candidate and confirms the file
    /// shows it; false when none does, and the built-in viewers take over.
    /// </summary>
    private async Task<bool> TryOpenWithPluginAsync(Url url)
    {
        if (_fileViewers is null)
        {
            return false;
        }

        foreach (IFileViewer viewer in _fileViewers.Handlers)
        {
            if (viewer.IsCandidate(url) && await viewer.CanOpenAsync(url))
            {
                await viewer.OpenAsync(url, new FileOpenHost(
                    dialog => Control?.ShowDialogAsync(dialog) ?? Task.CompletedTask,
                    ShowTextViewerAsync));
                return true;
            }
        }

        return false;
    }

    /// <summary>The generic text viewer: the file as text, through <see cref="FileViewerDialog"/>.</summary>
    private async Task ShowTextViewerAsync(Url? url)
    {
        _fileViewerDialog.Url = url;
        await (Control?.ShowDialogAsync(_fileViewerDialog) ?? Task.CompletedTask);
    }
}
