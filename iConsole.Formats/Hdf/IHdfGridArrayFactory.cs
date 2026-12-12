using iConsole.Tabular;

namespace iConsole.Formats.Hdf;

/// <summary>Makes the grid array of one dataset of an HDF5 file, read through the reader. The implementation lives in iConsole.Formats.</summary>
public interface IHdfGridArrayFactory
{
    IGridArraySource Create(IHdfFileReader reader, string path, HdfDatasetInfo dataset);
}
