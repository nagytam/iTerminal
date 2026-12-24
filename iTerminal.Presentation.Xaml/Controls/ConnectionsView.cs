using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.Services.Remote;
using iTerminal.Application.Services.Shell;
using iTerminal.Domain.Model.Remote;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>What the connection manager draws itself: the list or the form's heading, the status line and the keys.</summary>
public sealed class ConnectionsView(IThemeService themeService) : Control(themeService)
{
    public ConnectionsModel? Model { get; set; }

    /// <summary>The heading over the edit form, or null while the list is up.</summary>
    public string? FormHeading { get; set; }

    /// <summary>The list row under <paramref name="position"/>, if there is one.</summary>
    public int? RowAt(Position position)
    {
        long row = position.Y - (AbsolutePosition.Y + 2);
        long column = position.X - (AbsolutePosition.X + 1);
        if (Model is null || FormHeading is not null || row < 0 || row >= ConnectionsModel.ListRows || column < 0 || column >= ViewSize.Width - 2)
        {
            return null;
        }
        var index = First + (int)row;
        return index < Model.List.Count ? index : null;
    }

    private int First => Model is { } model && model.Cursor >= ConnectionsModel.ListRows ? model.Cursor - ConnectionsModel.ListRows + 1 : 0;

    public override void Draw(IBuffer buffer)
    {
        var colors = ThemeService.CurrentColorScheme;
        var width = (int)ViewSize.Width;
        var height = (int)ViewSize.Height;
        if (Model is not { } model || width <= 2 || height <= 0)
        {
            return;
        }
        for (var row = 0; row < height; row++)
        {
            Put(buffer, 0, row, width, string.Empty, colors.Foreground, colors.Background);
        }
        if (FormHeading is { } heading)
        {
            Put(buffer, 1, 0, width - 2, heading, colors.Foreground, colors.Background);
        }
        else
        {
            DrawList(buffer, model, width, colors);
        }
        Put(buffer, 1, height - 2, width - 2, model.Status, model.IsError ? colors.Error : colors.Foreground, colors.Background);
        var hints = FormHeading is not null ? UiText.Get("Remote.HintForm", "Tab field  Left/Right type  Enter/Ctrl+S save  Esc:back")
            : model.IsAsking ? UiText.Get("Hint.ConfirmDelete", "y delete  any other key cancels")
            : UiText.Get("Remote.HintList", "Enter connect  B browse files  N new  E edit  D delete  Esc close");
        Put(buffer, 1, height - 1, width - 2, hints.FitHints(width - 2), colors.Foreground, colors.Background);
    }

    private void DrawList(IBuffer buffer, ConnectionsModel model, int width, ColorScheme colors)
    {
        var summary = ConnectionsModel.Say("Remote.Summary", "{0} saved  ·  shells ask for a password; file drives use the password manager", model.List.Count);
        Put(buffer, 1, 0, width - 2, summary.Length > width - 2 && width > 3 ? summary[..(width - 3)] + "…" : summary, colors.Foreground, colors.Background);
        Put(buffer, 1, 1, width - 2, UiText.Get("Remote.ListHeader", "  Type  Name                          Destination"), colors.DisabledForeground, colors.Background);
        if (model.List.Count == 0)
        {
            var row = 2;
            foreach (var part in UiText.Get("Remote.Empty", "Nothing saved yet. N adds an SSH, PowerShell, FTP, WebDAV, SMB or S3 connection.").WrapWords(width - 2).Take(ConnectionsModel.ListRows))
            {
                Put(buffer, 1, row++, width - 2, part, colors.DisabledForeground, colors.Background);
            }
        }
        for (var i = 0; i < ConnectionsModel.ListRows && First + i < model.List.Count; i++)
        {
            var index = First + i;
            var connection = model.List[index];
            var chosen = index == model.Cursor;
            var type = connection.Protocol switch
            {
                RemoteProtocol.Ssh => "SSH",
                RemoteProtocol.Ftp => "FTP",
                RemoteProtocol.WebDav => connection.Secure ? "DAVS" : "DAV",
                RemoteProtocol.Smb => "SMB",
                RemoteProtocol.S3 => "S3",
                _ => "PS",
            };
            var name = connection.Name.Length <= 28 ? connection.Name : connection.Name[..27] + "…";
            Put(buffer, 1, 2 + i, width - 2, $"{(chosen ? "> " : "  ")}{type,-5} {name,-28}  {connection.Destination}",
                chosen ? colors.SelectedFocusedForeground : colors.Foreground, chosen ? colors.SelectedFocusedBackground : colors.Background);
        }
        if (model.Selected is { } selected)
        {
            var row = 2 + ConnectionsModel.ListRows + 1;
            Put(buffer, 1, row, width - 2, ConnectionsModel.Say("Remote.Runs", "Runs: {0}", Describe(selected)), colors.Foreground, colors.Background);
            var last = selected.LastConnectedUtc is { } at
                ? ConnectionsModel.Say("Remote.LastConnected", "Last connected {0:yyyy-MM-dd HH:mm}", at.ToLocalTime())
                : UiText.Get("Remote.NeverConnected", "Never connected");
            Put(buffer, 1, row + 1, width - 2, string.IsNullOrEmpty(selected.Notes) ? last : $"{last}  ·  {selected.Notes}", colors.DisabledForeground, colors.Background);
        }
    }

    private static string Describe(RemoteConnection connection)
    {
        if (connection.IsFileDrive)
        {
            return ConnectionsModel.Say("Remote.Opens", "opens {0}", connection.DriveUrl)
                + (connection.HasSavedCredential ? "  " + UiText.Get("Remote.PasswordSaved", "(password saved)") : string.Empty);
        }
        if (!RemoteShellLaunch.TryCreate(connection, out var launch, out var error) || launch is null)
        {
            return error ?? string.Empty;
        }
        return Path.GetFileNameWithoutExtension(launch.FileName) + " " + string.Join(' ', launch.Arguments.Select(a => a.Contains(' ') ? $"\"{a}\"" : a));
    }

    private void Put(IBuffer buffer, int x, int y, int width, string text, Color foreground, Color background)
    {
        if (width <= 0 || y < 0 || y >= ViewSize.Height)
        {
            return;
        }
        var clipped = text.Length > width ? text[..width] : text.PadRight(width);
        buffer.Write(ZOrder, new Position(AbsolutePosition.X + x, AbsolutePosition.Y + y), new Size(width, 1), new ConxelString(clipped, foreground, background));
    }
}
