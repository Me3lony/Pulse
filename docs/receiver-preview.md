# PULSE 0.1.1-preview.1 · receiver diagnostics

This is a test build for duplicate HID rows and ambiguous Windows errors. No custom vendor commands or new model-specific battery decoders are enabled. Build with `dotnet publish App -c Release -p:ReceiverPreview=true -o out/receiver`. This flag isolates the local settings in receiver-preview.json and omits the startup toggle.

## Проверка на Windows x64

1. Закройте предыдущую копию через трей. Распакуйте весь ZIP в новую папку и запустите PULSE.exe обычным пользователем. Устанавливать приложение и менять разрешения не требуется.
2. Убедитесь, что устройства включены. В настройках откройте «Диагностика» и нажмите «Обновить список». Разверните список интерфейсов под нужным устройством. Несколько интерфейсов в одной группе допустимы.
3. Нажмите «Сохранить обезличенный JSON». Проверьте pulse-report.json перед отправкой. В отчёте есть числовые VID/PID, параметры HID (страница, назначение, длины отчётов), коды ошибок, статус и источник. Имена, пути, адреса, данные ввода и серийные номера не экспортируются. Не отправляйте файлы настроек.
4. Укажите вручную для каждой модели режим подключения и виден ли процент в Windows или фирменной программе. При наличии Bluetooth можно проверить его отдельно от USB-приёмника. Если непонятно, какая запись относится к какому приёмнику, сравните отчёты до и после отключения одного приёмника.

PULSE groups matching Windows device containers or a confirmed common parent USB instance. Identical hardware IDs alone cannot prove two interfaces belong together. Unresolved interfaces remain separate. Keyboard and mouse collections may be reserved by Windows. One unavailable collection does not imply the device has no other readable data source.

## Reference reports, not a PULSE verification

- [Fury Plus](https://github.com/krisgfx9/Wireless-Device-Battery-Monitor/issues/3467) lists 248A:FF43 with multiple collections. Do not apply a Fury V2 decoder.
- [Edge Wireless](https://github.com/ferloom/Wireless-Device-Battery-Monitor/issues/244) concerns a different colour variant. Confirm the local hardware ID before drawing conclusions about the 2025 edition.
- [AULA F75](https://github.com/krisgfx9/Wireless-Device-Battery-Monitor/issues/1623) lists 3554:FA09. A public report for one receiver revision is not sufficient to select a decoder.
