using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("iTerminal.Presentation.Widgets.Test")]
// The XAML widgets reuse the dialogs' formatting (the forecast chart and table, the place titles, the key hints) instead of copying it.
[assembly: InternalsVisibleTo("iTerminal.Presentation.Widgets.Xaml")]
