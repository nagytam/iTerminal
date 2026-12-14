using iConsole.Controls;
using iConsole.Layouts;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// A <see cref="FormPanel"/> that markup can fill: each child box's <c>Label</c> becomes its caption in the form's caption column, where
/// the original's forms write them. The dialog calls <see cref="Attach"/> after <c>InitializeComponent</c>, when the labels are set.
/// </summary>
public sealed class FieldForm(IThemeService themeService) : FormPanel(themeService)
{
    private readonly List<IControl> _declared = [];

    public void Add(IControl child, SizeRule? rule = null)
    {
        _ = rule;
        _declared.Add(child);
    }

    public void Attach()
    {
        foreach (var child in _declared)
        {
            var caption = string.Empty;
            // A password box is a text box, so both are taken here.
            if (child is TextBox box)
            {
                caption = box.Label;
                box.Label = string.Empty;
            }
            AddField(caption, child);
        }
        _declared.Clear();
    }
}
