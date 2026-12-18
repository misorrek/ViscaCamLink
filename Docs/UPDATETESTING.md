# Update testing with a local feed (1.0.0 and later)

Test installs, updates, cancel and retry behavior without publishing anything. Test builds read updates from a local feed instead of GitHub. Nothing here touches GitHub, and nothing is uploaded.

## Safety rules

- `-TestFeedUrl` is for test builds only. Release builds never pass it, so `TEST_FEED` is never defined for them.
- Release builds check themselves: `Build-Velopack.ps1` and the release workflow run `Tools\TestFeed\Assert-NoTestFeed.ps1`, which fails if the published `ViscaCamLink.dll` contains the test feed marker. To check a build by hand, run `.\Tools\TestFeed\Assert-NoTestFeed.ps1 -Path .\publish\ViscaCamLink.dll`.
- Never upload `releases\testfeed`. Upload only `releases\velopack`.
- Never create a `FreakyTorial/ViscaCamLink` repository. The 0.3.0 update URLs depend on GitHub's redirect to `misorrek/ViscaCamLink` (see `Docs/VELOPACK.md`).

## One-time setup

1. Install the matching CLI: `dotnet tool update -g vpk --version 1.2.161`. The app uses the 1.2.161 library, and vpk 1.2.0 prints a version warning.
2. Make sure Python 3 is available for `Tools\TestFeed\serve-feed.py`.
3. Choose the host address for `<host-ip>` below. The sandbox cannot reach the host through `localhost`. Use the address of `vEthernet (Default Switch)` (`172.30.128.1` on the test machine; check with `ipconfig`). It does not change when you switch Wi-Fi networks. A Wi-Fi address does change, and it is compiled into the test builds, so every network change would otherwise need a rebuild.
4. Open the port for the test, from an elevated PowerShell: `.\Tools\TestFeed\feed-firewall.ps1 -Action Add -Port 8080`. The rule applies to the Public profile, LocalSubnet only. Remove it when you finish (`-Action Remove`).

## Build a test pair

Build the older version first, so vpk can create a delta package for the newer one. Use `-Clean` for the first build, which empties `releases\testfeed`:

```powershell
.\Build-Velopack.ps1 -Version 1.0.0 -Clean -TestFeedUrl http://<host-ip>:8080/
.\Build-Velopack.ps1 -Version 1.0.1 -TestFeedUrl http://<host-ip>:8080/
```

- Each build runs the unit tests first. Add `-SkipTests` only when you need a faster build.
- `-Clean` only works with `-TestFeedUrl`. Use it before a new 1.0.0 test pair; the next version does not need it.
- The 1.0.1 build should print `Building delta 1.0.0 -> 1.0.1` and `Delta processed`.
- Each test build writes `changelog-<version>.html` into the feed. The update dialog's changelog and release-page links open that page.
- If vpk reports "being used by another process" while it moves its output, the build removes that version's partial output and retries (up to three attempts, 15 seconds apart).
- Copy the 1.0.0 installer to `releases\setup-1.0.0\` for the sandbox. Check the hash against the previous copy first, so you never copy the 1.0.1 installer there by mistake.

## Serve the feed

```powershell
python .\Tools\TestFeed\serve-feed.py --port 8080
```

- Add `--kbps 200` to slow downloads. This makes Cancel and "quit before apply" easier to hit.
- Check from the host: `curl http://<host-ip>:8080/RELEASES` returns 200.
- Stop the server with Ctrl+C. Stopping it is also how to simulate an unreachable feed (U5).

## Sandbox

Generate the sandbox configuration. It uses the paths of this repository, so nothing machine-specific is committed:

```powershell
.\Tools\TestFeed\New-TestSandbox.ps1
```

This writes `releases\ViscaCamLink-test.wsb`, with the feed folder and `releases\setup-1.0.0` mapped read-only. Double-click that file to start the sandbox.

- `VGpu` is disabled in the generated file. With it enabled, the sandbox crashed (0x80370106) when the update dialog started its changelog WebView2.
- Use a fresh sandbox for each test run. The app's logs are under `C:\Users\WDAGUtilityAccount\AppData\Local\ViscaCamLink.App\logs` inside the sandbox. Copy them to `C:\Logs` before closing the sandbox; that folder is `releases\sandbox-logs` on the host.

## Test matrix (1.0.0 to 1.0.1)

| ID | Scenario | Steps | Expected |
|---|---|---|---|
| U1 | Fresh install | Run `C:\Setup100\ViscaCamLink.App-win-Setup.exe` | App starts; settings are created under `%AppData%\ViscaCamLink` |
| U2 | Update offered | Click the update info icon | Dialog shows `v1.0.1`; layout has a bordered content area with buttons below |
| U3 | Update applied | Click Update and wait | Log: `[4020] ... Downloading update 1.0.1`, `[4030] ... Applying update 1.0.1`, then `1.0.1.0 starting`; settings kept |
| U4 | Cancel during download | Click Update, then Cancel while the bar is still filling | Dialog closes; app keeps running; log: `[4021] ... Download of update 1.0.1 cancelled`, no `[4030]` line |
| U5 | Feed unreachable | Stop `serve-feed.py`, then click Update | Error panel with the localized message; Retry visible. Start the feed again and Retry succeeds |
| U6 | Quit before apply | Let the download finish, then close the app before the updater starts | On the next start the update is applied. Log: `[4014] ... Downloaded update 1.0.1 is pending` |
| U7 | Changelog link | Click the changelog or release-page link in the update dialog | Opens the local page `changelog-1.0.1.html` titled "ViscaCamLink 1.0.1 (local test)". The GitHub release page is not tested here (see Known gaps) |
| U8 | Uninstall | Remove the app through Windows Settings, Apps | Files and shortcuts removed |

Record the result and the log file name for each row.

Each log line for a logged event carries its event ID after the level, for example `[INF] [4020] ViscaCamLink.Services.VelopackUpdateService: Downloading update 1.0.1`. Search for the ID, such as `[4020]`, or for the message text.

## Adding a release pair

Repeat the matrix for each new version: build the previous version and the new one, serve the feed, and install the previous version in a fresh sandbox. Keep the older packages in `releases\testfeed` so vpk can create the delta. Use a new version number for every test run that needs a new package.

## Known gaps

- **GitHub behavior is not tested here:** the real release page, draft visibility, `releases/latest/download` redirects and pre-release filtering. These need a throwaway GitHub repository. The local changelog page only stands in for the release notes.
- **Packing locks:** the retry for "being used by another process" has not been provoked on purpose. It was added after a real occurrence, and the normal build path is verified.
- **Settings:** a sandbox starts clean, but a real install on the host shares `%AppData%\ViscaCamLink`. Do not test updates on a machine where you use the app.
- **vpk version:** the CLI must match the library. Use `vpk 1.2.161` (see One-time setup).
