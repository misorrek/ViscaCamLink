<#
.SYNOPSIS
    Fails if a compiled ViscaCamLink.dll contains the test feed marker.

.DESCRIPTION
    Release builds must not contain the TEST_FEED code. The marker is the assembly metadata key "TestFeedUrl".
    The compiler stores strings as UTF-8 in some places and UTF-16 in others, so both encodings are searched.
    Build-Velopack.ps1 runs this for release builds, and release.yml runs it again on the published output.

.PARAMETER Path
    The DLL to check, for example publish\ViscaCamLink.dll.

.EXAMPLE
    .\Tools\TestFeed\Assert-NoTestFeed.ps1 -Path .\publish\ViscaCamLink.dll
#>

param(
    [Parameter(Mandatory = $true)]
    [string]$Path
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
    Write-Error "DLL not found: $Path"
    exit 2
}

function Test-ContainsBytes([byte[]]$Haystack, [byte[]]$Needle) {
    $last = $Haystack.Length - $Needle.Length
    for ($i = 0; $i -le $last; $i++) {
        if ($Haystack[$i] -ne $Needle[0]) {
            continue
        }

        $isMatch = $true
        for ($j = 1; $j -lt $Needle.Length; $j++) {
            if ($Haystack[$i + $j] -ne $Needle[$j]) {
                $isMatch = $false
                break
            }
        }

        if ($isMatch) {
            return $true
        }
    }

    return $false
}

$bytes = [System.IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Path))
$marker = "TestFeedUrl"

$found = (Test-ContainsBytes $bytes ([System.Text.Encoding]::UTF8.GetBytes($marker))) `
    -or (Test-ContainsBytes $bytes ([System.Text.Encoding]::Unicode.GetBytes($marker)))

if ($found) {
    Write-Error "The test feed marker '$marker' is in $Path. Release builds must not contain TEST_FEED code."
    exit 1
}

Write-Host "OK: no test feed marker in $Path" -ForegroundColor Green
