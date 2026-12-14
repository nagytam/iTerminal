using iConsole.Controls;
using iConsole.Data;
using iConsole.Layouts;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>One child set in from both sides, for the rows of a dialog that stand clear of its frame.</summary>
public sealed class Inset(IThemeService themeService) : Control(themeService)
{
    private IControl? _child;

    public int Sides { get; set; } = 1;

    /// <summary>How many rows the child reaches under what follows it.</summary>
    public int Below { get; set; }

    public void Add(IControl child, SizeRule? rule = null)
    {
        _ = rule;
        _child = child;
        AddControl(child);
    }

    public override void OnInitializeLayout()
    {
        if (_child is not null)
        {
            _child.Position = new Position(Sides, 0);
            _child.ViewSize = new Size(Math.Max(0, ViewSize.Width - 2 * Sides), ViewSize.Height + Below);
        }
        base.OnInitializeLayout();
    }
}
