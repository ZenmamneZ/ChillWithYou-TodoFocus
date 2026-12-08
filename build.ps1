param(
    [string]$GameDir = $env:CHILL_WITH_YOU_GAME_DIR,
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
if ([string]::IsNullOrWhiteSpace($GameDir)) {
    throw "Set CHILL_WITH_YOU_GAME_DIR or pass -GameDir."
}

$project = Join-Path $PSScriptRoot "src\TodoFocusMod\TodoFocusMod.csproj"
$patcherProject = Join-Path $PSScriptRoot "src\TodoFocusPatcher\TodoFocusPatcher.csproj"
$output = Join-Path $PSScriptRoot "dist\BepInEx\plugins\TodoFocusMod"
$patcherOutput = Join-Path $PSScriptRoot "dist\BepInEx\patchers"

dotnet build $project -c $Configuration -p:GameDir="$GameDir"
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}
dotnet build $patcherProject -c $Configuration
if ($LASTEXITCODE -ne 0) {
    throw "Patcher build failed with exit code $LASTEXITCODE"
}

New-Item -ItemType Directory -Path $output -Force | Out-Null
New-Item -ItemType Directory -Path $patcherOutput -Force | Out-Null
Copy-Item -Path (Join-Path $PSScriptRoot "src\TodoFocusMod\bin\$Configuration\ChillWithYou.TodoFocusMod.dll") -Destination $output -Force
Copy-Item -Path (Join-Path $PSScriptRoot "src\TodoFocusPatcher\bin\$Configuration\net472\ChillWithYou.TodoFocusPatcher.dll") -Destination $patcherOutput -Force

Write-Host "Built plugin: $output\ChillWithYou.TodoFocusMod.dll"
Write-Host "Built patcher: $patcherOutput\ChillWithYou.TodoFocusPatcher.dll"
