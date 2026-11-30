<#
.SYNOPSIS
    Removes files that are obsolete after step 1 of the net10 migration.
    Run from the repository root. The script deletes itself afterwards.
#>
[CmdletBinding()]
param(
    [string]$Root = $PSScriptRoot
)

$ErrorActionPreference = 'Stop'

$obsolete = @(
    'Build.bat'
)

foreach ($relative in $obsolete) {
    $path = Join-Path $Root $relative

    if (Test-Path -LiteralPath $path) {
        Set-ItemProperty -LiteralPath $path -Name IsReadOnly -Value $false
        Remove-Item -LiteralPath $path -Force
        Write-Host "Removed $relative"
    }
    else {
        Write-Host "Not found, skipped: $relative"
    }
}

Remove-Item -LiteralPath $PSCommandPath -Force
