# Contributing to PULSE

For compatibility reports use the device template, review the anonymous diagnostics and describe one model and one connection mode per result. Please avoid raw captures, USB paths and screenshots of personal device names. For a new adapter, read the [guide](docs/adapters.md).

## Build from a clean checkout

Use the .NET 10 SDK. Windows x64 is required to run WPF. The core tests also run on Linux. For packaging, install NSIS 3 and Python 3.10+ on the build machine only.

```powershell
dotnet build -c Release
dotnet run --project Tests -c Release --no-build
dotnet publish App -c Release --no-restore -o out/app -p:DebugType=None
python package.py "${env:ProgramFiles(x86)}\NSIS\makensis.exe"
```

On Linux use `python3 package.py /usr/bin/makensis` after the same dotnet commands. Use an empty out directory for each package. Run the normal app with `out\app\PULSE.exe`. To test the views on Windows, quit the normal app first and run the following in a writable folder.

```powershell
$p = Start-Process out/app/PULSE.exe -ArgumentList '--smoke' -PassThru -Wait
if ($p.ExitCode -ne 0) { throw 'WPF test failed' }
```

This isolated mode renders all six layouts to ui-tests using synthetic examples. It does not access personal settings or hardware. Check both themes, tray behavior, multi-monitor positioning and notification suppression manually. For idle measurements, start the normal app, wait for the first scan, then run `./scripts/Measure-Idle.ps1`. Record OS, CPU, display mode, connected devices and whether any were charging.

## Pull requests and releases

Keep changes focused. Include tests and update both READMEs when changing visible behavior. Document sources and license checks. Do not copy upstream code without compatibility review.

The Windows workflow builds pull requests and main, checks the core and WPF, and uploads test renders separately from the distributable assets. Push a version tag such as v0.1.0-alpha to run the same checks and publish after success. Hyphenated versions are prereleases. Only the release job receives write access. Update the assembly and installer versions together before tagging future versions.
