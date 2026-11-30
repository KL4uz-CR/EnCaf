# EnCaf 0.1.0

A little boost for your PC. An original Windows 11 utility inspired conceptually by Caffeine, PowerToys Awake and Caffeine Pro. No third-party source or graphics have been copied.

## Features

- System tray with original cup icons: teal active, gray inactive, amber paused/error.
- Left click opens a compact control panel; right click offers quick commands.
- Timed sessions (15, 30, 60, 120, 240 minutes), indefinitely or until a selected time.
- Optional display-on request, battery pause, expiration notification and launch at sign-in.
- Windows theme at launch; Windows 11 WinForms controls. Not a full WinUI/Mica implementation.
- Preferences stored under %LOCALAPPDATA%\EnCaf.
- Sessions always start inactive after launching the application.

## Build on Windows 11

Install the .NET 10 SDK. Run these commands from the project root:

```powershell
dotnet run --project tests/EnCaf.Tests -c Release
dotnet run --project src/EnCaf
dotnet publish src/EnCaf -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

The executable will be publish/EnCaf.exe. A self-contained .NET build bundles the runtime and is larger than a native C executable. It is unsigned. The included workflow builds on Windows and retains an executable artifact; no automatic release is created.

## Design and boundaries

EnCaf uses Microsoft's SetThreadExecutionState API on the UI thread. It temporarily requests system/display availability and clears its request on stop/exit. Windows still controls explicit sleep, security lock, screen saver and organizational policies. No synthetic input, presence spoofing, background service, network requests or administrator rights. Autostart is opt-in, for the current user, and launches inactive.

Battery pause does not extend the session deadline. The clock uses UTC deadlines internally; the until-time picker selects the next local occurrence. Settings persist, active sessions do not.

## Validation checklist

- Run the included session logic checks; build on Windows.
- Activate/deactivate, change time, let short session expire, exit.
- Check display-on behavior, unplug/reconnect charger, system theme, DPI/multi-monitor and sign-in startup.
- Verify Windows lock and explicit sleep still work.
- Check that the request is cleared after exit using powercfg /requests.

## Status

Initial source implementation. Windows build and GUI behavior must be validated on a Windows machine or through CI. License selection pending; no external project source is included.
