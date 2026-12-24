namespace iTerminal.Presentation.Model.ContentModels;

/// <summary>A drive whose address says little to a reader, so a panel shows these words over it instead.</summary>
public interface ITitledDrive
{
    string Title { get; }
}
