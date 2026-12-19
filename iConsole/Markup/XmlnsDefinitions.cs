using iConsole.Markup;

// The control namespaces a page names through the presentation namespace, without clr-namespace prefixes. The order is the order of the
// lookup; no two of these namespaces declare a public control of the same name (the generator's schema test checks it).
[assembly: XmlnsDefinition(XamlNamespaces.Presentation, "iConsole.Controls")]
[assembly: XmlnsDefinition(XamlNamespaces.Presentation, "iConsole.Controls.Buttons")]
[assembly: XmlnsDefinition(XamlNamespaces.Presentation, "iConsole.Controls.Charts")]
[assembly: XmlnsDefinition(XamlNamespaces.Presentation, "iConsole.Controls.Editors")]
[assembly: XmlnsDefinition(XamlNamespaces.Presentation, "iConsole.Controls.PopUpWindows")]
[assembly: XmlnsDefinition(XamlNamespaces.Presentation, "iConsole.Controls.Progress")]
[assembly: XmlnsDefinition(XamlNamespaces.Presentation, "iConsole.Controls.ScrollBar")]
[assembly: XmlnsDefinition(XamlNamespaces.Presentation, "iConsole.Controls.StatusBar")]
[assembly: XmlnsDefinition(XamlNamespaces.Presentation, "iConsole.Controls.Tabs")]
[assembly: XmlnsDefinition(XamlNamespaces.Presentation, "iConsole.Controls.Viewers")]
[assembly: XmlnsDefinition(XamlNamespaces.Presentation, "iConsole.Controls.Wizard")]
