<#
.SYNOPSIS
    Writes the Windows Sandbox configuration for update tests.

.DESCRIPTION
    Creates a .wsb file that maps these host folders into the sandbox, with paths derived from this repository:
      - releases\testfeed        read-only   -> C:\TestFeed   (the local update feed)
      - releases\setup-1.0.0     read-only   -> C:\Setup100   (the 1.0.0 installer)
      - releases\sandbox-logs    read-write  -> C:\Logs       (copy the app logs here to keep them)
    VGpu stays disabled: with it enabled, the sandbox crashed when the update dialog started its changelog WebView2.

.PARAMETER SetupFolder
    Folder that holds the 1.0.0 installer. Default: releases\setup-1.0.0.

.PARAMETER Output
    Where to write the .wsb file. Default: releases\ViscaCamLink-test.wsb.

.EXAMPLE
    .\Tools\TestFeed\New-TestSandbox.ps1
    Then double-click releases\ViscaCamLink-test.wsb.
#>

param(
    [string]$SetupFolder,
    [string]$Output
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$releasesDir = Join-Path $repoRoot "releases"

if (-not $SetupFolder) {
    $SetupFolder = Join-Path $releasesDir "setup-1.0.0"
}

if (-not $Output) {
    $Output = Join-Path $releasesDir "ViscaCamLink-test.wsb"
}

$feedFolder = [System.IO.Path]::GetFullPath((Join-Path $releasesDir "testfeed"))
$setupFolderFull = [System.IO.Path]::GetFullPath($SetupFolder)
$logsFolder = [System.IO.Path]::GetFullPath((Join-Path $releasesDir "sandbox-logs"))
$outputFull = [System.IO.Path]::GetFullPath($Output)

if (-not (Test-Path -LiteralPath $feedFolder -PathType Container)) {
    Write-Error "The test feed folder does not exist yet. Run Build-Velopack.ps1 with -TestFeedUrl first."
    exit 1
}

if (-not (Test-Path -LiteralPath (Join-Path $setupFolderFull "ViscaCamLink.App-win-Setup.exe") -PathType Leaf)) {
    Write-Warning "No installer found in $setupFolderFull. Copy the 1.0.0 installer there before starting the sandbox."
}

New-Item -ItemType Directory -Path $logsFolder -Force | Out-Null

$configuration = @"
<Configuration>
  <VGpu>Disable</VGpu>
  <Networking>Default</Networking>
  <MappedFolders>
    <MappedFolder>
      <HostFolder>$feedFolder</HostFolder>
      <SandboxFolder>C:\TestFeed</SandboxFolder>
      <ReadOnly>true</ReadOnly>
    </MappedFolder>
    <MappedFolder>
      <HostFolder>$setupFolderFull</HostFolder>
      <SandboxFolder>C:\Setup100</SandboxFolder>
      <ReadOnly>true</ReadOnly>
    </MappedFolder>
    <MappedFolder>
      <HostFolder>$logsFolder</HostFolder>
      <SandboxFolder>C:\Logs</SandboxFolder>
      <ReadOnly>false</ReadOnly>
    </MappedFolder>
  </MappedFolders>
</Configuration>
"@

Set-Content -LiteralPath $outputFull -Value $configuration -Encoding utf8
Write-Host "Wrote $outputFull" -ForegroundColor Green
