#requires -Version 7
# Regenerates lib/: metadata-only (no code) copies of the game and BepInEx DLLs the projects reference, so CI
# can compile without the game. Run after a game or BepInEx update. Needs: dotnet tool install -g JetBrains.Refasmer.CliTool
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

$game = 'C:\Program Files (x86)\Steam\steamapps\common\Slip & Skid\Slip & Skid_Data\Managed'
$user = Join-Path $root 'Directory.Build.props.user'
$profileDir = ([xml](Get-Content $user -Raw)).Project.PropertyGroup.ProfileDir
if (-not $profileDir) { throw "ProfileDir is not set in $user" }

# The reference list is the projects' HintPaths.
$hints = Get-ChildItem (Join-Path $root 'src') -Recurse -Filter *.csproj |
    ForEach-Object { ([xml](Get-Content $_ -Raw)).SelectNodes('//HintPath').'#text' } | Sort-Object -Unique

# Stubs are made from temp copies (the running game locks its DLLs) into a temp folder. lib/ is only replaced
# once every stub was written.
$lib = Join-Path $root 'lib'
$new = "$lib.new"
$old = "$lib.old"
$tmp = Join-Path ([System.IO.Path]::GetTempPath()) "make-stubs-$PID"
try {
    foreach ($h in $hints) {
        $source = $h.Replace('$(GameManaged)', $game).Replace('$(ProfileDir)', $profileDir)
        $copy = $h.Replace('$(GameManaged)', (Join-Path $tmp 'in/game')).Replace('$(ProfileDir)', (Join-Path $tmp 'in/profile'))
        $target = $h.Replace('$(GameManaged)', (Join-Path $tmp 'out/game')).Replace('$(ProfileDir)', (Join-Path $tmp 'out/profile'))
        New-Item -ItemType Directory -Force (Split-Path $copy), (Split-Path $target) | Out-Null
        Copy-Item $source $copy
        refasmer --omit-non-api-members true -o $target $copy
        if ($LASTEXITCODE -ne 0) { throw "refasmer failed for $source" }
    }

    # Copy next to lib/ first (temp may be on another drive), then swap by renaming.
    foreach ($d in $new, $old) { if (Test-Path $d) { Remove-Item $d -Recurse -Force } }
    Copy-Item (Join-Path $tmp 'out') $new -Recurse
    if (Test-Path $lib) { Rename-Item $lib (Split-Path $old -Leaf) }
    Rename-Item $new (Split-Path $lib -Leaf)
    if (Test-Path $old) { Remove-Item $old -Recurse -Force }
}
finally {
    # A failed swap leaves lib/ renamed away: put it back.
    if (-not (Test-Path $lib) -and (Test-Path $old)) { Rename-Item $old (Split-Path $lib -Leaf) }
    foreach ($d in $tmp, $new) { if (Test-Path $d) { Remove-Item $d -Recurse -Force } }
}
Write-Host "Wrote $($hints.Count) stubs to $lib"
