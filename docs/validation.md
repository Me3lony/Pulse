# Alpha validation record

- Built and published self-contained win-x64 on Debian with .NET SDK 10.0.405, Release configuration. Zero build errors or warnings.
- 23 deterministic core checks passed. See Tests/Program.cs for assertions. No physical device fixtures were used.
- NSIS 3.11 produced an unsigned per-user setup executable. ZIP integrity and SHA-256 checks passed. Extracted the NSIS payload independently with 7-Zip and compared all 276 application files with the portable archive and publish directory.
- Reviewed the rendered SVG designs. They are illustrative mockups.
- [Windows CI](https://github.com/Me3lony/Pulse/actions/runs/49165825856) passed the Release build, core checks and WPF startup with [six demo renders](../assets/windows).
- Pending Windows checks include DPI and backdrop behavior, setup and uninstall, HID access, Bluetooth OS properties, controllers, charge alerts, reconnection and idle measurements. Cross-compilation does not verify these behaviors.
