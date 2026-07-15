dotnet publish Flow.Launcher.Plugin.QuickFind -c Release -r win-x64 --no-self-contained
dotnet publish Flow.Launcher.Plugin.QuickFind.EverythingHelper -c Release -r win-x64 --no-self-contained

$StagingDir = "Flow.Launcher.Plugin.QuickFind/bin/Release/win-x64/publish"
Copy-Item -Path "Flow.Launcher.Plugin.QuickFind.EverythingHelper/bin/Release/win-x64/publish/*" -Destination $StagingDir -Recurse -Force

Compress-Archive -LiteralPath $StagingDir -DestinationPath Flow.Launcher.Plugin.QuickFind/bin/QuickFind.zip -Force
