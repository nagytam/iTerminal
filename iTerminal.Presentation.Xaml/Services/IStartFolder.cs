namespace iTerminal.Presentation.Xaml.Services;

/// <summary>The folder both panels show when the application starts.</summary>
public interface IStartFolder
{
    string Path { get; }
}

/// <summary>The folder the application was started in.</summary>
public sealed class CurrentDirectoryStartFolder : IStartFolder
{
    public string Path => System.IO.Directory.GetCurrentDirectory();
}
