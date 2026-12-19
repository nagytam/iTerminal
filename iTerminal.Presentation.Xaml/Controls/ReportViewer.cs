using iConsole.Controls.Viewers;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>A read-only text viewer markup can create.</summary>
public sealed class ReportViewer(IThemeService themeService) : TextViewerControl(false, themeService);
