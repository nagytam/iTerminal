# iConsole events: open issues

This file records the open issues with the events that `iConsole` declares, and the conventions needed to read them. Last
checked against `main` (61bf425c) on 2026-12-31 by source search; nothing was run. The highest issue number used is 4.

## Conventions

- **Delegate types.** `EventHandler`, `EventHandler<T>` or `PropertyChangedEventHandler`; no `Action`-typed events.
- **`ValueChanged`** for "value or content moved", on controls, data sources and models. **`*Changed`** for state that is
  not a value (`LanguageChanged`, `ModelChanged`, `FocusChanged`, `SearchChanged`, `WindowSizeChanged`, `StepChanged`,
  `CursorChanged`, and in `iConsole.Xaml` `CurrentItemChanged`, `SelectedItemChanged`, `TextChanged`).
- **Raising.** `X?.Invoke(this, ...)`, sometimes through a protected helper (`Window.RaiseClosed()`).
- **Consumed only when subscribed.** `TextBox.Submitted` and `SearchBox.Submitted` take Enter only while something listens.
- **Cancellable close.** `Window.Closing` can set `Cancel`; every close override calls `BeginClose()` first
  (`key-patterns.md`).
- **Markup.** XAML can bind an event to a command (`ValueChanged="{Command Save}"`), so a search for `+=` alone does not
  find every subscriber.

## Issues

1. **Activation names are not uniform.** `Activated`, `ItemActivated`, `RowActivated`, `SegmentActivated`,
   `DateActivated`, `ItemInvoked`, `Clicked` and `StepClicked` all mean "the user chose this item". A written convention
   would help: `*Activated` for "the user chose it", `*Requested` for "the control asks the host to do something",
   `*Clicked` only for a pointer-specific event. Renaming breaks subscribers, so do it with an obsolete period or in one sweep.
   - Files: `CheckList.cs`, `LinkLabel.cs`, `VirtualRowsControl.cs`, `Table.cs`, `Breadcrumb.cs`, `Calendar.cs`, `Toast.cs`,
     `StepIndicator.cs`, `Toolbar.cs`.
2. **`ValueChanged` payload differs.** Most controls send none and the handler reads the value. `Expander.ValueChanged`
   sends `bool`, and `ToggleButton.Toggled` sends `bool` under another name. Document it or add a `Toggled` alias.
   - Files: `Expander.cs`, `ToggleButton.cs`.
3. **Three events have no subscribers.** `FilePicker.Loaded`, `Wizard.StepChanged` and `VirtualRowsControl.CursorChanged`
   are raised and nothing listens (no `+=` or markup binding found). Document them as public API or remove them.
   - Files: `FilePicker.cs:48`, `Wizard/Wizard.cs:44`, `VirtualRowsControl.cs:67`.
4. **Cancellable close exists only on `Window`.** Wizards and popups close through `Finished`, `Cancelled` or `Dismissed`,
   with no cancel step. It matters only if one of them needs to veto a close.
   - Files: `Window.cs`, `Wizard/Wizard.cs`, `Alert.cs`.

## Not verified

- **Handler exceptions.** Events are raised with a bare `Invoke`, so an exception in a handler propagates into the raiser
  (key handler, `Draw` or a job pass). Whether any raise site catches and logs was not read.
- **Render-thread raises.** The threading rule is documented only for `IVirtualDataSource.ValueChanged`; the thread of other
  data-source and model events was not checked.
- **Subscriber lifetime.** Long-lived publishers (`ILocalizer.LanguageChanged`, the terminal focus events,
  `IContentModelService.ModelChanged`) hold their subscribers; whether every short-lived subscriber unsubscribes was not checked.
