# Installs the Element build next to this script into ADOFAI. Made as
# Install.ps1 by `./scripts/run.sh windows-install`; run it on the Windows PC
# with the game closed:
#   powershell -ExecutionPolicy Bypass -File .\Install.ps1 [-Mods <ADOFAI Mods folder>]
param([string] $Mods)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$Game = 'A Dance of Fire and Ice'

# The Mods folder in any Steam library, so a game on another drive is found too.
function Find-Mods {
  $libraries = @()
  $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
  if ($steam) {
    $libraries += $steam
    $folders = Join-Path $steam 'steamapps\libraryfolders.vdf'
    if (Test-Path $folders) {
      foreach ($match in [regex]::Matches((Get-Content $folders -Raw), '"path"\s+"([^"]+)"')) {
        $libraries += $match.Groups[1].Value.Replace('\\', '\')
      }
    }
  }
  if (${env:ProgramFiles(x86)}) { $libraries += Join-Path ${env:ProgramFiles(x86)} 'Steam' }
  foreach ($library in $libraries) {
    $candidate = Join-Path $library "steamapps\common\$Game\Mods"
    if (Test-Path $candidate) { return $candidate }
  }
  throw "ADOFAI's Mods folder was not found. Install Unity Mod Manager into the game first, or pass the folder: .\Install.ps1 -Mods 'D:\SteamLibrary\steamapps\common\$Game\Mods'"
}

if (Get-Process $Game -ErrorAction SilentlyContinue) {
  throw 'Close ADOFAI first: the running game keeps the mod files locked.'
}
if ($Mods) {
  if (-not (Test-Path $Mods)) { throw "The Mods folder was not found: $Mods" }
} else {
  $Mods = Find-Mods
}

$source = Join-Path $PSScriptRoot 'Element'
if (-not (Test-Path (Join-Path $source 'Info.json'))) {
  throw "Unzip the whole archive first: the Element folder is missing next to this script ($PSScriptRoot)."
}
$version = (Get-Content (Join-Path $source 'Info.json') -Raw | ConvertFrom-Json).Version
$target = Join-Path $Mods 'Element'
New-Item -ItemType Directory -Force $target | Out-Null
# The pre-launcher root payload and earlier versions: this install starts fresh.
foreach ($old in 'Element.dll', 'Element.pdb', 'native', 'Assets', 'Runtime') {
  $path = Join-Path $target $old
  if (Test-Path $path) { Remove-Item -Recurse -Force $path }
}
# Overwrite the payload in place; settings files stay untouched.
Copy-Item -Path (Join-Path $source '*') -Destination $target -Recurse -Force
Get-ChildItem $target -Recurse -File | Unblock-File

Write-Output "Installed Element $version to $target"
