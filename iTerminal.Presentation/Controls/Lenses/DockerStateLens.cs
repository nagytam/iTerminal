using iConsole.Data;
using iConsole.Display;
using iConsole.Interfaces;
using iTerminal.Application.Services.Docker;
using iTerminal.Presentation.Model.ContentModels;

namespace iTerminal.Presentation.Controls.Lenses;

/// <summary>
/// Colours a container's row on the <c>docker://</c> root by its state, so running containers stand out
/// from stopped ones at a glance: green while it runs, yellow while it is paused or restarting, red when
/// it is dead, grey when it is stopped or only created. A container that a key is starting, stopping or
/// restarting right now is yellow whatever its state. The state word in the size column says the same in
/// text, so the colour is never the only signal. The cursor row keeps its own colours, as the other lenses do.
/// </summary>
public class DockerStateLens : IContentLens
{
    public string? GetHeaderIndicator(IContentModel contentModel) => null;

    public void DecorateRow(
        IContentModel contentModel,
        IEntry? entry,
        ConxelString row,
        bool cursor,
        ColorScheme colorScheme,
        VisualState visualState)
    {
        _ = colorScheme;
        _ = visualState;
        if (cursor || entry is not DockerContainerEntry container)
        {
            return;
        }

        var busy = contentModel is ContentModelDockerDrive docker && docker.IsBusy(container.ContainerName);
        var foreground = busy ? Color.Yellow : Foreground(container.State);
        for (var i = 0; i < row.Count; i++)
        {
            var cell = row.String[i];
            cell.ForegroundColor = foreground;
            row.String[i] = cell;
        }
    }

    /// <summary>The colour of a container's state word, by Docker's state names.</summary>
    internal static Color Foreground(string state) => state switch
    {
        "running" => Color.Green,
        "paused" or "restarting" => Color.Yellow,
        "dead" => Color.Red,
        _ => Color.Gray,
    };
}
