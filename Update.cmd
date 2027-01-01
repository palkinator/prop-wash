@echo off
rem Brings this copy of Prop Wash up to date from GitHub. Put it next to PropWash.exe and double-click it.
rem In an empty folder it downloads the whole game. Flights, times and settings are kept elsewhere and stay as they are.
title Prop Wash update
set "SELF=%~f0"
powershell -NoProfile -ExecutionPolicy Bypass -Command "& ([scriptblock]::Create(([IO.File]::ReadAllText($env:SELF) -split '#'+'script')[1]))" & pause & exit /b
#script
$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
$repo = 'palkinator/prop-wash'; $api = "https://api.github.com/repos/$repo/releases/latest"; $page = "https://github.com/$repo/releases/latest"
$here = Split-Path $env:SELF; $exe = Join-Path $here 'PropWash.exe'; $note = Join-Path $here 'version.txt'
$work = Join-Path $env:TEMP ('PropWash-update-' + [guid]::NewGuid().ToString('N')); $old = "$exe.old"

function Read-Version([string]$text) { if ($text -match '(\d+(\.\d+){1,3})') { [version]$Matches[1] } else { [version]'0.0' } }
function Test-Running { @(Get-Process PropWash -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }).Count -gt 0 }

# 1. the page of the newest version, for everybody if the project is public
function Get-Public {
  try { $r = Invoke-RestMethod $api -UseBasicParsing -TimeoutSec 20 } catch { if ($_.Exception.Response) { return $null }; throw 'GitHub cannot be reached. Is this computer online?' }
  @{ Release = $r; Get = { param($asset, $file) & curl.exe -L --fail --progress-bar -o $file $asset.browser_download_url; if ($LASTEXITCODE) { throw 'The download was interrupted.' } } }
}
# 2. the same with GitHub's own tool, if it is installed and signed in
function Get-Signed {
  if (-not (Get-Command gh -ErrorAction SilentlyContinue)) { return $null }
  $ErrorActionPreference = 'Continue'; $text = & gh api "repos/$repo/releases/latest" 2>$null; if ($LASTEXITCODE -or -not $text) { return $null }
  @{ Release = ($text -join "`n" | ConvertFrom-Json); Get = { param($asset, $file) & gh release download $script:tag --repo $repo --pattern $asset.name --output $file; if ($LASTEXITCODE) { throw 'The download was interrupted.' } } }
}
# 3. the browser, where the player is signed in: this program waits for the file and does the rest
function Get-Browser {
  $down = (New-Object -ComObject Shell.Application).NameSpace('shell:Downloads').Self.Path
  Write-Host "`nThe project is private, so the browser has to download it. Its page opens now."
  Write-Host "  If it shows a newer version than $(if ($have -gt [version]'0.0') { $have } else { 'yours' }), click PropWash-...-windows.zip there and leave this window open."
  Write-Host "  If you see 404, sign in to GitHub first. If there is nothing newer, close this window."
  Start-Process $page; Write-Host "`nWaiting for the file in $down ..."
  while ($true) {
    foreach ($f in @(Get-ChildItem $down -Filter 'PropWash-*-windows*.zip' -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending)) {
      if ((Read-Version $f.Name) -gt $have) { try { $s = [IO.File]::Open($f.FullName, 'Open', 'Read', 'None'); $s.Close(); return $f.FullName } catch { } } # still being written
    }
    Start-Sleep 1
  }
}

try {
  $have = if ((Test-Path $exe) -and (Test-Path $note)) { Read-Version (Get-Content $note -Raw) } else { [version]'0.0' }
  Write-Host "Prop Wash in this folder: $(if ($have -gt [version]'0.0') { $have } elseif (Test-Path $exe) { 'older than 1.5.1' } else { 'none yet' })"
  New-Item -ItemType Directory $work | Out-Null; $zip = Join-Path $work 'game.zip'
  $from = Get-Public; if (-not $from) { $from = Get-Signed }
  if ($from) {
    $tag = $script:tag = $from.Release.tag_name; $new = Read-Version $tag; Write-Host "Newest on GitHub:         $new"
    if ($new -le $have) { Write-Host "`nYou have the newest version."; return }
    $asset = @($from.Release.assets | Where-Object { $_.name -like 'PropWash-*-windows.zip' })[0]; if (-not $asset) { throw "Version $new has no file for Windows." }
    Write-Host "Downloading $([math]::Round($asset.size/1MB)) MB ..."; & $from.Get $asset $zip
    if ($asset.digest -and $asset.digest -ne 'sha256:' + (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()) { throw 'The downloaded file is damaged. Try it again.' }
  } else { Copy-Item (Get-Browser) $zip }

  Add-Type -AssemblyName System.IO.Compression.FileSystem; $dir = Join-Path $work 'game'
  try { [IO.Compression.ZipFile]::ExtractToDirectory($zip, $dir) } catch { throw 'The downloaded file is damaged. Try it again.' }
  if (-not (Test-Path "$dir\PropWash.exe") -or -not (Test-Path "$dir\version.txt")) { throw 'The downloaded file does not hold the game.' }
  $new = Read-Version (Get-Content "$dir\version.txt" -Raw)

  if (Test-Running) { Write-Host "`nClose the game, then it goes on ..."; while (Test-Running) { Start-Sleep 1 } }
  Write-Host 'Replacing the game ...'
  if (Test-Path $old) { Remove-Item $old -Force }
  if (Test-Path $exe) { try { Move-Item $exe $old } catch { throw 'The game cannot be replaced. Close it, or move its folder to a place where you may write.' } }
  try { Get-ChildItem $dir -File | Where-Object Name -ne 'version.txt' | Copy-Item -Destination $here -Force; Copy-Item "$dir\version.txt" $note -Force }
  catch { if (Test-Path $old) { Move-Item $old $exe -Force }; throw }
  if (Test-Path $old) { Remove-Item $old -Force -ErrorAction SilentlyContinue }
  Write-Host "`nDone, this is Prop Wash $new. Your flights, times and settings stay as they were.`nWhat is new: $page"
} catch { Write-Host "`nNot updated: $($_.Exception.Message)" -ForegroundColor Yellow; if (Test-Path $exe) { Write-Host 'The game you have still works.' } }
finally { if (Test-Path $work) { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue } }
