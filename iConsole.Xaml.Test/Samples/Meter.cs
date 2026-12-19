using iConsole.Controls;
using iConsole.Display;
using iConsole.Markup;
using iConsole.Services;

namespace iConsole.Xaml.Test.Samples;

/// <summary>
/// A control with a dependency property: <see cref="Level"/>, 0 to 10, drawn as a bar. Markup sets and binds it as any property; a TwoWay
/// binding hears it change through the dependency property, though the control has no LevelChanged event.
/// </summary>
public sealed class Meter : Label
{
    public static readonly DependencyProperty LevelProperty = DependencyProperty.Register(
        nameof(Level), typeof(int), typeof(Meter),
        new PropertyMetadata(0, (target, e) => ((Meter)target).Text = Bar((int)e.NewValue!), (target, value) => Math.Clamp((int)value!, 0, 10)));

    public Meter(IThemeService themeService)
        : base(themeService)
    {
        Text = Bar(0);
    }

    public int Level
    {
        get => (int)LevelProperty.GetValue(this)!;
        set => LevelProperty.SetValue(this, value);
    }

    private static string Bar(int level) => "Meter [" + new string('#', level).PadRight(10, '.') + "]";
}

/// <summary>An attached, inherited property: set on a panel, every control in it takes the accent, as WPF's TextElement.Foreground.</summary>
public static class Tone
{
    public static readonly DependencyProperty AccentProperty = DependencyProperty.RegisterAttached(
        "Accent", typeof(Color), typeof(Tone), new PropertyMetadata(Color.White) { Inherits = true });

    public static void SetAccent(IControl target, Color value) => AccentProperty.SetValue(target, value);

    public static Color GetAccent(IControl target) => (Color)AccentProperty.GetValue(target)!;
}
