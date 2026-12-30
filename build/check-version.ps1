#requires -Version 7
# Fails unless the manifest and changelog say $Version (the DLLs take theirs from the manifest).
param([Parameter(Mandatory)][string]$Version)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$v = [regex]::Escape($Version)

$checks = [ordered]@{
    'thunderstore/manifest.json'                   = "`"version_number`":\s*`"$v`""
    'thunderstore/CHANGELOG.md'                    = "(?m)^## $v\s*$"
}
$wrong = $checks.Keys | Where-Object { (Get-Content (Join-Path $root $_) -Raw) -notmatch $checks[$_] }
if ($wrong) { throw "Version $Version is missing from: $($wrong -join ', ')" }
Write-Host "All version strings are $Version"
