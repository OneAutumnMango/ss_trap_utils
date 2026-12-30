#requires -Version 7
# Builds Release and produces dist/TrapWeights-<version>.zip for Thunderstore.
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$ts = Join-Path $root 'thunderstore'
$dist = Join-Path $root 'dist'
$stage = Join-Path $dist 'stage'

$manifest = Get-Content (Join-Path $ts 'manifest.json') -Raw | ConvertFrom-Json
$zipPath = Join-Path $dist "$($manifest.name)-$($manifest.version_number).zip"

# Thunderstore manifest rules.
if ($manifest.name -notmatch '^[a-zA-Z0-9_]+$') { throw "manifest name '$($manifest.name)' must match ^[a-zA-Z0-9_]+$" }
if ($manifest.version_number -notmatch '^\d+\.\d+\.\d+$') { throw "version_number '$($manifest.version_number)' must be Major.Minor.Patch" }
if ($manifest.description.Length -gt 250) { throw "description is $($manifest.description.Length) chars (max 250)" }
if ($null -eq $manifest.website_url) { throw 'website_url must be present (may be empty)' }
if ($null -eq $manifest.dependencies) { throw 'dependencies must be present' }
foreach ($dep in @($manifest.dependencies)) {
    if ($dep -notmatch '^[A-Za-z0-9_]+-[A-Za-z0-9_]+-\d+\.\d+\.\d+$') { throw "dependency '$dep' must look like Author-Name-1.2.3" }
}

# Warn (do not fail) when the DLLs would be built from uncommitted source.
$dirty = git -C $root status --porcelain -- src
if ($dirty) { Write-Warning "Uncommitted changes under src/; the package will not match a commit:`n$($dirty -join "`n")" }

# Build (this also deploys to the r2modman profile, which is fine).
Push-Location $root
try {
    dotnet build (Join-Path $root 'src/TrapWeights/TrapWeights.csproj') -c Release --nologo
    if ($LASTEXITCODE -ne 0) { throw "dotnet build failed ($LASTEXITCODE)" }
}
finally { Pop-Location }

$out = Join-Path $root 'src/TrapWeights/bin/Release/netstandard2.1'
$dlls = 'TrapWeights.dll', 'TrapWeights.Core.dll'
foreach ($d in $dlls) {
    if (-not (Test-Path (Join-Path $out $d))) { throw "Missing build output: $out/$d" }
}

# Stage.
if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }
$plugin = Join-Path $stage 'plugins/TrapWeights'
New-Item -ItemType Directory -Force $plugin | Out-Null
foreach ($f in 'manifest.json', 'icon.png', 'README.md', 'CHANGELOG.md') {
    Copy-Item (Join-Path $ts $f) $stage
}
foreach ($d in $dlls) { Copy-Item (Join-Path $out $d) $plugin }

# Refuse to package game or loader assemblies.
$forbidden = 'Assembly-CSharp*', 'UnityEngine*', 'Unity.*', 'Newtonsoft.Json*', '0Harmony*', 'BepInEx*'
$bad = Get-ChildItem $stage -Recurse -File | Where-Object {
    $n = $_.Name
    foreach ($p in $forbidden) { if ($n -like $p) { return $true } }
    return $false
}
if ($bad) { throw "Forbidden files in staging: $($bad.Name -join ', ')" }

# Icon must be a 256x256 PNG.
$hdr = [System.IO.File]::ReadAllBytes((Join-Path $stage 'icon.png'))[0..23]
$sig = [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A)
if (Compare-Object $hdr[0..7] $sig) { throw 'icon.png is not a PNG' }
$w = [System.Buffers.Binary.BinaryPrimitives]::ReadInt32BigEndian([byte[]]$hdr[16..19])
$h = [System.Buffers.Binary.BinaryPrimitives]::ReadInt32BigEndian([byte[]]$hdr[20..23])
if ($w -ne 256 -or $h -ne 256) { throw "icon.png is ${w}x${h}, must be 256x256" }

# Zip with forward-slash entry names and verify the layout.
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::Open($zipPath, 'Create')
try {
    $stageFull = (Resolve-Path $stage).Path
    foreach ($f in Get-ChildItem $stage -Recurse -File) {
        $entry = $f.FullName.Substring($stageFull.Length).TrimStart('\', '/') -replace '\\', '/'
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $f.FullName, $entry, 'Optimal')
    }
}
finally { $zip.Dispose() }

$expected = @(
    'CHANGELOG.md', 'README.md', 'icon.png', 'manifest.json',
    'plugins/TrapWeights/TrapWeights.Core.dll', 'plugins/TrapWeights/TrapWeights.dll'
) | Sort-Object
$read = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
try { $actual = $read.Entries | ForEach-Object FullName | Sort-Object }
finally { $read.Dispose() }
if (Compare-Object $expected $actual) { throw "Zip layout mismatch. Actual: $($actual -join ', ')" }

Remove-Item $stage -Recurse -Force
Write-Host "Created $zipPath"
$actual | ForEach-Object { Write-Host "  $_" }
