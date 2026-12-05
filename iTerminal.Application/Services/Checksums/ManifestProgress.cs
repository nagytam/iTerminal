using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Application.Services.Checksums;

namespace iTerminal.Application.Services.Checksums;

/// <summary>How far a create or a verify has got. Percent is by bytes when the drive reported sizes, by files otherwise.</summary>
public sealed record ManifestProgress(int FilesDone, int FilesTotal, long BytesDone, long BytesTotal)
{
    public int Percent
    {
        get
        {
            if (BytesTotal > 0) return (int)Math.Min(100, BytesDone * 100 / BytesTotal);
            return FilesTotal > 0 ? Math.Min(100, FilesDone * 100 / FilesTotal) : 0;
        }
    }
}
