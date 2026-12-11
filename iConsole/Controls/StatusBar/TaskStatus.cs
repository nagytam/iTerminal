using iConsole.Localization;
﻿using iConsole.Controls;
using iConsole.Data;
using iConsole.Services;
using iConsole.Tasks;

namespace iConsole.Controls.StatusBar;

public class TaskStatus : StatusBarItem, IHoverPanelSource
{
    private TaskManager _taskManager { get; set; }

    public TaskStatus(TaskManager taskManager, IThemeService themeService) : base(themeService)
    {
        _taskManager = taskManager; 
        ViewSize = new Size(10, 1);
    }

    /// <summary>The tasks that are queued or running, one line each.</summary>
    public Control CreateHoverPanel()
    {
        List<string> lines = [UiText.Get("Hover.Tasks.Header", "Running tasks")];
        var tasks = _taskManager.Tasks.Select(task => task.DisplayName).ToList();
        if (tasks.Count == 0)
        {
            lines.Add(UiText.Get("Hover.Tasks.None", "No tasks are running."));
        }

        lines.AddRange(tasks);
        return new HoverInfoPanel(lines, ThemeService);
    }

    public override void OnIdle()
    {
        var text = string.Format(UiText.Get("Status.Tasks", "Tasks: {0}"), _taskManager.Tasks.Count).PadRight((int)ViewSize.Width);
        if (text != Text)
        {
            Text = text;
            StateHasChanged();
        }
        base.OnIdle();
    }
}
