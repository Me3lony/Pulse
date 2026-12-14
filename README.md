[English](README.md) · [Русский](README.ru.md)

![PULSE — Windows peripheral battery widget. UI mockup](assets/banner.svg)

# PULSE

Keep an eye on a mouse, keyboard, headset or controller without opening several vendor utilities. PULSE is a small, native Windows widget that reads available battery telemetry locally. No account, ads, analytics or cloud service.

**[Download 0.1.1 Preview for USB receiver diagnostics](https://github.com/Me3lony/Pulse/releases/download/v0.1.1-preview.1/PULSE-0.1.1-preview.1-win-x64.zip)** · [Testing guide](docs/receiver-preview.md)

For duplicate devices or access errors, quit PULSE from the tray and extract the test ZIP into a new folder. It uses separate preferences. No new model support has been verified.

**0.1.0-alpha · Windows 10 build 19041+ / Windows 11 · x64 · MIT**

[Release downloads](https://github.com/Me3lony/PULSE/releases) · [Compatibility](docs/compatibility.md) · [Build guide](CONTRIBUTING.md)

This is an experimental build. No hardware combination has been verified yet. A receiver or a dock can be visible to Windows without exposing a battery percentage.

## Install

Choose one of the files in [Releases](https://github.com/Me3lony/Pulse/releases/tag/v0.1.0-alpha).

| Download | How to start |
| --- | --- |
| PULSE-Portable-x64.zip | Extract **all** files together, then open PULSE.exe. |
| PULSE-Setup-x64.exe | Quit any running copy. Run the per-user installer, then open PULSE from Start. |

The .NET runtime is bundled. Alpha binaries are unsigned. Compare the output of `Get-FileHash .\PULSE-Setup-x64.exe` with SHA256SUMS.txt before installing. Uninstall through Windows Apps, or delete the extracted folder for the portable version. Both keep local preferences.

## Make it yours

1. Pair devices in Windows or plug in the receiver. Wake the device. PULSE scans at launch and every two minutes. Right-click → **Refresh** to check immediately.
2. Drag the widget to position it. Right-click for layouts, double-click for preferences. A left click on the tray icon hides or restores PULSE. Right-click the tray icon for settings and Quit.
3. Choose Minimal, Compact, Detailed, Rings, Horizontal or Vertical. Detailed shows the API source and status. Hover for details in other layouts.
4. In **Widget**, choose system, light or dark appearance, an accent, scale, opacity and window placement. Desktop sends the window behind other apps. It does not embed it in Explorer. Position lock and sign-in startup are optional.
5. In **Devices**, edit a name, use the arrows to reorder, hide a device or change its alert threshold. Zero disables alerts. Hidden devices stay in diagnostics. Windows notification settings can silence tray alerts.
6. Read the history under each device. An estimate appears after at least four samples, 30 minutes and a three-point drop in one discharge session. It assumes the same usage continues. A bolt requires an explicit charging signal.

## On Windows

Captured from the running WPF interface with demo data. [All six layouts](assets/windows) · [Design mockup](assets/layouts.svg)

<p>
  <img src="assets/windows/demo-Rings.png" width="322" alt="Rings">
  <img src="assets/windows/demo-Detailed.png" width="332" alt="Detailed">
</p>

## Compatibility

| Status | Coverage |
| --- | --- |
| Verified | None yet |
| Experimental | BLE Battery Service, Windows battery properties including Bluetooth Classic, standard HID Feature fields, Windows game controller capacity reports |
| Planned | Model-specific receiver and dock protocols, separate earbud and case readings |
| Unsupported | Devices exposing no readable battery information or only undocumented controls |

See the [protocol and model matrix](docs/compatibility.md) before requesting a driver.

## FAQ & troubleshooting

**Why is the value a dash?** No usable percentage was returned. Disconnected devices retain history only. Windows can cache a property or round a value. PULSE never turns a coarse status into an invented percentage.

**The receiver appears but my mouse is missing.** Check **Diagnostics** and **Devices**. HID interfaces without telemetry are initially hidden. Try a supported Bluetooth mode. The receiver may need an adapter for its exact hardware revision.

**Why are there duplicates?** Some drivers expose different IDs across modes and APIs. Hide redundant entries. A new USB port or a new pairing can change identity.

**No results?** Confirm Windows pairing, power and Bluetooth permissions. Wake sleeping devices and refresh. Check for access denied, timeouts and adapter errors under Diagnostics. For a report, use **Save anonymous JSON**, review it and add the model and transport manually to a [device request](https://github.com/Me3lony/PULSE/issues/new/choose). Never attach the local state file.

**Where is my data?** Both distributions save preferences, local device names, hashed IDs and up to 1,000 samples per device in `%LOCALAPPDATA%\PULSE\state.json`. Quit and remove that file to reset. Disable startup first if removing a portable copy.

[Architecture](docs/architecture.md) · [Add a device](docs/adapters.md) · [Roadmap](ROADMAP.md) · [Changes](CHANGELOG.md) · [Security](SECURITY.md) · [License](LICENSE)
