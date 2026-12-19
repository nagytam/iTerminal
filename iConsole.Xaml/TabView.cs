using System.Collections;
using iConsole.Controls;
using iConsole.Controls.Tabs;
using iConsole.Markup;
using iConsole.Services;

namespace iConsole.Xaml;

/// <summary>
/// A <see cref="Tab"/> for markup: its child elements are its pages, each a <see cref="TabItem"/>, in order.
/// <code>
/// &lt;ix:TabView Orientation="Vertical"&gt;
///   &lt;ix:TabItem Header="General"&gt;&lt;StackPanel&gt;...&lt;/StackPanel&gt;&lt;/ix:TabItem&gt;
/// &lt;/ix:TabView&gt;
/// </code>
/// Ctrl+Up/Down (or Left/Right, laid out across) change the page, as on any <see cref="Tab"/>.
/// </summary>
[ContentProperty(nameof(Pages))]
public class TabView : Tab
{
    public TabView(IThemeService themeService)
        : base(themeService)
    {
        Pages = new TabItemCollection(this);
    }

    /// <summary>The pages, in the order they were added.</summary>
    public TabItemCollection Pages { get; }

    /// <summary>The pages of a <see cref="TabView"/>: adding one adds it to the tab.</summary>
    public sealed class TabItemCollection(TabView owner) : IEnumerable<TabItem>
    {
        private readonly List<TabItem> _items = [];

        public int Count => _items.Count;

        public TabItem this[int index] => _items[index];

        public void Add(TabItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            _items.Add(item);
            owner.AddTabPage(item);
        }

        public IEnumerator<TabItem> GetEnumerator() => _items.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}

/// <summary>
/// A page of a <see cref="TabView"/>: <see cref="Header"/> is the name on the strip, and its one child element, usually a layout panel,
/// fills the page.
/// </summary>
[ContentProperty(nameof(Content))]
public class TabItem(IThemeService themeService) : TabPage(string.Empty, themeService)
{
    private IControl? _content;

    /// <summary>The name on the tab strip.</summary>
    public string Header
    {
        get => Name;
        set => Name = value ?? string.Empty;
    }

    /// <summary>The page's content: it takes the whole page.</summary>
    public IControl? Content
    {
        get => _content;
        set
        {
            if (ReferenceEquals(_content, value))
            {
                return;
            }
            if (_content is not null)
            {
                RemoveControl(_content);
            }
            _content = value;
            if (value is not null)
            {
                AddControl(value);
            }
        }
    }

    public override void OnInitializeLayout()
    {
        if (_content is not null)
        {
            _content.Position = new iConsole.Data.Position(0, 0);
            _content.ViewSize = new iConsole.Data.Size(ViewSize.Width, ViewSize.Height);
        }
        base.OnInitializeLayout();
    }
}
