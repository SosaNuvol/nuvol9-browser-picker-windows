<#
.SYNOPSIS
  Builds Nuvol9 Browser Picker from this source folder, installs it for the current user,
  and registers it as a browser. No admin rights needed; nothing is downloaded except
  Microsoft's own .NET build packages from nuget.org during the build.

.PARAMETER InstallDir
  Where the exe goes. Default: %LOCALAPPDATA%\Programs\Nuvol9BrowserPicker

.PARAMETER SelfContained
  Bundle the .NET runtime into the exe (bigger, but runs on PCs without .NET 10 installed).
#>
[CmdletBinding()]
param(
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA 'Programs\Nuvol9BrowserPicker'),
    [switch]$SelfContained
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'src\BrowserPicker\BrowserPicker.csproj'
$exe = Join-Path $InstallDir 'Nuvol9BrowserPicker.exe'
$rid = if ($env:PROCESSOR_ARCHITECTURE -eq 'ARM64') { 'win-arm64' } else { 'win-x64' }

# Close a running copy from the install folder so its files can be replaced.
Get-Process -Name 'Nuvol9BrowserPicker' -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -and $_.Path -ieq $exe } |
    Stop-Process -Force

Write-Host "Publishing ($rid) to $InstallDir ..."
dotnet publish $project -c Release -r $rid `
    --self-contained:$($SelfContained.IsPresent.ToString().ToLower()) `
    -p:PublishSingleFile=true -p:PublishReadyToRun=true `
    -o $InstallDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

# Start menu shortcut that opens the settings window.
$programs = [Environment]::GetFolderPath('Programs')
$shortcutPath = Join-Path $programs 'Nuvol9 Browser Picker.lnk'
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $exe
$shortcut.WorkingDirectory = $InstallDir
$shortcut.Description = 'Nuvol9 Browser Picker settings'
$shortcut.Save()

Write-Host 'Registering as a browser for this user ...'
Start-Process -FilePath $exe -ArgumentList '--register' -Wait

Write-Host ''
Write-Host 'Done. In Settings > Apps > Default apps > Nuvol9 Browser Picker, set it for HTTP and HTTPS.'
Write-Host "Open settings any time from the Start menu, or run: `"$exe`""
