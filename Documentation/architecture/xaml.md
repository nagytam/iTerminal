# XAML markup for iConsole: the markup compiler and the editor support

iConsole screens, dialogs and panels can be written in XAML, compiled at build time the way WPF compiles a `Page`. Three projects make it work:

| Project | What it is |
| --- | --- |
| `iConsole.Xaml` | The run-time side: the page base classes `XamlScreen`, `XamlDialog` and `XamlPanel` (a framed, reusable panel: WPF's `UserControl`), the bindable `ItemsListBox<T>`, `ItemsComboBox<T>` and `ItemsTable<T>`, the bindable text controls `TextViewer` (read-only, scrolling) and `TextEditor` (multi-line, two-way), `KeyedCommand`, `IValueConverter` and `XamlBinding` (what generated bindings call), `XamlSchemaWriter` (the editor schemas), and the older run-time `XamlLoader`. |
| `iConsole.Xaml.Generator` | The markup compiler: a Roslyn incremental source generator (netstandard2.0), plus `build/iConsole.Xaml.Generator.props` and `.targets`, which make every `.xaml` of a project a page. |
| `iConsole.Markup` (namespace in `iConsole`) | `ContentPropertyAttribute`, `XmlnsDefinitionAttribute` and the `XamlNamespaces` constants, the counterparts of `System.Windows.Markup`. |

The consumers in this repository are `iTerminal.Presentation.Xaml` (the main screen, the file panels and the application's dialogs),
`iTerminal.Presentation.Widgets.Xaml` (the online information widgets of Tools > Widgets), both with their end-to-end tests in
`iTerminal.Xaml.Test`, and the sample in `iConsole.Xaml.Test`.

## Dialogs: showing, focus and modes

- **Showing a dialog makes every child visible and enabled** (`Control.ShowAsync`). A page whose markup binds `IsVisible` or `IsEnabled`
  would lose that, so for a `XamlDialog` the generator also hands those bindings to `SetStateRefresh`, and the dialog runs them again once it
  is shown. A control bound hidden stays hidden; one that had the keyboard and is now hidden gives it to the first control that can take it.
  A dialog does not need to re-hide anything itself.
- **`InitialFocus`**: showing a dialog focuses its first focusable control. A dialog that opens with the keyboard elsewhere (the translator's
  text, the market terminal's command line) names that control in `InitialFocus` rather than focusing it while it initializes, which
  showing would undo.
- **A hidden but enabled `TextBox` still types**: a key the focused control declines is offered to every control, and a text box takes it.
  A box shown only in one mode binds `IsEnabled` along with `IsVisible`.
- **Modes**: a widget with modes (the map's search, list and help, the radio's form and filter, the stocks' add flow) keeps the mode in its
  model as an enum with `Is…` properties the markup binds visibility to. The keys that belong to a mode are read in the dialog's
  `HandleKeyEventAsync` before the commands; the commands of the main view decline in `CanExecute` outside it, so their letters are typing
  there.
- **Background work** lands through `LatestRequest<T>` (`iTerminal.Presentation.Widgets.Xaml.Services`): one request at a time, the newest only;
  its outcome is parked and the dialog's `OnIdle` applies it on the UI thread, so no binding is ever set from a worker.
- **Drawn surfaces** (the map, a chart) stay controls of their own (`MapCanvas`, `LineChart`) placed in markup and bound to the model; the
  page around them is markup.

## Setting up a project

```xml
<ItemGroup>
  <ProjectReference Include="..\iConsole.Xaml\iConsole.Xaml.csproj" />
  <ProjectReference Include="..\iConsole.Xaml.Generator\iConsole.Xaml.Generator.csproj" OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
</ItemGroup>
<Import Project="..\iConsole.Xaml.Generator\build\iConsole.Xaml.Generator.targets" />
```

The import does what WPF's SDK does for `Page` items:

- Every `**/*.xaml` of the project (outside `bin` and `obj`) becomes a `ConsolePage` item, as `EnableDefaultPageItems` makes it a `Page` in WPF. Set `EnableDefaultConsolePageItems` to `false` and list `<ConsolePage Include="..." />` by hand to choose. The `.xaml` files are removed from `None`, so Solution Explorer shows each once.
- A `ConsolePage` carries `Generator=MSBuild:Compile` (what WPF puts on a `Page`), and `ConsolePage` is an `AvailableItemName`, so it shows as a Build Action in Visual Studio. It deliberately has no `SubType=Designer`, which would ask for the WPF designer.
- Each page is passed to the generator as an `AdditionalFiles` item with `ConsoleXamlPage=true` metadata. A page also listed by hand as `AdditionalFiles` is passed once. A `.xaml` that is an additional file for another reason can be marked `ConsoleXamlPage="false"`, and the generator leaves it alone. A `.xaml` listed as `AdditionalFiles` without the import still compiles, as it did before the targets existed.

A project reference does not import a project's `build/` files, so the explicit `Import` is needed in this repository. The generator's project file also lays out a NuGet package (`analyzers/dotnet/cs` and `build/`), where NuGet imports the props and targets by the package id; it stays `IsPackable=false` until one is published.

## A page

```xml
<ix:XamlPanel xmlns="https://github.com/nagytam/iTerminal/xaml"
              xmlns:ix="https://github.com/nagytam/iTerminal/xaml"
              xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
              xmlns:m="clr-namespace:MyApp.Models"
              x:Class="MyApp.Controls.FilePanel"
              x:DataType="m:PanelModel"
              Title="{Binding Folder}">
  <StackPanel Orientation="Vertical">
    <ItemsListBox x:Name="List" x:TypeArguments="m:FileEntry" StackPanel.Size="Fill 1"
                  ItemsSource="{Binding Entries}" CurrentItem="{Binding Current}" />
    <Label x:Name="Info" x:FieldModifier="internal" Size="Fixed 1"
           Text="{Binding Count, StringFormat='{0:N0} files'}" />
  </StackPanel>
</ix:XamlPanel>
```

When `ItemsSource` gets new items, `ItemsListBox` keeps its cursor on an item *equal* to the one it was on, as a WPF list keeps its selection when its source is refreshed; with none, the cursor goes back to the first row. A model that re-reads its rows on every idle pass (a clock, a task list) therefore keeps the cursor still, provided its row type is equal by identity rather than by what it shows: the world clock's `ZoneRow` record compares by zone, not by its ticking text.

```csharp
public sealed partial class FilePanel : XamlPanel
{
    public FilePanel(IThemeService themeService, IServiceProvider services) : base(themeService)
    {
        ViewModel = new PanelModel();
        InitializeComponent(services, ViewModel);
    }

    public PanelModel ViewModel { get; }
}
```

The generator writes the other half of the partial class: a member per `x:Name`, and
`private void InitializeComponent(IServiceProvider services, TModel model)` (without `model` when there is no `x:DataType`), which builds the
controls, sets their properties, wires the bindings and attaches the content with `SetMarkupRoot`. The generated code carries `#line`
directives that point at the `.xaml`, as WPF's does, so a C# error in it is reported at the markup line.

### The root element

Two forms are accepted:

- **WPF's form**: the root names the page's own base class (`XamlScreen`, `XamlDialog`, `XamlPanel` or a class between them and the page). Its
  attributes are set on the page itself (`this.Title = ...`), and its single child element is the content.
- **The content form** (what the first pages use): the root is the first control of the content, such as `<StackPanel x:Class="...">`; the page
  class is named only by `x:Class`.

Either way the page class must be a `partial` class that has `SetMarkupRoot` (it derives from one of the three base classes), or the build
reports XAMLG012.

### XML namespaces

| Namespace | Names |
| --- | --- |
| `https://github.com/nagytam/iTerminal/xaml` (`XamlNamespaces.Presentation`) | Every control of the CLR namespaces an `[assembly: XmlnsDefinition]` maps to it: `iConsole.Controls` and its sub-namespaces (`Buttons`, `Charts`, `Editors`, `PopUpWindows`, `Progress`, `ScrollBar`, `StatusBar`, `Tabs`, `Viewers`, `Wizard`), and `iConsole.Xaml`. An application can map its own namespaces into it, or into a URI of its own, the same way. No two mapped namespaces declare a control of the same name (a schema test checks it). |
| No namespace | The same set as the presentation namespace, for pages written before it existed. |
| `clr-namespace:My.Namespace[;assembly=...]` | The controls of one CLR namespace, as in WPF. |
| `http://schemas.microsoft.com/winfx/2006/xaml` (`x:`) | The directives below. |
| Ignorable namespaces (`mc:Ignorable="d"`) | Skipped, elements and attributes, as a designer's `d:` content is. Any other attribute in a non-empty namespace (`xsi:schemaLocation`) is skipped too. |

## How an element becomes an object

WPF creates an object with its parameterless constructor, sets a property per attribute, and gives the child elements to the content
property. iConsole controls need services (the theme, at least), so the markup compiler does the same with **a constructor that takes only
services**:

1. **Constructor.** The widest public constructor whose every parameter is a service: `IThemeService` (the page's theme), `IServiceProvider`
   (the page's provider), or another interface or class resolved with `GetRequiredService` (`GetService` for a nullable parameter). Parameters
   with default values are left to their defaults. Arguments are emitted by name.
2. **Attributes.** Each attribute sets the property of its name, converted at compile time: string, bool, int, long, double, enums (case
   ignored), `Size` and `Position` (`40,7`), `SizeRule` (`Fixed 3`, `Fill 1`, `Percent 50`), `Key` (`Ctrl+Shift+F4`), and nullable forms of
   these. `x:Name` also sets the control's own `Name`, as in WPF.
3. **Content.** The child elements go to the type's `[ContentProperty]`: a collection with a public `Add` takes every child in order
   (`MenuItem.Items`); a settable property takes the one child, or the element's text (`<Label>Hello</Label>` sets `Label.Text`; white space is
   collapsed unless `xml:space="preserve"`). The property element form, `<MenuItem.Items>...</MenuItem.Items>`, fills or sets a named
   property. A layout panel, a control with a public `Add(IControl, SizeRule? ...)` such as `StackPanel`, takes its children with their
   `Size` (or the attached form, `StackPanel.Size`).
4. **Bindings** are wired after the whole tree exists, so every named control is in scope.

The iConsole controls that used to be buildable only through constructor arguments gained the members this needs (all additive; the old
constructors behave as before):

| Control | Added |
| --- | --- |
| `Label` | `Label(IThemeService)`; `[ContentProperty(nameof(Text))]`. |
| `Button` | `Button(IThemeService)`; a settable `Command` (replaces the first command, ahead of the Space command); `[ContentProperty(nameof(Title))]`. On a button built this way a title set through `Title` is explicit, as the constructor's title argument is; the other constructors keep their old setter behaviour. |
| `MenuItem` | `MenuItem(IThemeService)`; `Header` (WPF's name for the text); a settable `Command`; `Items`, an `ICollection<MenuItem>` that attaches entries, as the content property. On an entry built this way `Title` sets `Text` too, as the text argument does. |
| `MenuBar` | `MenuBar(IThemeService)`; it inherits `Items` as its content property. |

### The constructor-argument fallback

A control that has no services-only constructor, or whose markup gives something only a constructor can take, is built the old way: the
widest public constructor the markup can fill. A string parameter takes the `Title` or `Text` attribute; a value parameter (flag, number,
enum) takes the attribute of its name with the first letter capitalized (`isCursorEnabled` is `IsCursorEnabled="False"`); a command
parameter takes `Command` (and `Key`); a parameter that is a sequence or array of controls takes the child elements; anything else is a
service. The fallback is chosen when (a) no services-only constructor exists, (b) an attribute has no settable property but names a
constructor parameter, (c) `Command` has no settable property but a constructor takes a command, or (d) there are child elements, no content
property or layout `Add`, and a constructor takes a sequence of controls. `TextViewerControl` (its cursor flag is a constructor argument) is
the one control the current pages build this way.

### Tabs

`iConsole.Controls.Tabs.Tab` takes its pages through `AddTabPage`, and a `TabPage` takes its name in the constructor and has no content
property, so neither can be written in markup as it is. `iConsole.Xaml` adds the two markup forms: `TabView` (a `Tab` whose content
property `Pages` adds each child through `AddTabPage`) and `TabItem` (a `TabPage` with a settable `Header` and a `Content` that fills the
page):

```xml
<ix:TabView Orientation="Vertical" Size="Fill 1">
  <ix:TabItem Header="1-General">
    <StackPanel Orientation="Vertical">...</StackPanel>
  </ix:TabItem>
</ix:TabView>
```

Ctrl+Up/Down (Ctrl+Left/Right on a horizontal strip) changes the page and puts the keyboard on its first field. The Settings dialog
(`iTerminal.Presentation.Xaml/Dialogs/SettingsDialog.xaml`) is built this way.

## Markup extensions

| Extension | Meaning |
| --- | --- |
| `{Binding Path[, Mode=..., StringFormat=..., Converter=..., ConverterParameter=...]}` | A compiled binding to a property of the `x:DataType` model. `Path=` may be written out. `{Binding}` (or `{Binding .}`) is the model itself, read once. Modes: `OneTime`, `OneWay` (follows `INotifyPropertyChanged`), `TwoWay`, `OneWayToSource`. The default is `TwoWay` for a property the user changes (a `TextBox`'s `Text`, a `CheckBox`'s `IsChecked`, or any property `P` with a public `PChanged` event, such as `ItemsListBox.CurrentItem`) and `OneWay` otherwise; a default two-way binding to a read-only source quietly reads only. `StringFormat` (composite `'{0:N0} files'` or bare `N0`, current culture) makes the binding read only; an explicit two-way mode with it is an error. `Converter` takes `{x:Static p:Type.Member}`, a static member holding an `iConsole.Xaml.IValueConverter`, used in both directions; `ConverterParameter` is a text or an `{x:Static}`. On a `Command` attribute, `{Binding Name}` hands over the model's command object once. |
| `{Command Name}` | A command member (property or field) of the page; any settable `ICommand` property takes it. |
| `{x:Static p:Type.Member}` | A public static field, property, constant or enum member. The type is a prefixed name, a full CLR name (`{x:Static MyApp.Shared.Title}`) or a type of the element's default namespace. The member type is checked against the property. |
| `{x:Null}` | `null`, for a reference or nullable property. |
| `{x:Type p:Type}` | `typeof(...)`, for a `System.Type` property. |
| `{}text` | WPF's escape: the text after `{}`, even when it starts with a brace. |

Values are parsed as WPF parses them: commas inside quotes (`'a, b'`) or nested braces do not split arguments.

`Key="F2"` next to `Command` wraps the command in a `KeyedCommand` that answers to that key, on any element without a `Key` property of its own.

`iConsole.Xaml.Converters` holds the converters most pages need: `Not` (both ways), `HasValue` and `IsEmpty` (null, `false`, an empty string or collection; one way only). With `xmlns:ix="clr-namespace:iConsole.Xaml"`: `IsVisible="{Binding Rows, Converter={x:Static ix:Converters.IsEmpty}}"`.

## Directives

| Directive | Meaning |
| --- | --- |
| `x:Class` | The partial class (namespace-qualified). Root only. `Class` without the prefix is accepted, as the first pages wrote it. |
| `x:ClassModifier` | `public` or `internal`; it must match the class declaration (XAMLG010 otherwise), and is emitted on the generated part. |
| `x:DataType` | The binding source type: full name or `prefix:Name`. Root only; `DataType` without the prefix is accepted. |
| `x:Name` | A member of the page holding the element. `Name` without the prefix does the same. |
| `x:FieldModifier` | The accessibility of that member: `public` (the default here), `internal`, `protected`, `private`, `protected internal`, `private protected` (`NotPublic` is `internal`). The member is a property with a private setter (`{ get; set; }` when private). |
| `x:TypeArguments` | The type arguments of a generic control: `x:String`, `x:Int32`, `prefix:Type` or a full CLR name. |
| `x:Uid` | Accepted and ignored. |
| `x:Key`, anything else | XAMLG010: there are no resource dictionaries. |

## Diagnostics

Every problem is a Roslyn error at the file, line and column of the element or attribute, spanning its name, so the build prints
`Views/Page.xaml(3,12): error XAMLG002: 'Label' has no property 'Colour'.` and Visual Studio's error list opens the markup there. The page
generates no code while it has an error.

| ID | Meaning |
| --- | --- |
| XAMLG000 | The markup is not well-formed XML. |
| XAMLG001 | Unknown element, unknown XML namespace, an abstract or non-control type, or a generic type without `x:TypeArguments`. |
| XAMLG002 | Unknown or read-only property, unknown attached property, a property element of another type, `Key` without `Command`. |
| XAMLG003 | A value that does not convert, a type mismatch, a bad binding mode or option, an unsupported markup extension (`StaticResource`). |
| XAMLG004 | A binding without `x:DataType`, a missing source property, a nested path (`A.B`). |
| XAMLG005 | A command the page or the model does not have. |
| XAMLG006 | An invalid, duplicate or clashing `x:Name`. |
| XAMLG007 | `x:Class` missing or naming a class that is not in the project. |
| XAMLG008 | No constructor can be filled. |
| XAMLG009 | Children or text where the element takes none, a child of the wrong type, the page root without exactly one child. |
| XAMLG010 | An unknown or misplaced directive, a bad `x:FieldModifier` or `x:ClassModifier`. |
| XAMLG011 | `{x:Static}` names a type or member that does not exist. |
| XAMLG012 | The page class has no `SetMarkupRoot`. |
| XAMLG013 | An event names a method the page does not have, or a value that is no method name. |

## Dependency properties

`iConsole.Markup.DependencyProperty` is the counterpart of WPF's. A property is registered once per owner, as a static field, and wrapped in
an ordinary property, which markup sets and binds like any other:

```csharp
public static readonly DependencyProperty LevelProperty = DependencyProperty.Register(
    nameof(Level), typeof(int), typeof(Meter),
    new PropertyMetadata(0, OnLevelChanged, (target, value) => Math.Clamp((int)value!, 0, 10)));

public int Level
{
    get => (int)LevelProperty.GetValue(this)!;
    set => LevelProperty.SetValue(this, value);
}
```

- **Values** are stored per object in a weak table, so any object can carry them: an iConsole `Control` as it is, with no new base class.
  `GetValue` returns the object's own value, else (for an inheriting property) the nearest parent's up the control tree, else the default;
  a value type with no default in its metadata gets its type's default. `ClearValue` removes the object's own value; `IsSet` tells whether
  there is one.
- **`PropertyMetadata`** gives the default, a `PropertyChanged` callback, a `CoerceValue` callback (run on every set, and again by
  `CoerceValue(target)`), `Inherits` (the value flows down to the controls below, until one has its own, as WPF's
  `FrameworkPropertyMetadataOptions.Inherits`) and `AffectsRender` (a change repaints the control). A validation callback (`Func<object?, bool>`) on the
  registration rejects a value: `SetValue` throws, and the old value stays. A value of the wrong type throws too.
- **Change notification**: when the effective value changes (not when the same value is set again) the callback runs, then the handlers added
  with `AddValueChanged(target, handler)`; on an inheriting property, every control below that takes the value hears the change as well.
- **`DependencyObject`** is a base for models: `GetValue`, `SetValue` and `ClearValue` as members, and `PropertyChanged` raised for every
  change, so a page binds to it as to any `INotifyPropertyChanged` model.
- **Attached properties** are registered with `RegisterAttached` and exposed through static `SetName(target, value)` and `GetName(target)`
  methods on the owner, as WPF's are.

In markup:

- A property backed by a dependency property (the control has a static `NameProperty` field) binds **TwoWay by default**: the binding listens
  through `AddValueChanged`, so the control needs no `NameChanged` event.
- An attached property is written `Owner.Name="value"`, or `prefix:Owner.Name` for an owner in a `clr-namespace:` namespace, and is set
  through `Owner.SetName(control, value)`. It takes a literal, `{x:Static}` or a `{Binding}`; a binding writes back (TwoWay or
  OneWayToSource) when the owner has a `NameProperty` dependency property and a `GetName`. `StackPanel.Size` stays the layout rule it was.

The sample `iConsole.Xaml.Test/Samples/Meter.xaml` uses all of it, and `MeterScreenTest` runs it on the virtual terminal.

## Events in markup

An attribute that names a public event of the element subscribes to it, three ways:

| Markup | What it does |
| --- | --- |
| `ValueChanged="OnNameChanged"` | Subscribes the page's method, of any accessibility; the C# compiler checks that its signature fits the event. |
| `Submitted="{Command Submit}"` | Runs the page's command when the event is raised. |
| `Submitted="{Binding SubmitCommand}"` | Runs the model's command (read when the event is raised, so a model that swaps it is followed). |

A command runs through `XamlBinding.RunCommand`: only when `CanExecute()` is true, started and not awaited (the raiser is often a key
handler, which must return at once), with the event's last argument, its `EventArgs` or a `Submitted` text, as the parameter, as
an `InvokeCommandAction` that passes the event arguments would. A delegate that returns a value cannot be bound to a command.

## What is not supported, and why

- **Resources** (`ResourceDictionary`, `{StaticResource}`, `{DynamicResource}`, `x:Key`), **styles, templates and triggers**: the dependency
  property system now gives them something to apply to, but the markup compiler does not read them yet. `{x:Static}` covers shared values,
  and an inherited attached property covers a value set once for everything in a panel.
- **`ElementName`, `RelativeSource`, nested paths, `UpdateSourceTrigger`, `FallbackValue`** in bindings: bindings are compiled against the one
  `x:DataType` model, as UWP's `x:Bind` is; they are reported as errors rather than ignored.
- **`DockPanel`'s side and `GridPanel`'s cells** as attached properties: they are still constructor/`Add` arguments of those panels.
- **BAML and loose XAML**: pages compile to C#; the run-time `XamlLoader` is a separate, smaller reader.
- **`x:Name` members are public by default** (WPF: `internal`), because the existing pages and their tests in other assemblies read them.
- **Pages that draw themselves.** Nine dialogs of `iTerminal.Presentation.Xaml` (`ContactsDialog`, `MailDialog`, `EnvironmentDialog`,
  `PermissionsDialog`, `ScannerDialog`, `WorkspacesDialog`, `VoiceRecorderDialog`, `BenchmarkDialog`, `StartupWarningDialog`) put a single
  `DrawingSurface` in their markup and paint the whole page in code, through its `Paint` delegate (`View.Paint = PaintContents`). The markup
  has no table, form-field grid or key/value list to express their layout, so they sit outside the markup model. Their code-behind runs to
  several hundred lines each (`MailDialog` is the longest, at over 1 100); a component of those shapes would retire them.

## Naming members of a page

A page member named after a member of its base class hides it (CS0108/CS0114), and the base member is the one the framework calls. The
renames of the hiding members of the application's pages are the pattern to follow: a drawing method is `PaintContents` (not `Render`, which
`Control` has), a footer text method is named for what it returns (`FooterHint`, not `FooterText`, which `Window` has), a dialog's
dismissal callback is `Dismissed` (not `Closed`, the event `Window` raises), and a command is named for its action, as the calculator's
`=` is `Evaluate` (not `Equals`).

## Visual Studio editor support

There is no iConsole designer. The support is the XML editor with schemas, which gives element and attribute completion, enum value lists,
and quick info from the schema annotations, and which does not produce false errors: the schemas are lax (an unknown child or a
`{Binding ...}` in a flag attribute is never flagged). The markup compiler itself runs in Visual Studio as it runs on the command line
(generators run in the IDE), so real errors appear in the error list as you type.

### The schemas

`XamlSchemaWriter` (in `iConsole.Xaml`) writes, from the controls of the assemblies it is given:

| File | Target namespace |
| --- | --- |
| `iconsole.xsd` | The presentation namespace (every mapped control). |
| `iconsole-default.xsd` | None: for pages that write their elements without a namespace (point at it with `xsi:noNamespaceSchemaLocation`). |
| `iconsole-controls.xsd`, `iconsole-controls-*.xsd`, `iconsole-xaml.xsd`, `iconsole-dialogs.xsd`, ... | `clr-namespace:<ns>`, one per CLR namespace of controls (iConsole, iConsole.Xaml, and the application's own, such as `iterminal-presentation-xaml-controls.xsd` for `FilePanel`). |
| `xaml-2006.xsd` | The `x:` directives, as global attributes the control schemas refer to. |
| `catalog.xml` | A Visual Studio schema catalog (`http://schemas.microsoft.com/xsd/catalog`) that maps each namespace to its file. |

Each control element lists its settable properties (flags and enums with their values, as a union with free text so a markup extension or a
different case is still valid), its events, the constructor values the fallback reads, `Command` and `Key`, `Size` and `StackPanel.Size`,
the attached properties of owners in the presentation namespace (`Owner.Name`), and
references to `x:Name`, `x:FieldModifier`, `x:Class`, `x:ClassModifier`, `x:DataType`, `x:Uid` (and `x:TypeArguments` on generic controls).
Abstract page base classes (`XamlScreen`, `XamlDialog`, `XamlPanel`) are elements too, for the WPF root form. An attached property is also
declared as a global attribute in its owner's own `clr-namespace:` schema (written even when that namespace has no controls), which the
prefixed form (`local:Dock.Side`) validates against through the elements' `anyAttribute`.

The checked-in copies are in the `Schemas` folder of each application project: `iTerminal.Presentation.Xaml`,
`iTerminal.Presentation.Widgets.Xaml` and `iTerminal.Application.DevelopmentStudio.Xaml`. Each is written from that project's own assembly.
Regenerate them after a control changes, for each project (the same command for the other two, with their names):

```bash
dotnet build iTerminal.Presentation.Xaml/iTerminal.Presentation.Xaml.csproj
dotnet run Tools/write-xaml-schemas.cs -- iTerminal.Presentation.Xaml/Schemas iTerminal.Presentation.Xaml/bin/Debug/net11.0/iTerminal.Presentation.Xaml.dll
```

(The tool writes only files whose content changed.) `iTerminal.Xaml.Test`'s `PageSchemaTest.SchemasAreCurrent_ForTheControlsOfTheProject` writes
the schemas of each project to a temporary folder and fails, listing the differences and these commands, when a checked-in file is missing,
extra or out of date. The page test passes against a stale schema (it only checks the pages), so this test is the one that catches drift.
Setting `ITERMINAL_WRITE_SCHEMA=<folder>` while running the generator tests writes the iConsole and iConsole.Xaml schemas alone.

### Connecting the schemas to a page

Use one of these (the XML editor honours all of them):

1. **`xsi:schemaLocation` in the page**, pairs of namespace and relative path, as the pages of `iTerminal.Presentation.Xaml` do:
   ```xml
   xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
   xsi:schemaLocation="clr-namespace:iConsole.Controls ../Schemas/iconsole-controls.xsd
                       http://schemas.microsoft.com/winfx/2006/xaml ../Schemas/xaml-2006.xsd"
   ```
   For elements without a namespace add `xsi:noNamespaceSchemaLocation="../Schemas/iconsole-default.xsd"`. Both are skipped by the compiler.
2. **The catalog**, once per machine: add `<Catalog href="<repository>\iTerminal.Presentation.Xaml\Schemas\catalog.xml" />` to the
   `catalog.xml` of Visual Studio's schema cache (`%VSINSTALLDIR%\Xml\Schemas\catalog.xml`), or copy the schemas and their catalog there.
   Every page whose namespaces are in the catalog then gets completion without `xsi:` attributes.
3. **The document's Schemas property** in the Properties window, for a one-off.

### Opening .xaml with the XML editor

Visual Studio picks the editor by extension. In a project without `UseWPF` it may still open `.xaml` with its XAML editor, which knows WPF
types only. Use **Open With... > XML (Text) Editor > Set as Default** once for `.xaml`; the XML editor then uses the schemas above. (A WPF
project on the same machine would then also open `.xaml` in the XML editor; choose "XAML Designer" there with Open With.) No item metadata
selects an editor reliably, which is why the targets set only `Generator=MSBuild:Compile` and leave `SubType` empty.

A VSIX (an editor factory for iConsole pages, or a designer) was considered and left out: it cannot be built or tested on Linux, where this
repository is developed and tested, and the XML editor with schemas covers completion and validation.

### What was verified, and what was not

Verified on Linux by tests and command-line builds:

- The generator output for every rule above (`iConsole.Xaml.Generator.Test/XamlSourceGeneratorTest`), and that every public concrete control
  of iConsole and iConsole.Xaml generates and compiles (`ControlCoverageTest`).
- The MSBuild items: a temporary project evaluated with `dotnet msbuild -getItem` (`MarkupItemsTest`).
- The schemas: they compile together in an `XmlSchemaSet`, name every control, list enum values and directives, the presentation namespace has
  no ambiguous names, the catalog maps every file, and pages in every accepted form validate without an error (`XamlSchemaTest`). Every page
  of the three application projects validates against their checked-in schemas (`iTerminal.Xaml.Test`'s `PageSchemaTest`), and those
  schemas match what the controls write (`SchemasAreCurrent_ForTheControlsOfTheProject`).
- The iTerminal XAML application end to end (`iTerminal.Xaml.Test`).

Not verified (Visual Studio cannot run here): that Visual Studio's XML editor offers the completion from these schemas, that it resolves
relative `href`s in a chained catalog, which editor it picks for `.xaml` in a non-WPF project, and how the generator's errors appear in its
error list. The schema and catalog formats are the documented ones; the behaviour inside Visual Studio is expected, not observed.
