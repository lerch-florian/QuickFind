$ErrorActionPreference = "Stop"

$Root = $PSScriptRoot
$Project = Join-Path $Root "Flow.Launcher.Plugin.QuickFind\Flow.Launcher.Plugin.QuickFind.csproj"
$HelperProject = Join-Path $Root "Flow.Launcher.Plugin.QuickFind.EverythingHelper\Flow.Launcher.Plugin.QuickFind.EverythingHelper.csproj"
$PublishDir = Join-Path $Root "Flow.Launcher.Plugin.QuickFind\bin\Debug\win-x64\publish"
$HelperPublishDir = Join-Path $Root "Flow.Launcher.Plugin.QuickFind.EverythingHelper\bin\Debug\win-x64\publish"
$PluginDll = Join-Path $PublishDir "Flow.Launcher.Plugin.QuickFind.dll"
$HelperExe = Join-Path $HelperPublishDir "Flow.Launcher.Plugin.QuickFind.EverythingHelper.exe"

# Single deploy folder — do not keep multiple folders with the same plugin ID.
$PluginFolderName = "QuickFind"

dotnet publish $Project -c Debug -r win-x64 --no-self-contained
dotnet publish $HelperProject -c Debug -r win-x64 --no-self-contained

if (-not (Test-Path $PluginDll)) {
    throw "Publish failed: $PluginDll was not created."
}
if (-not (Test-Path $HelperExe)) {
    throw "Publish failed: $HelperExe was not created."
}

$AppDataFolder = [Environment]::GetFolderPath("ApplicationData")
$PluginsRoot = Join-Path $AppDataFolder "FlowLauncher\Plugins"
$TargetDir = Join-Path $PluginsRoot $PluginFolderName
$flowLauncherExe = "$env:LOCALAPPDATA\FlowLauncher\Flow.Launcher.exe"

if (-not (Test-Path $flowLauncherExe)) {
    Write-Host "Flow.Launcher.exe not found. Please install Flow Launcher first."
    exit 1
}

Stop-Process -Name "Flow.Launcher" -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 2

# Same plugin ID in two folders causes Flow Launcher to drop ALL copies (equal version).
$LegacyFolderNames = @("WindowsSearchCsharp")
foreach ($name in $LegacyFolderNames) {
    $path = Join-Path $PluginsRoot $name
    if (Test-Path $path) {
        Remove-Item -Recurse -Force $path
    }
}

New-Item -ItemType Directory -Path $TargetDir -Force | Out-Null
Copy-Item -Path (Join-Path $PublishDir "*") -Destination $TargetDir -Recurse -Force
Copy-Item -Path (Join-Path $HelperPublishDir "*") -Destination $TargetDir -Recurse -Force

Write-Host "Deployed to $TargetDir"
Start-Sleep -Seconds 1
Start-Process $flowLauncherExe
