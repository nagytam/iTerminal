using iConsole.Commands;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Drivers;
using iConsole.Screens;
using iConsole.Services;

namespace iConsole.Xaml;

/// <summary>
/// A screen whose layout is markup. The derived screen loads its markup from an embedded resource in its constructor, with
/// the data context and the commands the markup names; the root panel fills the window, and the panel lays out its children.
/// </summary>
public abstract class XamlScreen : Screen
{
    private readonly IConsoleDriver _consoleDriver;
    private readonly XamlLoader _loader;

    protected XamlScreen(IConsoleDriver consoleDriver, IThemeService themeService, IServiceProvider services)
        : base(consoleDriver, themeService)
    {
        _consoleDriver = consoleDriver;
        _loader = new XamlLoader(services);
    }

    /// <summary>The loaded markup, once <see cref="LoadMarkup"/> has run.</summary>
    public XamlView? View { get; private set; }

    /// <summary>The root control of the markup, or null before it is loaded.</summary>
    public IControl? Root { get; private set; }

    /// <summary>
    /// Loads <paramref name="resourceName"/>, an embedded resource of the derived screen's assembly, and attaches its root.
    /// Call it from the derived constructor, after the data context and the commands exist. Markup errors throw
    /// <see cref="XamlException"/> there, so the application does not start on a broken page.
    /// </summary>
    protected XamlView LoadMarkup(string resourceName, object? dataContext, IReadOnlyDictionary<string, ICommand> commands)
    {
        using var stream = GetType().Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"The embedded resource '{resourceName}' is not in {GetType().Assembly.GetName().Name}.");
        using var reader = new StreamReader(stream);

        var view = _loader.Load(reader.ReadToEnd(), dataContext, commands);
        View = view;
        SetMarkupRoot(view.Root);
        return view;
    }

    /// <summary>
    /// Attaches the root of a page built by generated code (or by <see cref="LoadMarkup"/>). Call it from the page's
    /// <c>InitializeComponent</c>, after the controls exist.
    /// </summary>
    protected void SetMarkupRoot(IControl root)
    {
        Root = root;
        AddControl(root);
    }

    public override void OnInitializeLayout()
    {
        // Layout.Fill only places a control that has no parent, so the screen and its root are sized here.
        if (Root is not null)
        {
            Root.Position = new Position(0, 0);
            Root.ViewSize = _consoleDriver.WindowSize;
        }
        base.OnInitializeLayout();
    }

    public override void OnWindowSizeChanged(object? sender, Size size)
    {
        ViewSize = size;
        OnInitializeLayout();
    }
}
