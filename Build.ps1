# Builds dist\Prop Wash\PropWash.exe. Needs Godot 4.8 (.NET version) and the .NET SDK 10.
$ErrorActionPreference = 'Stop'; $dir = $PSScriptRoot
$godot = Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages\GodotEngine.GodotEngine.Mono*\*\Godot_v4.8*_console.exe" | Select-Object -First 1
if (-not $godot) { throw 'Godot 4.8 with C# was not found. Install it with: winget install GodotEngine.GodotEngine.Mono' }
$env:PATH = "C:\Program Files\dotnet;$env:PATH"
New-Item -ItemType Directory -Force "$dir\dist\Prop Wash" | Out-Null
& $godot.FullName --headless --path $dir --import | Out-Null
& $godot.FullName --headless --path $dir --export-release Windows "$dir\dist\Prop Wash\PropWash.exe"
$exe = Get-Item "$dir\dist\Prop Wash\PropWash.exe"; "Built $($exe.FullName) ($([math]::Round($exe.Length/1MB)) MB)"
