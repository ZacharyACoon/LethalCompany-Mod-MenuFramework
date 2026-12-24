# Builds the BepInEx mod with docker-build-bepinex-mod.ps1, then installs it into a Thunderstore Mod Manager profile:
#   <profile>\BepInEx\plugins\mod_zacharyacoon_menu-framework_v{version}_{first 8 hex of the sha256}.dll
# Usage: .\docker-build-bepinex-mod-and-install-thunderstore-profile.ps1 "Zac"
# Needs Docker running. Close the game first.

param([Parameter(Mandatory)][string]$ProfileName)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$ProfileDir = "$env:APPDATA\Thunderstore Mod Manager\DataFolder\LethalCompany\profiles\$ProfileName"

#if (Get-Process 'Lethal Company' -ErrorAction SilentlyContinue) { throw 'Close Lethal Company first.' }
if (-not (Test-Path "$ProfileDir\BepInEx")) { throw "BepInEx not found in $ProfileDir" }

& "$PSScriptRoot\docker-build-bepinex-mod.ps1"
# remove and replace earlier dlls of this mod
$plugins = "$ProfileDir\BepInEx\plugins"
New-Item -ItemType Directory -Force $plugins | Out-Null
Remove-Item "$plugins\mod_zacharyacoon_menu-framework_v*.dll" -Force -ErrorAction SilentlyContinue
Copy-Item "$PSScriptRoot\build\bepinex\mod_zacharyacoon_menu-framework_v*.dll" $plugins
