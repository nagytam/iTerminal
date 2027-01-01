# Home automation features overview

This document lists the home automation features, protocols and tools that could suit iTerminal as a dual-pane file manager and terminal. It is a current-state document: it holds only open items (missing or partly present).

- **Date:** 2027-01-01. Second run (first run 2026-12-31).
- **Searched:** branch `feature/sun-quake-swiss-air-widgets` at commit `56c1c4fc`.
- **Basis:** official documentation, specifications and project repositories, not run-time behaviour. No device or hub was contacted. Versions and dates come from the GitHub releases API, PyPI, NuGet or the project's release page, read 2027-01-01. The Apple, Alexa, Modbus, Shelly RPC, Domoticz JSON API, ioBroker REST-API and Home Assistant auth pages were not read again; their statements are from 2026-12-31. A statement that rests on a search snippet or on a page that could not be read is marked **unverified**.
- **Highest item number used: 27.**
- **"Not found" convention:** a case-insensitive search of `*.cs`, `*.csproj`, `*.props` and `*.xaml` in `iConsole*` and `iTerminal*`, with test, installer, packaging and notice folders and the syntax highlighter's keyword lists left out. The terms are listed per item.

No feature made for home automation was found in the source. The app's MCP client (added after the first run) can reach a hub that serves MCP; see items 25 and 27. These terms returned nothing: `home assistant`, `openhab`, `domoticz`, `iobroker`, `node-red`, `homekit`, `mqtt`, `zigbee`, `z-wave`, `zwave`, `matter controller`, `matterjs`, `commissioning`, `openthread`, `knx`, `modbus`, `shelly`, `tasmota`, `esphome`, `huebridge`, `hue bridge`, `philips`, `smartthings`, `google home`, `smart home`, `home automation`, `webhook`, `ClientWebSocket`, `System.Net.WebSockets`, `mdns`, `zeroconf`, `bonjour`, `coap`, `thermostat`. As whole words, `hass` returned nothing and `alexa` matched only the name "Alexander".

## What iTerminal already has

| Part | What it gives a home automation feature | Where |
| --- | --- | --- |
| URL schemes and content models | A hub or broker can be a drive, as `docker://` and `dav://` are | `iConsole/Data/Container.cs`, `ContentModelService` |
| Saved connection profiles and secrets | Host, port and user in a profile; tokens in the vault or password manager | `NetworkConnectionProfile`, `NetworkProfileService`, `PasswordManager` |
| Trust on first use for host certificates | Pinning a hub or bridge with a self-signed certificate | `TrustedHostStore` |
| SSH and SMB drives, the editor, folder comparison | A hub's configuration folder can already be browsed, edited, copied and compared when the hub shares it over SSH or SMB | `ContentModelSshDrive`, `ContentModelSmbDrive` |
| Charts, metric tiles, log view | History graphs, sensor tiles, live logs | `iConsole/Controls/Charts/`, `MetricTile.cs`, `LogView.cs` |
| Jobs, toasts, menu bar indicators | Background watching and alerts inside the app; the earthquake and Swiss warning alarms already poll a source and notify only on new events | `iConsole/Jobs/`, `INotificationService`, `XamlIndicator` with `WidgetIndicators`, `EarthquakeAlarmJob`, `SwissWarningAlarmJob` |
| Widget registration | Tools menu entries and dialogs without changing the core | `AddWidgets()`, `IToolsMenuContribution`, `IStatusBarHotKey` |
| AI tools, MCP client and approval dialog | MCP servers over stdio or Streamable HTTP, a bearer token from an environment variable or the password manager (sent only over https or to loopback), single tools can be turned off | `McpConnector`, `AiExtensions`, `ApprovalDialog` |
| Bluetooth device manager | Lists, scans, pairs and connects; it does not read advertisement data | `IBluetoothService`, `BluetoothDialog` |

## Products and protocols

