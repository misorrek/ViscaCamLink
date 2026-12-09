# Update testing with a local feed (1.0.0 and later)

Test installs, updates, cancel and retry behavior without publishing anything. Test builds read updates from a local feed instead of GitHub. Nothing here touches GitHub, and nothing is uploaded.

## Safety rules

- `-TestFeedUrl` is for test builds only. Release builds never pass it, so `TEST_FEED` is never defined for them.
- Before a release, confirm the release DLL does not contain the test feed marker. Run from the repo root after `dotnet build -c Release`: `Select-String -Path ViscaCamLink\bin\Release\net11.0-windows\ViscaCamLink.dll -Pattern TestFeedUrl` must find nothing.
- Never upload `releases\testfeed`. Upload only `releases\velopack`.
- Never create a `FreakyTorial/ViscaCamLink` repository. The 0.3.0 update URLs depend on GitHub's redirect to `misorrek/ViscaCamLink` (see `Docs/VELOPACK.md`).

## One-time setup

1. Install the matching CLI: `dotnet tool update -g vpk --version 1.2.161`. The app uses the 1.2.161 library, and vpk 1.2.0 prints a version warning.
2. Make sure Python 3 is available for `Tools\TestFeed\serve-feed.py`.
3. Find the host's LAN IPv4 address with `ipconfig`. Use it in place of `<host-ip>` below. The sandbox cannot reach the host through `localhost`.
4. Open the port for the test, from an elevated PowerShell: `.\Tools\TestFeed\feed-firewall.ps1 -Action Add -Port 8080`. The rule applies to the Public profile, LocalSubnet only. Remove it when you finish (`-Action Remove`).

## Build a test pair

Build the older version first, so vpk can create a delta package for the newer one:

```powershell
.\Build-Velopack.ps1 -Version 1.0.0 -SkipTests -TestFeedUrl http://<host-ip>:8080/
.\Build-Velopack.ps1 -Version 1.0.1 -SkipTests -TestFeedUrl http://<host-ip>:8080/
```

- `-SkipTests` is needed until the test project compiles again (`OptionsViewModelTests` uses the removed `AreHintsReset`).
- The 1.0.1 build should print `Delta processed`.
- vpk refuses to pack a version that already exists in `releases\testfeed`. To repeat a test, delete the generated files there (`*.nupkg`, `*.exe`, `*.zip`, `RELEASES`, `*.json`) and build 1.0.0 and 1.0.1 again.
- vpk sometimes fails with "being used by another process" while it moves its output. Wait a moment and run the same command again.
- Copy the 1.0.0 installer to `releases\setup-1.0.0\` for the sandbox. Check the hash against the previous copy first, so you never copy the 1.0.1 installer there by mistake.

## Serve the feed

```powershell
python .\Tools\TestFeed\serve-feed.py --port 8080
```

- Add `--kbps 200` to slow downloads. This makes Cancel and "quit before apply" easier to hit.
- Check from the host: `curl http://<host-ip>:8080/RELEASES` returns 200.
- Stop the server with Ctrl+C. Stopping it is also how to simulate an unreachable feed (U5).

## Sandbox

Create the sandbox from a `.wsb` file, with these settings:

```xml
<Configuration>
  <VGpu>Disable</VGpu>
  <Networking>Default</Networking>
  <MappedFolders>
    <MappedFolder>
      <HostFolder>C:\path\to\repo\releases\testfeed</HostFolder>
      <SandboxFolder>C:\TestFeed</SandboxFolder>
      <ReadOnly>true</ReadOnly>
    </MappedFolder>
    <MappedFolder>
      <HostFolder>C:\path\to\repo\releases\setup-1.0.0</HostFolder>
      <SandboxFolder>C:\Setup100</SandboxFolder>
      <ReadOnly>true</ReadOnly>
    </MappedFolder>
  </MappedFolders>
</Configuration>
```

- `VGpu` must be `Disable`. With it enabled, the sandbox crashed (0x80370106) when the update dialog started its changelog WebView2.
- Use a fresh sandbox for each test run. The app's logs are under `%LocalAppData%\ViscaCamLink.App\logs` inside the sandbox.

## Test matrix (1.0.0 to 1.0.1)

| ID | Scenario | Steps | Expected |
|---|---|---|---|
| U1 | Fresh install | Run `C:\Setup100\ViscaCamLink.App-win-Setup.exe` | App starts; settings are created under `%AppData%\ViscaCamLink` |
| U2 | Update offered | Click the update info icon | Dialog shows `v1.0.1`; layout has a bordered content area with buttons below |
| U3 | Update applied | Click Update and wait | Log: `Downloading update 1.0.1`, `Applying update 1.0.1`, then `1.0.1.0 starting`; settings kept |
| U4 | Cancel during download | Click Update, then Cancel while the bar is still filling | Dialog closes; app keeps running; log: `Download of update 1.0.1 cancelled`, no `Applying update` |
| U5 | Feed unreachable | Stop `serve-feed.py`, then click Update | Error panel with the localized message; Retry visible. Start the feed again and Retry succeeds |
| U6 | Quit before apply | Let the download finish, then close the app before the updater starts | On the next start the update is applied. Log: `Downloaded update 1.0.1 is pending and will be applied on the next start` |
| U7 | Changelog link | Click the release link in the update dialog | **404 is expected** in a local feed, because there is no GitHub release for `v1.0.1` |
| U8 | Uninstall | Remove the app through Windows Settings, Apps | Files and shortcuts removed |

Record the result and the log file name for each row.

The log file prints no event IDs. Search it by message text instead, as in the table above.

## Adding a release pair

Repeat the matrix for each new version: build the previous version and the new one, serve the feed, and install the previous version in a fresh sandbox. Keep the older packages in `releases\testfeed` so vpk can create the delta. Use a new version number for every test run that needs a new package.

## Known gaps

- **Changelog link (U7):** 404 is expected in a local feed.
- **GitHub behavior is not tested here:** draft visibility, `releases/latest/download` redirects and pre-release filtering. These need a throwaway GitHub repository.
- **Packing locks:** a transient "being used by another process" error can happen while vpk moves its output. Retry the build.
- **Unit tests:** the test project does not compile until `AreHintsReset` is removed. Use `-SkipTests` until then.
- **Settings:** a sandbox starts clean, but a real install on the host shares `%AppData%\ViscaCamLink`. Do not test updates on a machine where you use the app.
