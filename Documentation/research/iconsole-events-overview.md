# iConsole events: overview

> Historical record, written before the XAML migration. `iTerminal.Core` has since been split into `iTerminal.Domain`, `iTerminal.Application`, `iTerminal.Infrastructure` and `iTerminal.Presentation`; `iTerminal.Presentation.Dialogs` became `iTerminal.Presentation.Xaml`, and the end-to-end suite `iTerminal.Test` became `iTerminal.Xaml.Test`. The findings keep the names of that time.

This document surveys the events that iConsole declares: their payloads, their names, who raises them and who subscribes to them. It records the conventions the code follows, the inconsistencies a new contributor will meet, and the events that nothing subscribes to. It is an inventory of the current code (after PRs #940 and #941), not a plan. Items that need a change are listed under "Issues" with the file to look at first.

Counts were taken from a repository-wide search of `event` declarations in `iConsole`, `iTerminal.Core`, `iTerminal.Presentation.Widgets` and `iTerminal.Application.DevelopmentStudio`, and of `X +=` subscriptions in the same projects and in the test projects. They are close to exact but not a parser's output.

## Conventions

- **Delegate types.** Events use `EventHandler` (no payload), `EventHandler<T>` (typed payload) or `PropertyChangedEventHandler` (the MVVM-style models). `Action` and `Action<T>` events were converted to `EventHandler<T>` in #940; no `Action`-typed event remains.
- **`ValueChanged` for "value or content moved".** Adopted in #941. The name is used by controls (`TextBox`, `CheckBox`, `Slider`, `Calendar`, `Pagination`, `NumericUpDown`, `ComboBox`, `Splitter` and others) and by the data sources and models (`ICalendarModel`, `IVirtualDataSource`, `ListDataSource`, `PagedDataSource`, `INotificationService`). `Expander` also uses it, with a `bool` payload.
- **`*Changed` for state that is not a value.** `LanguageChanged`, `ModelChanged`, `FocusChanged`, `SearchChanged`, `WindowSizeChanged`, `StepChanged`, `CursorChanged`.
- **Raising.** Events are raised with `X?.Invoke(this, ...)`. A few go through a protected helper: `Window.RaiseClosed()`, `OnPropertyChanged()`, `OnFocusChanged()`.
- **Consumed only when subscribed.** `TextBox.Submitted` and `SearchBox.Submitted` consume Enter only while something listens; otherwise Enter reaches the dialog's default button. The rule is documented in `ui-framework/input-and-navigation-controls.md`.
- **Cancellable close.** `Window.Closing` is `EventHandler<CancelEventArgs>`. A handler can set `Cancel` to keep the window open; `Closed` is then not raised. Every close override calls `BeginClose()` before its clean-up, as documented in `key-patterns.md`.
- **Threads.** `IVirtualDataSource.ValueChanged` may be raised on any thread; controls only use it to request a repaint. The rule is in `ui-framework.md`.

## Event groups

| Group | Events | Notes |
| --- | --- | --- |
| Value and content | `ValueChanged` (`EventHandler` on most controls, `EventHandler<bool>` on `Expander`) | Most handlers read the new value from the control. |
| Text input | `TextBox.Submitted`, `SearchBox.Submitted`, `SearchBox.SearchChanged`, `SearchBox.Cleared`, `Chips.AddRequested` | `Submitted` carries the text. |
| Activation and clicks | `Activated` (`CheckList`, `LinkLabel`), `ItemActivated` (`VirtualRowsControl`), `RowActivated` (`Table`), `ItemInvoked` (`Toolbar`), `SegmentActivated` (`Breadcrumb`), `DateActivated` (`Calendar`), `Clicked` (`Toast`), `StepClicked` (`StepIndicator`) | Several names for "the user chose this item". See Issues. |
| Requests to the host | `SelectRequested` (`RadioButton`), `SortRequested` (`Table`, `VirtualTable`), `AddRequested` (`Chips`), `PathChosen` (`FilePicker`), `Edited` (`HexEditorControl`), `Toggled` (`ToggleButton`) | The control does not act on the request itself; the host does. |
| Focus | `Control.GotFocus`, `Control.LostFocus`, `ITerminalFocusService.FocusChanged`, `FocusRegained`, `TerminalInputUtf8Decoder.FocusReported`, `CellSizeReported` | `GotFocus` and `LostFocus` also fire when a parent takes focus through `SetParentFocus`. |
| Window and dialog lifecycle | `Window.Closing` (cancellable), `Window.Closed`, `Alert.Dismissed`, `Countdown.Finished`, `Wizard.Finished`, `Wizard.Cancelled`, `Wizard.StepChanged`, `MainLoopWatchDog.Stalled`, `MainLoopWatchDog.Recovered` | `Closing`/`Closed` is the clearest pair. |
| Models and data sources | `ICalendarModel.ValueChanged`, `IVirtualDataSource.ValueChanged`, `ListDataSource.ValueChanged`, `PagedDataSource.ValueChanged`, `IContentModelService.ModelChanged`, `INotificationService.ValueChanged`, `ConsoleOwnership.Reacquired`, `ILocalizer.LanguageChanged` | Long-lived, many subscribers. |
| Jobs and input | `ConsoleBufferRendererJob.WindowSizeChanged`, `KeyboardEventPublisherJob.KeyEvent`, `Scrolled` (`ScrollView`), `CursorChanged` (`VirtualRowsControl`) | Hot path: handlers must return within the 200 ms budget. |
| Property change | `PropertyChanged` on `Control`, `ObservableValue`, `Position`, `Size`, `HierarchicalItemModel`, `ListBoxModel`, `ScrollableModel`, `SearchModel`, `TextModel`, `BackgroundTask`, `TaskManager` | The most subscribed event. |

## Subscriber counts

Subscriptions (`X +=`) in the four production projects and both test projects. The count includes test subscriptions, so the production number is lower for most rows.

| Count | Events |
| --- | --- |
| 70+ | `PropertyChanged` (73), `ValueChanged` (72) |
| 9-10 | `Closed` (9), `ModelChanged` (10), `Activated` (10), `IndexingProgressChanged` (9) |
| 5-7 | `Closing` (7), `RowActivated` (7), `SegmentActivated` (7), `SearchChanged` (7), `SortRequested` (6), `Saved` (6), `LanguageChanged` (6), `Stalled` (5), `Finished` (5) |
| 1-4 | Every other event, including `Submitted` (3), `Toggled` (4), `ItemInvoked` (4), `AddRequested` (4), `StateChanged` (4), `WindowSizeChanged` (4), `ItemActivated` (3), `Dismissed` (3), `Edited` (3), `PathChosen` (3), `FocusReported` (3), `GotFocus` (3), `LostFocus` (3) |
| 0 | `CursorChanged` (raised, no subscriber), `Loaded` (`FilePicker`, raised, no subscriber), `StepChanged` (`Wizard`, raised, no subscriber) |

The three zero-subscriber events are listed under Issues.

## Issues

1. **Activation names are not uniform.** `Activated`, `ItemActivated`, `RowActivated`, `SegmentActivated`, `DateActivated`, `ItemInvoked`, `Clicked` and `StepClicked` all mean "the user chose this item". A written convention would help: `*Activated` for "the user chose it", `*Requested` for "the control asks the host to do something", `*Clicked` only for a pointer-specific event. Renaming is a breaking change for subscribers, so it should be paired with an obsolete-attribute period or done in one sweep.
   - Files: `CheckList.cs`, `LinkLabel.cs`, `VirtualRowsControl.cs`, `Table.cs`, `Breadcrumb.cs`, `Calendar.cs`, `Toast.cs`, `StepIndicator.cs`, `Toolbar.cs`.
2. **`ValueChanged` payload differs.** Most controls send no payload and the handler reads the value. `Expander.ValueChanged` sends `bool`, and `ToggleButton.Toggled` also sends `bool` under a different name. #941 kept `Expander`'s payload on purpose. A second payload-carrying event is confusing; the answer is either documentation or a `Toggled` alias, not a rename.
   - Files: `Expander.cs`, `ToggleButton.cs`.
3. **Three events have no subscribers.** `FilePicker.Loaded`, `Wizard.StepChanged` and `VirtualRowsControl.CursorChanged` are raised but not listened to in the code. Either document them as public API for embedders or remove them.
   - Files: `FilePicker.cs:48`, `Wizard/Wizard.cs:44`, `VirtualRowsControl.cs:67`.
4. **Cancellable close exists only on `Window`.** Dialogs, wizards and popups close through `Finished`, `Cancelled` or `Dismissed`, with no cancel step. Whether that matters depends on whether those dialogs need to veto a close; the `Window` pattern could be reused if so.
   - Files: `Window.cs`, `Wizard/Wizard.cs`, `Alert.cs`.

## Not verified

- **Handler exceptions.** Events are raised with a bare `Invoke`, so an exception in a handler propagates into the raiser: a key handler, `Draw`, or a job pass. The code was not read to see whether any raise site catches and logs. This matters for the 200 ms budget and for the watchdog, which only times passes.
- **Render-thread raises.** The threading rule is documented only for `IVirtualDataSource.ValueChanged`. Other data-source and model events were not checked for the thread that raises them.
- **Subscriber lifetime.** Long-lived publishers (`ILocalizer.LanguageChanged`, `ITerminalFocusService` events, `IContentModelService.ModelChanged`) hold their subscribers until unsubscribed. Whether every subscriber in `iTerminal.Core` unsubscribes was not checked.

## Method

- `event` declarations: repository search of `iConsole`, `iTerminal.Core`, `iTerminal.Presentation.Widgets`, `iTerminal.Application.DevelopmentStudio`.
- Raise sites: `X?.Invoke` and `X.Invoke` for each name.
- Subscribers: `X +=` tally across the production and test projects, with `Loaded`, `CursorChanged` and `StepChanged` checked by hand.
- Commits `1d95525d` (#940) and `afbc2a9c` (#941) for the naming and payload decisions.