| Name | Kind | Licence | Version and date | Link |
| --- | --- | --- | --- | --- |
| Home Assistant | Hub, REST and WebSocket APIs, MCP server | Apache-2.0 | 2026.12.4, 2026-12-28 | [REST](https://contributors.home-assistant.io/core/internals/rest-api/), [WebSocket](https://contributors.home-assistant.io/core/internals/websocket-api/) |
| openHAB | Hub, REST API, MCP server add-on | EPL-2.0 | 5.3.0, 2026-12-22 | [REST](https://www.openhab.org/docs/configuration/restdocs.html), [MCP](https://www.openhab.org/addons/integrations/mcp/) |
| Domoticz | Hub, JSON API, built-in MCP server | GPL-3.0 | 2027.1, 2027-01-01 | [JSON API](https://wiki.domoticz.com/Domoticz_API/JSON_URL%27s), [MCP](https://github.com/domoticz/domoticz/blob/master/docs/mcp.wiki) |
| ioBroker REST-API adapter | Hub adapter | Apache-2.0 | 4.3.1, 2026-12-29 | [repository](https://github.com/ioBroker/ioBroker.rest-api) |
| ioBroker MCP adapter | Hub adapter, MCP server | MIT | 1.11.4, 2026-12-27 | [repository](https://github.com/ioBroker/ioBroker.mcp) |
| Node-RED | Flow automation, Admin HTTP API | Apache-2.0 | 5.0.12, 2026-12-18 | [Admin API](https://nodered.org/docs/api/admin/methods/) |
| MQTT | Protocol, OASIS Standard 5.0 (2019-03-07) | open standard | 5.0 | [specification](https://docs.oasis-open.org/mqtt/mqtt/v5.0/mqtt-v5.0.html) |
| MQTTnet | .NET MQTT client and broker library | MIT | 5.2.0, 2026-07-01 | [repository](https://github.com/dotnet/MQTTnet) |
| Zigbee2MQTT | Zigbee bridge over MQTT | GPL-3.0 | 2.15.0, 2027-01-01 | [topics](https://www.zigbee2mqtt.io/guide/usage/mqtt_topics_and_messages.html) |
| Z-Wave JS UI | Z-Wave gateway with MQTT and WebSocket | MIT | 11.29.0, 2026-12-28 | [repository](https://github.com/zwave-js/zwave-js-ui) |
| Matter | Protocol | specification of the Connectivity Standards Alliance | 1.6, 2026-06-17; 1.6.1, September 2026 (secondary source, unverified) | [1.6](https://csa-iot.org/newsroom/press-releases/matter-1-6-enables-more-intuitive-setup-multi-ecosystem-experiences-and-context-driven-control/), [1.6.1 report](https://matter-smarthome.de/en/development/matter-1-6-1-arrives-on-the-first-platforms/) |
| matterjs-server | Matter controller with a WebSocket server; replaces the archived python-matter-server | Apache-2.0 | 1.6.2, 2026-12-17 | [repository](https://github.com/matter-js/matterjs-server) |
| Shelly Gen2+ | Local JSON-RPC over HTTP, WebSocket, MQTT | vendor documentation | rolling | [RPC](https://shelly-api-docs.shelly.cloud/gen2/General/RPCProtocol), [authentication](https://shelly-api-docs.shelly.cloud/gen2/General/Authentication) |
| Tasmota | Device firmware with HTTP and MQTT commands | GPL-3.0 | 16.1.0, 2026-12-17 | [commands](https://tasmota.github.io/docs/Commands/) |
| ESPHome | Device firmware; native API (protocol buffers) and web REST | GPL-3.0 (C++), MIT (Python) | 2026.12.3, 2026-12-29 | [web API](https://esphome.io/web-api/), [native API](https://esphome.io/components/api/) |
| Philips Hue CLIP v2 | Local bridge API | vendor terms (unverified) | unverified: the developer page needs a login | [developer site](https://developers.meethue.com/develop/hue-api-v2/getting-started/) |
| BTHome v2 | Bluetooth LE advertisement format for sensors | open format | v2, November 2022 | [format](https://bthome.io/format/) |
| Modbus, Modbus Security | Industrial and energy meter protocol | open specification | application protocol 1.1b3; security over TLS, port 802 | [specifications](https://www.modbus.org/modbus-specifications) |
| NModbus | .NET Modbus library | MIT | 3.0.83 (4.0 is alpha) | [repository](https://github.com/NModbus/NModbus) |

### Existing terminal and command-line clients

| Name | What it does | Licence | Version and date | Link |
| --- | --- | --- | --- | --- |
| hass-cli | Home Assistant command line | not detected by GitHub; PyPI says Apache 2.0 | 1.0.1, 2026-12-07 | [repository](https://github.com/home-assistant-ecosystem/home-assistant-cli) |
| hastty | Terminal view of Home Assistant dashboards over the WebSocket API | MIT | 0.1.5, 2026-10-02 | [repository](https://github.com/jmleclercq/hastty) |
| HOM3 | Terminal interface for Home Assistant in the style of k9s | not detected by GitHub (unverified) | 1.0.4, 2026-06-15 | [repository](https://github.com/imaustink/hom3) |
| homeassistant-cli (rvben) | Command line for entities, actions and event streams | MIT | 0.2.5, 2026-09-27 | [repository](https://github.com/rvben/homeassistant-cli) |
| hactl | Command line for diagnosis and configuration, written to be driven by a model | MIT | 2026.12.7, 2026-12-23 | [repository](https://github.com/hemm-ems/hactl) |
| mqttui | MQTT topic browser and publisher in the terminal | GPL-3.0 | 0.24.0, 2026-08-09 | [repository](https://github.com/EdJoPaTo/mqttui) |
| MQTTX | MQTT desktop and command-line client | Apache-2.0 | 1.14.1, 2026-12-23 | [repository](https://github.com/emqx/MQTTX) |
| openhue-cli | Philips Hue command line | Apache-2.0 | 0.27, 2026-12-04 | [repository](https://github.com/openhue/openhue-cli) |

The GPL tools are references for behaviour only; their code is not to be copied.

## Open items

A "safety" note means the feature can change a physical thing or the hub itself. Such an action must ask first, as destructive file operations do, and must not run from a single key press.

### Hubs

**1. Home Assistant connection and entity drive.** Missing: no way to connect to a hub or list what it holds. A read-only drive with areas or domains as folders, entities as rows (state, unit, last change) and F3 showing the attributes as JSON. Every later Home Assistant item builds on it. **Fits:** a new scheme (`hass://`), a content model and an `I*Service` in the way `dav://` is built; a connection profile with the long-lived token in the vault; the end-to-end suite needs a sandbox replacement. A long-lived token is valid for 10 years and carries the user's rights, so it must never sit in a URL or a plain setting. **Seen in:** [REST](https://contributors.home-assistant.io/core/internals/rest-api/) (`/api/states`, bearer token, port 8123), [auth](https://contributors.home-assistant.io/core/internals/auth-api/). The old device registry fields are due to go in Core 2027.8 ([developer blog](https://contributors.home-assistant.io/blog/2026/08/19/device-registry-websocket-api-changes)), so new code uses `config_entry_id`. **Not found:** `home assistant`, `hass`, `smart home`. **Effort:** M.

**2. Run Home Assistant actions, scenes, scripts and automations.** Missing. Actions offered on the focused entity (turn on and off, set a value, activate a scene, run a script, trigger or disable an automation). **Fits:** commands gated on the `hass://` model; the footer y/n confirmation; multi-selection must list what it will change. **Seen in:** [REST](https://contributors.home-assistant.io/core/internals/rest-api/) (`POST /api/services/<domain>/<service>`), [WebSocket](https://contributors.home-assistant.io/core/internals/websocket-api/) (`call_service`). **Not found:** as item 1. **Safety:** controls locks, alarms, heating, garage doors and mains power; ask before every action, with a stronger wording for those classes. **Effort:** M.

**3. Live state updates.** Missing: nothing in the app uses a WebSocket. A subscription updates rows in place. **Fits:** a background task or job; results written back with the `IsCurrentUrl()` guard; no blocking on the job thread. **Seen in:** [WebSocket](https://contributors.home-assistant.io/core/internals/websocket-api/) (`auth_required`, `auth`, `subscribe_entities`, which sends compressed changes, and `subscribe_events`). **Not found:** `ClientWebSocket`, `System.Net.WebSockets`. **Effort:** M.

**4. State history and logbook.** Partly present: `LineChart`, `Sparkline` and `LogView` exist; no hub data reaches them. A history graph and a logbook list for the focused entity, with CSV export to the other panel. **Fits:** a dialog or `preview://`-style quick view over the drive. **Seen in:** [REST](https://contributors.home-assistant.io/core/internals/rest-api/) (`/api/history/period`, `/api/logbook`). **Not found:** `hass`, `logbook`. **Effort:** M.

**5. Energy and long-term statistics.** Partly present: `BarChart` exists; the only energy code is the unit converter (`UnitCatalog`). Consumption and production by hour, day and month. **Fits:** a widget dialog in `iTerminal.Presentation.Widgets`. **Seen in:** [recorder.get_statistics](https://www.home-assistant.io/actions/recorder.get_statistics/) (periods from 5 minutes to a year; needs a response variable). Calling it over REST and the WebSocket statistics commands are **unverified**. **Not found:** `kwh` and `energy` outside the unit converter and unrelated code, `statistics_during_period`. **Effort:** M, after item 1.

**6. Camera snapshots.** Partly present: the F3 image viewer shows a picture file; no camera source exists. F3 on a camera entity shows one still; F5 saves it. **Fits:** the `hass://` drive returning the image bytes to the existing viewer. Streaming video is left out. **Seen in:** [REST](https://contributors.home-assistant.io/core/internals/rest-api/) (`/api/camera_proxy/<entity_id>`). **Not found:** `rtsp`, `onvif`, `camera_proxy`. **Effort:** S. Privacy: a snapshot shows the home; do not cache it to disk without being asked.

**7. Hub error log and configuration check.** Missing. Open the error log in the log view and run the configuration check after editing a configuration file. **Fits:** two commands on the `hass://` drive. **Seen in:** [REST](https://contributors.home-assistant.io/core/internals/rest-api/) (`/api/error_log`, `/api/config/core/check_config`, both administrator only). **Not found:** `check_config`, `error_log`. **Effort:** S. Logs can hold addresses and device names.

**8. Configuration editing with a check on save.** Partly present: a shared configuration folder can be browsed and edited through the SSH and SMB drives. Missing: after saving a `.yaml` file there, offer the hub's configuration check, and offer a copy of the previous file first. **Fits:** the editor's save path plus item 7. **Seen in:** the check endpoint of item 7. **Not found:** `check_config`. **Effort:** S. Safety: a broken configuration can stop automations; never restart the hub without asking. `secrets.yaml` must not be copied into logs, caches or AI prompts.

**9. Hub backups as files.** Missing. List backups, create one, copy it to the other panel. **Fits:** a folder on the `hass://` drive. **Seen in:** [backup integration](https://www.home-assistant.io/integrations/backup/) (`backup.create`, `backup.create_automatic`). Listing over WebSocket and download over REST are **unverified** (search snippet only). **Not found:** `hass`, `backup.create`. **Effort:** M. A backup holds the hub's secrets; restore is out of scope.

**10. openHAB drive.** Missing. Items and Things as rows, state changes from the event stream, commands on an item. **Fits:** a second content model behind the same hub service interface as item 1. **Seen in:** [REST](https://www.openhab.org/docs/configuration/restdocs.html) (API tokens, `/rest/events?topics=`; by default anyone on the LAN has user access). [openHAB 5.3](https://www.openhab.org/blog/2026-12-22-openhab-5-3-release) fixes 27 security advisories, five critical, so the drive should show the server version. **Not found:** `openhab`. **Safety:** as item 2. **Effort:** M.

**11. Node-RED flows as files.** Missing. Flows shown as JSON files that can be viewed, copied out as a backup and compared with a saved copy. **Fits:** a small drive over the Admin API, with the existing JSON viewer and compare. **Seen in:** [Admin API](https://nodered.org/docs/api/admin/methods/) (`GET /flows`, `POST /auth/token`). **Not found:** `node-red`. **Effort:** S for read and backup. Safety: writing flows back (`POST /flows`, `PUT /flow/:id`) replaces running automations and must ask. `POST /nodes` installs code on the server and is left out.

**12. Domoticz and ioBroker.** Missing. The same device listing for these two hubs. **Fits:** further backends behind the item 1 interface. **Seen in:** [Domoticz JSON API](https://wiki.domoticz.com/Domoticz_API/JSON_URL%27s) (`/json.htm`, Basic header; the credentials-in-URL form it also allows must not be used), [ioBroker REST-API](https://github.com/ioBroker/ioBroker.rest-api). **Not found:** `domoticz`, `iobroker`. **Safety:** as item 2. **Effort:** M each.

### Protocols

**13. MQTT topic browser.** Missing. A broker as a drive: topic levels as folders, the last payload as a file, a live message log. It reaches Zigbee2MQTT, Z-Wave JS UI, Tasmota, Shelly and Domoticz without a hub. **Fits:** a scheme (`mqtt://`), a content model, `LogView`, MQTTnet in `iTerminal.Infrastructure`, TLS with certificate checking through `TrustedHostStore`. **Seen in:** [MQTT 5.0](https://docs.oasis-open.org/mqtt/mqtt/v5.0/mqtt-v5.0.html) (topic filters, wildcards, retained and will messages), [MQTTnet](https://github.com/dotnet/MQTTnet), [mqttui](https://github.com/EdJoPaTo/mqttui). **Not found:** `mqtt`. **Effort:** M. A topic has no listing command: the tree shows only what has arrived since the subscription, and it must be capped.

**14. MQTT publish.** Missing. Publish a payload typed or taken from a file to a chosen topic. **Fits:** a command on the `mqtt://` drive. **Seen in:** [MQTT 5.0](https://docs.oasis-open.org/mqtt/mqtt/v5.0/mqtt-v5.0.html); [Zigbee2MQTT 2.15.0](https://github.com/Koenkk/zigbee2mqtt/releases/tag/2.15.0) adds a transaction response for device set and get, which can show whether a command was applied. **Not found:** `mqtt`. **Safety:** a message can switch any device on the broker; show topic, payload and retain flag and ask. A retained message stays until it is cleared. **Effort:** S, after item 13.

**15. Zigbee2MQTT view.** Missing. Device and group lists, bridge log, network map and a configuration backup saved to a panel. **Fits:** a folder layout over item 13. **Seen in:** [topics](https://www.zigbee2mqtt.io/guide/usage/mqtt_topics_and_messages.html) (`bridge/devices`, `bridge/logging`, `bridge/request/backup` returns a zip, `bridge/request/permit_join` with a duration of at most 254 seconds, `bridge/request/networkmap`). **Not found:** `zigbee`. **Safety:** permit join opens the network to new devices and needs a confirmation and a time limit; a network map scan can slow the network. **Effort:** S. A Z-Wave JS UI view over its MQTT API is the same kind of work ([repository](https://github.com/zwave-js/zwave-js-ui); its topic details are unverified).

**16. Matter devices through a controller server.** Missing. Listing nodes and attributes from a running matterjs-server over its WebSocket. **Fits:** a further backend beside item 1. Home Assistant users already get Matter devices through items 1 and 2. **Seen in:** [matterjs-server](https://github.com/matter-js/matterjs-server), [Matter 1.6](https://csa-iot.org/newsroom/press-releases/matter-1-6-enables-more-intuitive-setup-multi-ecosystem-experiences-and-context-driven-control/). The message format was not read (**unverified**). **Not found:** `matter controller`, `commissioning`. **Safety:** as item 2; no commissioning or decommissioning. **Effort:** L.

**17. Bluetooth LE sensor readings (BTHome).** Partly present: the Bluetooth manager scans and lists devices; it does not read advertisement data. Show temperature, humidity and other readings from BTHome sensors. **Fits:** `IBluetoothService` with an advertisement source per platform, and a decoder in `iTerminal.Application`. **Seen in:** [BTHome v2](https://bthome.io/format/) (service UUID `0xFCD2`, AES-CCM with a 16-byte key). **Not found:** `GATT`, `BluetoothLE`, `LowEnergy`, `BLE`, `advertisement`. **Effort:** L: the platform APIs differ. The bind key belongs in the vault. Command objects in advertisements are shown, never sent.

**18. Modbus TCP register reader.** Missing. Read registers from a host the user names, for energy meters and inverters. **Fits:** a `NetworkToolKind` in the network tools, or a small dialog. **Seen in:** [specifications](https://www.modbus.org/modbus-specifications), [NModbus](https://github.com/NModbus/NModbus). **Not found:** `modbus`. **Effort:** S. Read only: plain Modbus TCP has no authentication, and a write can drive equipment.

### Local devices

**19. Shelly devices.** Missing. Status, switch control and configuration backup for a Shelly on the local network, without a hub. **Fits:** a device backend with the password in the vault. **Seen in:** [RPC](https://shelly-api-docs.shelly.cloud/gen2/General/RPCProtocol), [authentication](https://shelly-api-docs.shelly.cloud/gen2/General/Authentication) (digest with SHA-256; MQTT, UART, the outbound WebSocket, `Shelly.GetDeviceInfo` and `/shelly` are exempt). **Not found:** `shelly`. **Safety:** switches mains power; ask first. **Effort:** M.

**20. Tasmota devices.** Missing. Status and commands. **Fits:** best over MQTT (items 13 and 14), with `cmnd/<topic>/<command>`. **Seen in:** [commands](https://tasmota.github.io/docs/Commands/). The HTTP form puts user and password in the URL in plain text, which the project rules do not allow; use it only for a device without a password, or not at all. **Not found:** `tasmota`. **Safety:** switches mains power. **Effort:** S after item 13.

**21. ESPHome devices.** Missing. Entity list, live states and the device log. **Fits:** the web server's REST endpoints and `/events` stream, shown in the drive and `LogView`; the native API (port 6053) would need the protocol buffer definitions. **Seen in:** [web API](https://esphome.io/web-api/) (`/<domain>/<entity_name>`, server-sent `state` and `log` events; since 2026.8.0 identifiers use entity names), [web server](https://esphome.io/components/web_server/) (optional `auth`; the default is `basic` and is documented to change to `digest` in 2027.1.0, so support both and never send `basic` without TLS unasked), [native API](https://esphome.io/components/api/) (encryption only when a key is set). **Not found:** `esphome`, `EventStream`, `text/event-stream`, `ServerSentEvent`, `SseParser`. **Safety:** covers and alarm panels can be driven; ask first. **Effort:** M.

**22. Philips Hue bridge.** Missing. Lights, rooms and scenes. **Fits:** a device backend; the bridge certificate checked through a pinned certificate authority or `TrustedHostStore`; the application key in the vault. **Seen in:** [openHAB Hue binding](https://www.openhab.org/addons/bindings/hue/doc/readme_v2.html) (key created after pressing the bridge button, certificate check against the Signify authority or accept self-signed, server-sent events), [Hue developer news](https://developers.meethue.com/) (since August 2025 firmware accepts TLS only). The official API reference was not readable; the `/clip/v2` path and the `hue-application-key` header are **unverified**. **Not found:** `huebridge`, `hue bridge`, `philips`. **Effort:** M.

### Features across sources

**23. Sensor and event alerts.** Partly present: jobs and toasts exist. A job that watches chosen entities or topics (leak, smoke, door, temperature limit) and posts a notification. **Fits:** a job like `SwissWarningAlarmJob`, which remembers what already stood at start and notifies only on new events, with `INotificationService`. **Seen in:** the event subscriptions of items 3, 10 and 13. **Not found:** `sensor` (the only hits are about camera raw files). **Effort:** S after item 3 or 13. State in the text that alerts work only while iTerminal runs; it is not an alarm system.

**24. Home dashboard and menu bar value.** Partly present: `MetricTile`, `Sparkline` and menu bar indicators exist. Chosen readings as tiles, and one of them in the menu bar. **Fits:** a widget dialog, and a `XamlIndicator` added in `iTerminal.Presentation.Widgets.Xaml/Application/WidgetIndicators.cs`. **Seen in:** [hastty](https://github.com/jmleclercq/hastty). **Not found:** `thermostat`, `smart home`. **Effort:** M.

**25. AI assistant access to the home through the hub's MCP server.** Partly present: the AI bar connects to MCP servers over Streamable HTTP with a bearer token (`McpConnector`), which fits the documented setup of openHAB and Domoticz; neither was tried (ioBroker's adapter documents its own sign-in and OAuth). Missing: browser (OAuth) sign-in, which is the only method the Home Assistant page describes, and a trial against one hub. Home Assistant's [server source](https://github.com/home-assistant/core/blob/2026.12.4/homeassistant/components/mcp_server/http.py) uses its ordinary authenticated views, so a long-lived token is probably accepted (**unverified**). The app refuses to send a token over plain http to another machine, so a hub on `http://` needs TLS. **Fits:** `iTerminal.Infrastructure/AI/McpConnector.cs` and the AI manager. **Seen in:** [Home Assistant](https://www.home-assistant.io/integrations/mcp_server/) (`/api/mcp`, OAuth 2.0 with PKCE, a read-only option that is off by default), [openHAB](https://www.openhab.org/addons/integrations/mcp/) (`/mcp`, token or OAuth), [Domoticz](https://github.com/domoticz/domoticz/blob/master/docs/mcp.wiki) (`/mcp`, on by default, token rights Viewer, User or Admin; no credentials needed from the local networks it lists), [ioBroker](https://github.com/ioBroker/ioBroker.mcp). **Not found:** `oauth` in the AI folders. **Safety:** see item 27; recommend a read-only or viewer token. States sent to a remote model leave the home; show that. **Effort:** M for OAuth.

**26. Finding hubs and devices on the local network.** Missing: discovery probes TCP ports for SSH and SMB only. Offer found hubs and devices when a connection is created. This depends on the mDNS and SSDP work, items 6 and 33 in `network-features-overview.md`; only the home automation service types are new here. **Fits:** `NetworkDiscoveryService`. **Seen in:** the network overview's sources. The service type names were not checked (**unverified**). **Not found:** `mdns`, `zeroconf`, `bonjour`. **Effort:** S after those items. Run only when the user asks. Waking a sleeping server is item 5 of the network overview.

### Safety of what is already there

**27. Ask on every call that changes a device.** Partly present: an MCP tool asks the first time it runs, and the yes then covers every later call of that tool, with any arguments, until iTerminal closes (`AiExtensions.ApproveAsync`; the dialog says so). Agents use the allowed tools too. With a hub connected, one yes to a tool such as openHAB's `set_item` for a lamp also covers a lock or garage door. Missing: a setting per server or tool that asks on every call and is the choice offered for home control, and use of the read-only and destructive hints a server may send. Until then a user can turn single tools off. **Fits:** `iTerminal.Infrastructure/AI/AiExtensions.cs` and the tool list of the AI manager. **Seen in:** the source file, and the tool list of the [openHAB MCP add-on](https://www.openhab.org/addons/integrations/mcp/) (`set_item`, `manage_rule`, optional `call_api` and `execute_script`). **Not found:** `ReadOnlyHint`, `DestructiveHint`, `annotations` in the AI folders. **Safety:** locks, alarms, heating, garage doors and mains power. **Effort:** S.

## Suggested order

Ranked by value to a file manager and terminal against cost.

1. Item 27: ask on every device-changing call. It is small, and the path to a device exists today.
2. Item 1: the Home Assistant drive, read-only. It carries most later items.
3. Item 8 with item 7: a configuration check and error log fit the editor and SSH and SMB work the app already does.
4. Item 13: the MQTT browser, the widest reach without any hub.
5. Item 25: OAuth sign-in for hub MCP servers, which the existing client almost reaches.
6. Item 4 (history) and item 6 (snapshots): both reuse existing charts and viewers.
7. Item 3 (live updates), then item 2 (actions) once the confirmation design is settled.
8. Items 14 and 15: publish and the Zigbee2MQTT view.
9. Item 9 (backups), item 11 (Node-RED flows).
10. Items 23 and 24: alerts and dashboard.
11. Item 5 (energy).
12. Items 19 to 22: direct device backends, one at a time and on request.
13. Items 10, 12, 26, 18, 17 and 16.

## Candidates skipped

| Candidate | Reason |
| --- | --- |
| Apple Home and HomeKit | HomeKit is not available to native AppKit processes; Apple's answer is Mac Catalyst only ([forum, Apple DTS](https://developer.apple.com/forums/thread/769228)) |
| Google Home APIs | The APIs are for Android and iOS ([overview](https://developers.home.google.com/apis)) |
| Amazon Alexa | The Smart Home Skill API is a cloud add-on model for device makers, not a controller API for a desktop app ([overview](https://developer.amazon.com/en-US/docs/alexa/smarthome/understand-the-smart-home-skill-api.html)) |
| SmartThings | Cloud service; personal access tokens last 24 hours, and a lasting integration needs an OAuth service integration ([authorization](https://developer.smartthings.com/docs/getting-started/authorization-and-permissions)) |
| KNX direct | The .NET SDK (`Knx.Falcon.Sdk`) is not under an open source licence (search snippet, unverified); reachable through a hub |
| Zigbee, Z-Wave and Thread radios directly | Need radio hardware and a network stack; Zigbee2MQTT, Z-Wave JS UI and border routers already do this |
| python-matter-server | Archived on 2026-06-23; replaced by matterjs-server ([repository](https://github.com/matter-js/python-matter-server)) |
| Matter commissioning, device pairing and firmware flashing | Changes the device network; belongs in the vendor or hub app |
| Video streaming from cameras (RTSP, ONVIF) | Not a file manager task; a still image is item 6 |
