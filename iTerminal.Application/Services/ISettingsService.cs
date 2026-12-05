namespace iTerminal.Application.Services;

public interface ISettingsService
{
    /// <summary>The key of the folder history list (the folder selector and the Alt+F12 history).</summary>
    public const string FOLDER_HISTORY = "FOLDER_HISTORY";

    bool IsDirty { get; }

    string? Get(string key);
    bool? GetAsBool(string key, bool? defaultValue = false);
    void Set(string key, string value);
    void Write();
}