<#
.SYNOPSIS
    Builds and packages ViscaCamLink using Velopack (vpk).

.DESCRIPTION
    Optionally runs the tests, downloads the previous release from GitHub (so vpk can create delta
    packages), publishes the app as a self-contained win-x64 build and packages it with vpk pack.
    vpk produces in ./releases/velopack/:
      - ViscaCamLink.App-win-Setup.exe      (installer)
      - ViscaCamLink.App-win-Portable.zip   (self-updating Velopack portable zip)
      - the full .nupkg, a delta .nupkg (from 1.0.1 onward) and the releases feed files
    Nothing is uploaded; the upload command is printed at the end.

    With -TestFeedUrl the build is a local test build: no GitHub download, the app is compiled to read
    its updates from that URL, and the output goes to ./releases/testfeed/ (never uploaded).
    See Docs/UpdateTesting.md.

.PARAMETER Version
    The semantic version for this release (e.g., "1.0.0").

.PARAMETER Channel
    The release channel (default: "win").

.PARAMETER ReleaseNotes
    Path to the English markdown file passed to vpk pack --releaseNotes (used as the GitHub release body).
    Keep the corresponding German file at Docs\RELEASE-NOTES-<version>-de.md and link to it from
    the English notes using its GitHub URL at the release tag. The update dialog uses these tagged files.

.PARAMETER SkipTests
    Skip running the unit tests before publishing.

.PARAMETER TestFeedUrl
    Test builds only. Base URL of a local update feed, e.g. http://192.168.0.10:8080/ (use the host's LAN
    IP when testing in Windows Sandbox or a VM). Serve the releases\testfeed folder at that URL.

.EXAMPLE
    .\Build-Velopack.ps1 -Version "1.0.0" -ReleaseNotes .\Docs\RELEASE-NOTES-1.0.0.md

.EXAMPLE
    .\Build-Velopack.ps1 -Version "1.0.0" -TestFeedUrl http://192.168.0.10:8080/
#>

param(
    [Parameter(Mandatory = $true)]
    [string]$Version,
    [string]$Channel = "win",
    [string]$ReleaseNotes,
    [switch]$SkipTests,
    [string]$TestFeedUrl
)

$ErrorActionPreference = "Stop"

$repoUrl      = "https://github.com/misorrek/ViscaCamLink"
$projectDir   = "$PSScriptRoot\ViscaCamLink"
$testProject  = "$PSScriptRoot\ViscaCamLink.Tests\ViscaCamLink.Tests.csproj"
$publishDir   = "$PSScriptRoot\publish"
$isTestFeed   = [bool]$TestFeedUrl
$releasesDir  = if ($isTestFeed) { "$PSScriptRoot\releases\testfeed" } else { "$PSScriptRoot\releases\velopack" }

if ($ReleaseNotes -and -not (Test-Path $ReleaseNotes)) {
    Write-Error "Release notes file not found: $ReleaseNotes"
    exit 1
}

$testFeedPublishArguments = @()
if ($isTestFeed) {
    if ($TestFeedUrl -notmatch '^http://[^/\s]+/$') {
        $TestFeedUrl = $TestFeedUrl.TrimEnd('/') + '/'
    }
    if ($TestFeedUrl -notmatch '^http://[^/\s]+/$') {
        Write-Error "TestFeedUrl must look like http://<host>:<port>/ (got '$TestFeedUrl')."
        exit 1
    }
    $testFeedPublishArguments = @("-p:TestFeedUrl=$TestFeedUrl")
}

Write-Host "=== ViscaCamLink Velopack Build ===" -ForegroundColor Cyan
Write-Host "Version: $Version"
Write-Host "Channel: $Channel"
if ($isTestFeed) {
    Write-Host "TEST BUILD - update feed: $TestFeedUrl (output: $releasesDir, do not upload)" -ForegroundColor Magenta
}
Write-Host ""

# Step 1: Tests
if ($SkipTests) {
    Write-Host "[1/5] Tests skipped." -ForegroundColor DarkGray
} else {
    Write-Host "[1/5] Running tests..." -ForegroundColor Yellow
    dotnet test $testProject -c Release

    if ($LASTEXITCODE -ne 0) {
        Write-Error "dotnet test failed with exit code $LASTEXITCODE"
        exit $LASTEXITCODE
    }
}

Write-Host ""

# Step 2: Previous release for delta packages
if (-not (Test-Path $releasesDir)) {
    New-Item -ItemType Directory -Path $releasesDir -Force | Out-Null
}

if ($isTestFeed) {
    # Test builds never touch GitHub. Delta packages come from the 1.0.0 test build already in releases\testfeed.
    Write-Host "[2/5] Test build: skipping the GitHub download." -ForegroundColor DarkGray
} else {
    Write-Host "[2/5] Downloading the previous release (for delta packages)..." -ForegroundColor Yellow
    vpk download github --repoUrl $repoUrl --channel $Channel --outputDir $releasesDir

    if ($LASTEXITCODE -ne 0) {
        # Expected for the very first release (nothing published yet); vpk pack then creates a full package only.
        Write-Warning "vpk download github failed (exit code $LASTEXITCODE); continuing without delta package."
    }
}

Write-Host ""

# Step 3: Publish
if (Test-Path $publishDir) {
    Remove-Item -Recurse -Force $publishDir
}

Write-Host "[3/5] Publishing ViscaCamLink..." -ForegroundColor Yellow
dotnet publish $projectDir\ViscaCamLink.csproj `
    -c Release `
    --self-contained `
    -r win-x64 `
    "-p:Version=$Version" `
    @testFeedPublishArguments `
    -o $publishDir

if ($LASTEXITCODE -ne 0) {
    Write-Error "dotnet publish failed with exit code $LASTEXITCODE"
    exit $LASTEXITCODE
}

Write-Host ""

# Step 4: Package
Write-Host "[4/5] Packaging with vpk..." -ForegroundColor Yellow
$packArguments = @(
    "pack",
    "--packId", "ViscaCamLink.App",
    "--packTitle", "ViscaCamLink",
    "--packAuthors", "Max Groiser",
    "--packVersion", $Version,
    "--packDir", $publishDir,
    "--runtime", "win-x64",
    "--mainExe", "ViscaCamLink.exe",
    "--icon", "$projectDir\Resources\program.ico",
    "--channel", $Channel,
    "--outputDir", $releasesDir
)

if ($ReleaseNotes) {
    $packArguments += @("--releaseNotes", (Resolve-Path $ReleaseNotes).Path)
}

& vpk @packArguments

if ($LASTEXITCODE -ne 0) {
    Write-Error "vpk pack failed with exit code $LASTEXITCODE"
    exit $LASTEXITCODE
}

Write-Host ""

# Step 5: Summary (upload is manual)
Write-Host "[5/5] Done! Releases are in: $releasesDir" -ForegroundColor Cyan
Write-Host ""
if ($isTestFeed) {
    Write-Host "Serve this folder at $TestFeedUrl (see Docs\UpdateTesting.md). Do not upload test builds." -ForegroundColor Magenta
} else {
    Write-Host "To upload to GitHub Releases, run:" -ForegroundColor DarkGray
    Write-Host "  vpk upload github --repoUrl $repoUrl --token `$env:GITHUB_TOKEN --outputDir $releasesDir --channel $Channel --tag v$Version --releaseName `"ViscaCamLink $Version`" --publish" -ForegroundColor DarkGray
}
