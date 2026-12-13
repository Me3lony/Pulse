# Compatibility / Совместимость

A model, transport and firmware revision form one test case. Results from other projects do not count as PULSE verification. No physical tests have been completed.

| Status | Meaning |
| --- | --- |
| Verified | Reproduced on physical hardware / проверено на устройстве |
| Experimental | Implemented, awaiting a hardware test / требуется проверка |
| Planned | Research candidate / в планах |
| Unsupported | No usable read path in this build / данные недоступны |

| Transport or model group | Status | What PULSE can read |
| --- | --- | --- |
| BLE mice, keyboards, headsets and other paired peripherals | Experimental | First readable Battery Service 180F, level 2A19 and optional status 2BED |
| Bluetooth Classic or BLE through Windows | Experimental | Device battery property, where the OS exposes it |
| USB HID, including receivers and docks | Experimental | Single absolute Feature values on 06:20 or 85:64, or a battery property exposed by the driver |
| Game controllers with Windows battery reports | Experimental | Remaining vs full capacity and charging state, when reported |
| Receiver with only a USB identity, proprietary reports or voltage | Unsupported | VID/PID alone gives no percentage |
| Individual left/right buds, case and dock slots | Planned | Multiple battery services need stable slot IDs |
| Xbox wireless controllers and Sony DualSense | Planned | Validate Windows capacity path per transport, no model decoder yet |
| Logitech / Logitech G Unifying, Bolt, Lightspeed | Planned | Investigate documented read-only HID++ battery queries and slot identity |
| Redragon M916-ULT, ARDOR GAMING, A4Tech / Bloody, Rapoo | Planned | Obtain exact receiver IDs, revisions and public report definitions |
| Razer, SteelSeries, HyperX, Corsair, ASUS ROG / TUF, MSI | Planned | Identify headset and mouse variants with safe telemetry |
| Keychron, Royal Kludge, Ajazz, Attack Shark, VXE, VGN, Darmoshark, Delux, Lamzu, Pulsar, Glorious | Planned | Compare BLE and receiver modes separately |
| JBL, Sony audio, Sennheiser, Microsoft accessories | Planned | Validate OS properties and standard BLE services on named models |

Planned rows describe model-specific work only. A matching standard service can still work today. Connection labels indicate the API source when transport cannot be inferred. HID does not prove a 2.4 GHz link. Windows can return cached properties. Shared or missing container IDs can merge or duplicate devices.

Для всех брендов выше требуется проверка конкретной модели и способа подключения. Стандартные источники могут работать уже сейчас. Название HID само по себе не подтверждает радиосвязь на частоте 2,4 ГГц.
