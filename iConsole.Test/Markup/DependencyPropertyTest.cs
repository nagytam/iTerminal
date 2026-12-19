using iConsole.Controls;
using iConsole.Display;
using iConsole.Markup;
using iConsole.Services;
using Moq;

namespace iConsole.Test.Markup;

/// <summary>
/// The dependency property system: defaults, set and clear, coercion and validation, change callbacks and handlers, inheritance down the
/// control tree, attached properties, and the models built on <see cref="DependencyObject"/>.
/// </summary>
[TestClass]
public class DependencyPropertyTest
{
    private static IThemeService Theme()
    {
        var theme = new Mock<IThemeService>();
        theme.Setup(m => m.CurrentColorScheme).Returns(new ColorScheme());
        return theme.Object;
    }

    /// <summary>A model whose properties are dependency properties.</summary>
    private sealed class Gauge : DependencyObject
    {
        /// <summary>What the change callback saw on this gauge; per instance, as the tests run in parallel.</summary>
        public List<(object? Old, object? New)> Changes { get; } = [];

        public static readonly DependencyProperty LevelProperty = DependencyProperty.Register(
            nameof(Level), typeof(int), typeof(Gauge),
            new PropertyMetadata(5, (target, e) => ((Gauge)target).Changes.Add((e.OldValue, e.NewValue)), (target, value) => Math.Clamp((int)value!, 0, 10)),
            value => value is int level && level != 13);

        public static readonly DependencyProperty CaptionProperty = DependencyProperty.Register(nameof(Caption), typeof(string), typeof(Gauge));

        public int Level
        {
            get => (int)GetValue(LevelProperty)!;
            set => SetValue(LevelProperty, value);
        }

        public string? Caption
        {
            get => (string?)GetValue(CaptionProperty);
            set => SetValue(CaptionProperty, value);
        }
    }

    /// <summary>An attached, inherited property, as a theme accent a dialog sets for everything in it.</summary>
    private static class Accent
    {
        public static readonly DependencyProperty ColorProperty = DependencyProperty.RegisterAttached(
            "Color", typeof(Color), typeof(Accent), new PropertyMetadata(Color.White) { Inherits = true });

        public static void SetColor(IControl target, Color value) => ColorProperty.SetValue(target, value);

        public static Color GetColor(IControl target) => (Color)ColorProperty.GetValue(target)!;
    }

    [TestMethod]
    public void AValueNotSet_IsTheDefault_AndAValueTypeWithoutOneIsItsTypesDefault()
    {
        var gauge = new Gauge();

        Assert.AreEqual(5, gauge.Level);
        Assert.IsNull(gauge.Caption);
        Assert.IsFalse(Gauge.LevelProperty.IsSet(gauge));
        Assert.AreEqual(0, DependencyProperty.RegisterAttached("Plain", typeof(int), typeof(DependencyPropertyTest)).DefaultValue);
    }

    [TestMethod]
    public void SetValue_IsCoerced_AndClearValue_GoesBackToTheDefault()
    {
        var gauge = new Gauge { Level = 42 };

        Assert.AreEqual(10, gauge.Level, "The coercion clamps into 0..10.");
        Assert.IsTrue(Gauge.LevelProperty.IsSet(gauge));

        gauge.ClearValue(Gauge.LevelProperty);

        Assert.AreEqual(5, gauge.Level);
        Assert.IsFalse(Gauge.LevelProperty.IsSet(gauge));
    }

    [TestMethod]
    public void AnInvalidValue_OrOneOfTheWrongType_Throws_AndKeepsTheOldValue()
    {
        var gauge = new Gauge { Level = 2 };

        Assert.ThrowsExactly<ArgumentException>(() => gauge.Level = 13);
        Assert.ThrowsExactly<ArgumentException>(() => gauge.SetValue(Gauge.LevelProperty, "high"));
        Assert.ThrowsExactly<ArgumentException>(() => gauge.SetValue(Gauge.LevelProperty, null));
        Assert.AreEqual(2, gauge.Level);
    }

    [TestMethod]
    public void AChange_RunsTheCallback_TheHandlers_AndPropertyChanged_ButSettingTheSameValueDoesNot()
    {
        var gauge = new Gauge();
        var handled = new List<object?>();
        var notified = new List<string?>();
        Gauge.LevelProperty.AddValueChanged(gauge, (_, e) => handled.Add(e.NewValue));
        gauge.PropertyChanged += (_, e) => notified.Add(e.PropertyName);

        gauge.Level = 7;
        gauge.Level = 7;
        gauge.Level = 99;

        CollectionAssert.AreEqual(new List<(object?, object?)> { (5, 7), (7, 10) }, gauge.Changes);
        CollectionAssert.AreEqual(new object?[] { 7, 10 }, handled);
        CollectionAssert.AreEqual(new[] { "Level", "Level" }, notified);
    }

    [TestMethod]
    public void RemoveValueChanged_StopsTheHandler()
    {
        var gauge = new Gauge();
        var calls = 0;
        void Handler(object? sender, DependencyPropertyChangedEventArgs e) => calls++;
        Gauge.LevelProperty.AddValueChanged(gauge, Handler);
        gauge.Level = 1;

        Gauge.LevelProperty.RemoveValueChanged(gauge, Handler);
        gauge.Level = 2;

        Assert.AreEqual(1, calls);
    }

    [TestMethod]
    public void AnInheritedValue_ReachesTheControlsBelow_UntilOneHasItsOwn()
    {
        var theme = Theme();
        var dialog = new StackPanel(theme);
        var inner = new StackPanel(theme);
        var label = new Label(theme);
        var own = new Label(theme);
        dialog.AddControl(inner);
        inner.AddControl(label);
        inner.AddControl(own);
        Accent.SetColor(own, Color.Red);
        var heard = new List<object?>();
        Accent.ColorProperty.AddValueChanged(label, (_, e) => heard.Add(e.NewValue));

        Accent.SetColor(dialog, Color.Yellow);

        Assert.AreEqual(Color.Yellow, Accent.GetColor(label), "The label has no value of its own: it takes the dialog's.");
        Assert.AreEqual(Color.Red, Accent.GetColor(own), "A value of its own wins.");
        CollectionAssert.AreEqual(new object?[] { Color.Yellow }, heard, "The label hears the change it inherited.");

        Accent.ColorProperty.ClearValue(dialog);

        Assert.AreEqual(Color.White, Accent.GetColor(label), "With nothing set above, the default.");
    }

    [TestMethod]
    public void ANameRegistersOncePerOwner_AndFromName_FindsItOnABase()
    {
        // Gauge registers Level in its static initializer, which must have run first, or this registration would take the name.
        Assert.AreEqual("Level", Gauge.LevelProperty.Name);
        Assert.ThrowsExactly<ArgumentException>(() => DependencyProperty.Register(nameof(Gauge.Level), typeof(int), typeof(Gauge)));

        Assert.AreSame(Gauge.LevelProperty, DependencyProperty.FromName(typeof(Gauge), "Level"));
        Assert.IsNull(DependencyProperty.FromName(typeof(Gauge), "Missing"));
    }

    [TestMethod]
    public void AnInvalidDefault_IsRefusedAtRegistration()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            DependencyProperty.Register("Broken", typeof(int), typeof(DependencyPropertyTest), new PropertyMetadata("not a number")));
    }
}
