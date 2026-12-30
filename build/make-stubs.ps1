#requires -Version 7
# Regenerates lib/: metadata-only (no code) copies of the game and BepInEx DLLs the projects reference, so CI
# can compile without the game. Run after a game or BepInEx update. Needs: dotnet tool install -g JetBrains.Refasmer.CliTool
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

$game = 'C:\Program Files (x86)\Steam\steamapps\common\Slip & Skid\Slip & Skid_Data\Managed'
$user = Join-Path $root 'Directory.Build.props.user'
$profileDir = ([xml](Get-Content $user -Raw)).Project.PropertyGroup.ProfileDir
if (-not $profileDir) { throw "ProfileDir is not set in $user" }

$lib = Join-Path $root 'lib'
if (Test-Path $lib) { Remove-Item $lib -Recurse -Force }

# The reference list is the projects' HintPaths.
$hints = Get-ChildItem (Join-Path $root 'src') -Recurse -Filter *.csproj |
    ForEach-Object { ([xml](Get-Content $_ -Raw)).SelectNodes('//HintPath').'#text' } | Sort-Object -Unique
foreach ($h in $hints) {
    $source = $h.Replace('$(GameManaged)', $game).Replace('$(ProfileDir)', $profileDir)
    $target = $h.Replace('$(GameManaged)', (Join-Path $lib 'game')).Replace('$(ProfileDir)', (Join-Path $lib 'profile'))
    New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
    refasmer --omit-non-api-members true -o $target $source
    if ($LASTEXITCODE -ne 0) { throw "refasmer failed for $source" }
}
Write-Host "Wrote $($hints.Count) stubs to $lib"
