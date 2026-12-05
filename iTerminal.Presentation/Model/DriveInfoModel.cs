using iTerminal.Domain.Data;

namespace iTerminal.Presentation.Model;

public class DriveInfoModel
{
    public virtual iConsole.Data.ConcurrentObservableCollection<Drive> Drives { get; private set; } = [];

    /// <summary>Set once <see cref="Jobs.DriveInfoJob"/> has finished its first pass: until then an empty list means "not read yet", not "no drives".</summary>
    private volatile bool _isLoaded;

    public bool IsLoaded { get => _isLoaded; set => _isLoaded = value; }
}
