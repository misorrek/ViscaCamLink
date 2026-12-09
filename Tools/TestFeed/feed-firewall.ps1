<#
.SYNOPSIS
    Adds or removes the inbound firewall rule that lets Windows Sandbox / test VMs reach the local test update feed.

.DESCRIPTION
    Test-only helper for Docs/UpdateTesting.md. The rule allows inbound TCP on the given port, only from the
    local subnet, only on the Public network profile. Requires an elevated PowerShell (run as administrator).

.PARAMETER Action
    Add (default) or Remove.

.PARAMETER Port
    TCP port the feed server listens on (default 8080).

.EXAMPLE
    .\Tools\TestFeed\feed-firewall.ps1 -Action Add
.EXAMPLE
    .\Tools\TestFeed\feed-firewall.ps1 -Action Remove
#>

param(
    [ValidateSet("Add", "Remove")]
    [string]$Action = "Add",
    [int]$Port = 8080
)

$ErrorActionPreference = "Stop"
$ruleName = "ViscaCamLink test feed (temporary)"

if ($Action -eq "Remove") {
    Remove-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue
    Write-Host "Removed firewall rule '$ruleName' (if it existed)."
    exit 0
}

Remove-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue
New-NetFirewallRule -DisplayName $ruleName `
    -Direction Inbound -Protocol TCP -LocalPort $Port -Action Allow `
    -Profile Public -RemoteAddress LocalSubnet | Out-Null
Write-Host "Added firewall rule '$ruleName': inbound TCP $Port, LocalSubnet, Public profile."
Write-Host "Remove it when testing is done: .\Tools\TestFeed\feed-firewall.ps1 -Action Remove"
