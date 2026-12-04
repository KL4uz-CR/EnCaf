# EnCaf 0.5.1

A little boost for your PC. An original Windows 11 utility inspired conceptually by Caffeine, PowerToys Awake and Caffeine Pro. The About window includes the KLZ Works logo from the local BinSmith project.

## Features

- Power diagnostics from the panel or tray show whether the Windows API accepted the request, which requests were recorded, and whether battery pause is active.
- System tray with original cup icons: teal active, gray inactive, amber paused/error.
- Left click opens the control panel; right click offers quick commands. Closing the panel hides it for quick reopening.
- Brushed-metal panel and tray menu, with a localized About window accessible from either one.
- Choose 12-hour or 24-hour time in Settings. The until-time control has one-hour and ten-minute adjustment buttons, plus an AM/PM button in 12-hour mode.
- Timed sessions (15, 30, 60, 120, 240 minutes), indefinitely or until a selected time.
- Open Settings from the panel or tray menu to configure display-on, battery pause, expiration notifications, and launch at sign-in.
- Choose English, Spanish, or Brazilian Portuguese in Settings. The interface switches when you save.
- Choose light mode, dark mode, or the Windows theme. The theme changes when you save.
- Preferences stored under %LOCALAPPDATA%\EnCaf.
- Manual launches start in Decaf. With Start with Windows enabled, choose whether sign-in starts in Decaf or activates EnCaf indefinitely.

## Build on Windows 11

Install the .NET 10 SDK. Run these commands from the project root:

```powershell
dotnet run --project tests/EnCaf.Tests -c Release
dotnet run --project src/EnCaf
dotnet publish src/EnCaf -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

The executable will be publish/EnCaf.exe. A self-contained .NET build bundles the runtime and is larger than a native C executable. It is unsigned. The workflow retains an unsigned CI artifact for ordinary builds. A manually requested signed build produces a separate signed artifact.

## Signed build in GitHub Actions

1. Set up Azure Artifact Signing, complete public identity validation in Azure, and create a **Public Trust** certificate profile. Grant **Artifact Signing Certificate Profile Signer** to the Microsoft Entra identity on that profile.
2. Protect `main` with required pull request reviews and restrict bypasses and direct pushes. Create the GitHub environment **release-signing**, restrict deployments to `main`, and require a reviewer other than the person who started the run where the GitHub plan supports it. Configure the Entra federated identity for that environment. Add the environment secrets `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, and `AZURE_SUBSCRIPTION_ID`. OIDC exchanges a short-lived token, so an Azure client password or PFX is unnecessary.
3. Set the environment variables `ARTIFACT_SIGNING_ENDPOINT`, `ARTIFACT_SIGNING_ACCOUNT`, and `ARTIFACT_SIGNING_PROFILE` to the Azure endpoint, account, and profile names.
4. Run **Windows build** from `main` with `sign_release` enabled. The job signs the final executable with SHA-256 and an RFC 3161 timestamp, verifies it with SignTool, and checks Authenticode signatures on the native DLLs listed by the SDK immediately before bundling. The signed artifact is uploaded only after these checks pass.

[Artifact Signing setup](https://learn.microsoft.com/en-us/azure/artifact-signing/quickstart) · [GitHub OIDC setup](https://learn.microsoft.com/en-us/azure/developer/github/connect-from-azure-openid-connect)
## Design and boundaries

EnCaf uses Microsoft's SetThreadExecutionState API on the UI thread. It temporarily requests system/display availability and clears its request on stop/exit. Windows still controls explicit sleep, security lock, screen saver and organizational policies. No synthetic input, presence spoofing, background service, network requests or administrator rights. Autostart is opt-in for the current user, and its default mode is Decaf. Active autostart respects the battery pause and display preferences. If the saved absolute local executable path goes missing, opening EnCaf from its new location repairs the existing entry. The original single-instance mutex name coordinates with earlier releases.

Battery pause does not extend the session deadline. The clock uses UTC deadlines internally; the until-time picker selects the next local occurrence. Settings persist, active sessions do not.

## Validation checklist

- Run the automated session, power request, startup path, and tray checks on Windows.
- Activate/deactivate, change time, let short session expire, exit.
- Check display-on behavior, unplug/reconnect charger, system theme, DPI/multi-monitor and sign-in startup.
- Verify Windows lock and explicit sleep still work.
- In an elevated terminal, run `powercfg /requests` before activation, while EnCaf is active (check the display option separately), and after exiting. Compare the SYSTEM and DISPLAY requests from EnCaf across those states.

## Status

License selection is pending. The project uses original EnCaf code.
