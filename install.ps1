param(
    [string]$GameDir = $env:CHILL_WITH_YOU_GAME_DIR
)

$ErrorActionPreference = "Stop"
if ([string]::IsNullOrWhiteSpace($GameDir)) {
    throw "Set CHILL_WITH_YOU_GAME_DIR or pass -GameDir."
}


$bepInExCore = Join-Path $GameDir "BepInEx\core\BepInEx.dll"
if (-not (Test-Path -LiteralPath $bepInExCore)) {
    throw "BepInEx 5 x64 is not installed at: $GameDir"
}

$pluginSource = Join-Path $PSScriptRoot "dist\BepInEx\plugins\TodoFocusMod\ChillWithYou.TodoFocusMod.dll"
$patcherSource = Join-Path $PSScriptRoot "dist\BepInEx\patchers\ChillWithYou.TodoFocusPatcher.dll"
if (-not (Test-Path -LiteralPath $pluginSource) -or -not (Test-Path -LiteralPath $patcherSource)) {
    throw "Build artifacts are missing. Run .\build.ps1 first."
}

$pluginDestination = Join-Path $GameDir "BepInEx\plugins\TodoFocusMod"
$patcherDestination = Join-Path $GameDir "BepInEx\patchers"
New-Item -ItemType Directory -Path $pluginDestination -Force | Out-Null
New-Item -ItemType Directory -Path $patcherDestination -Force | Out-Null

Copy-Item -LiteralPath $pluginSource -Destination $pluginDestination -Force
Copy-Item -LiteralPath $patcherSource -Destination $patcherDestination -Force

Write-Host "Installed Todo Focus Mod into: $GameDir"
