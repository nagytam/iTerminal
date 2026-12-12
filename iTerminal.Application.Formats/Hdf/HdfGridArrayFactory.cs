using iTerminal.Application.Formats.Hdf;
using iConsole.Tabular;

namespace iTerminal.Application.Formats.Hdf;

/// <summary>Makes the <see cref="HdfGridArray"/> of a dataset, behind <see cref="IHdfGridArrayFactory"/>.</summary>
public sealed class HdfGridArrayFactory : IHdfGridArrayFactory
{
    public IGridArraySource Create(IHdfFileReader reader, string path, HdfDatasetInfo dataset) => new HdfGridArray(reader, path, dataset);
}
