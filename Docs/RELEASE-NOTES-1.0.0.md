# ViscaCamLink 1.0.0

[Deutsch](https://github.com/misorrek/ViscaCamLink/blob/v1.0.0/Docs/RELEASE-NOTES-1.0.0-de.md)

ViscaCamLink 1.0.0 is the full release: control multiple cameras, organize named presets, and use a compact view, customizable hotkeys, mouse control.

## Highlights

- **Camera profiles**: save multiple cameras and switch between them from the main window. Manage them in a dedicated dialog that shows the active camera and connection details.
- **Compact view**: enable it in Options to replace the minimized app with a small window for presets, movement, and zoom.
- **Presets**: organize named presets in groups, with up to 255 camera slots. Choose the numpad or standard layout.
- **Custom hotkeys**: set keys for presets, movement, zoom, camera profiles, and preset groups. Choose whether they also work while another app is active.
- **Mouse control**: click and drag on the centre button to pan or tilt; moving farther from the centre moves the camera faster.
- **Themes**: choose light, dark, or follow the Windows app theme.
- **Support**: Options helps you find daily logs, adjust their detail, and check the app version. Include the version and a log file when reporting a problem.

## Improvements

- Your window position and size are remembered and restored when you reopen the app.
- Numpad preset hotkeys work only in ViscaCamLink by default; enable global hotkeys if you want them available in other apps.
- Connection status reports when a camera is unreachable and updates when it reconnects.
- The new self-contained Windows installer needs no separate .NET installation.

## Bug fixes

- Camera movement and zoom stop if the app loses focus or the mouse is released unexpectedly; stop commands are prioritized over queued movement.
- Connection attempts now time out instead of leaving the app waiting for the operating system's longer timeout.
- Reconnects and camera switches handle overlapping attempts without leaving the connection status out of date or crashing the app.
- Preset saves report camera failures instead of showing false success; a failed group addition no longer switches to another group.
- Settings and hotkeys are saved more safely, with backups; invalid or incomplete saved data no longer prevents the app from starting.
- Held hotkeys are released when the app deactivates or its keyboard hook is lost.
- Invalid VISCA replies and command parameters are rejected instead of being mistaken for valid camera responses.
- Repeated app launches no longer open multiple instances.

## Upgrading from 0.3.0

- 1.0.0 uses a new installer (`ViscaCamLink.App-win-Setup.exe`). It installs per user, without administrator rights, to `%LocalAppData%\ViscaCamLink.App\`. Version 0.3.0 offers the update automatically.
- On the first start, your camera IP address and port, panel visibility, speeds and language are imported from 0.3.0 automatically.
- If the old version is still installed, the app offers to uninstall it once (this needs administrator confirmation). You can also remove it later under Windows Settings → Apps. Old portable folders are left alone; delete them yourself.
- Data locations:
  - Settings, presets, and hotkeys: `%AppData%\ViscaCamLink\` (kept on update and uninstall)
  - Logs: `%LocalAppData%\ViscaCamLink.App\logs\` (kept for 14 days)

## Requirements

- Windows 10 or 11, x64
- No .NET installation needed

## Known limitations

- A double-click on a group tab first switches the group, then starts renaming. Group limit: 25 full groups plus a 26th group with 5 presets; many groups wrap into more tab rows.
- Escape cannot be bound as a hotkey. Only presets 0–9 of the active group can have hotkeys.
- The connection check sends a small inquiry every 5 seconds; a brief outage briefly shows a connection error, which then clears by itself.
- Diagonal movement at maximum speed is not exactly 45° (pan and tilt maximum speeds differ, as on real cameras).
- Unhandled errors are logged, but the app closes without a crash dialog.
- Iris and focus control are not part of this release.
