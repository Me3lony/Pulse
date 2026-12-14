# Architecture

```mermaid
flowchart LR
  A[Windows properties] --> R[Reading]
  B[Bluetooth GATT] --> R
  C[HID feature reader] --> R
  D[Game controller] --> R
  R --> V[Dashboard and Device]
  V --> W[WPF tiles and settings]
  V --> T[Tray alerts]
  V --> L[Local state]
  V --> E[Allowlisted JSON]
```

**Core** targets .NET 10 without Windows references. A Reading is a snapshot with nullable charge, explicit failure status and a hashed key. Dashboard groups matching keys and gives direct GATT data priority over cached properties. Device retains history, evaluates thresholds and estimates hours from the latest discharge interval. Four observations, 30 minutes and a fall of at least three percentage points are required. A gap over 15 minutes, a level increase or a change in charging state starts a new interval. This is a linear projection, sensitive to changing load.

**App** hosts the WPF window, tray icon, settings and adapters. The view uses snapshot binding to Layout and custom vector drawing in Tile. The dashboard owns presentation state. Window event handlers coordinate platform operations, preferences and refreshes. The interface is MVVM-inspired, with view logic still in code-behind. The tray uses Windows Forms NotifyIcon. Optional startup writes only the current user's Run key.

Each scan starts every two minutes after launch, or on demand. Overlapping refreshes are skipped. The HID reader runs on a worker. A 15-second adapter wait limit allows other results through. It does not cancel a blocked OS call. A pending adapter task is reused until completion. Missing rows become disconnected, including during adapter failures. Automatic recovery means rediscovery after Windows reconnects, without forcing a pairing or waking disconnected devices intentionally.

**Storage** uses replace-on-save JSON under LocalAppData. Keys are SHA-256 digests of local IDs, not anonymized public identifiers. Names and history stay local. The report serializer explicitly projects source, reason, numeric hardware IDs, HID usage and report lengths, and Windows error codes. No raw device path, identifier, sample, free text, timestamp or exception is exported.

**Presentation** uses WPF device-independent pixels, PerMonitorV2, a display-change recovery check, an optional bottom window layer and Windows 11 22H2 system transient backdrop. Windows can disable visual effects. Older systems use a translucent rounded surface. The desktop layer can be hidden by Show desktop.

## Design research and licenses

Independent implementation. Read the upstream documentation to compare scope. No upstream driver source, artwork or protocol tables were copied.

| Reference | License reported by GitHub at review | Design implication |
| --- | --- | --- |
| [BatteryHub fork](https://github.com/ekmope/BatteryHub) | GPL-3.0 | Separate preference persistence from sample collection |
| [Wireless-Device-Battery-Monitor](https://github.com/krisgfx9/Wireless-Device-Battery-Monitor) | GPL-3.0 | Track model, firmware and transport separately |
| [HeadsetControl](https://github.com/Sapd/HeadsetControl) | GPL-3.0 | Keep control operations out of telemetry adapters |
| [MouseBatteryIndicator](https://github.com/yassine-akkari/MouseBatteryIndicator) | No SPDX license detected | Vendor requests need precise collection and report matching |
| [Solaar](https://github.com/pwr-Solaar/Solaar) | GPL-2.0 | Model receiver slots independently of the USB product |
| [Zephyr BAS](https://github.com/zephyrproject-rtos/zephyr/tree/main/subsys/bluetooth/services/bas) | Apache-2.0 project | Cross-check Bluetooth field definitions |

Primary references include the [Bluetooth SIG Battery Service 1.1](https://www.bluetooth.com/wp-content/uploads/Files/Specification/HTML/BAS_v1.1/out/en/index-en.html), [USB HID usage tables](https://www.usb.org/hid), [Microsoft HID reports](https://learn.microsoft.com/windows-hardware/drivers/hid/obtaining-hid-reports) and [Windows Bluetooth GATT](https://learn.microsoft.com/windows/uwp/devices-sensors/gatt-client). The Windows battery property key is best-effort and may be absent. See [runtime notices](../NOTICE.md).
