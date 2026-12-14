<#
.SYNOPSIS
  Removes Nuvol9 Browser Picker: registry entries, Start menu shortcut and program files.

.PARAMETER RemoveSettings
  Also delete your rules and browser list (%APPDATA%\Nuvol9\BrowserPicker).
#>
[CmdletBinding()]
param(
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA 'Programs\Nuvol9BrowserPicker'),
    [switch]$RemoveSettings
)

$ErrorActionPreference = 'Stop'
$exe = Join-Path $InstallDir 'Nuvol9BrowserPicker.exe'

if (Test-Path $exe) {
    Write-Host 'Removing registry entries ...'
    Start-Process -FilePath $exe -ArgumentList '--unregister', '--quiet' -Wait
}
else {
    # The exe is gone; remove the same keys the app would have removed.
    Write-Host 'Program not found; removing registry entries directly ...'
    $keys = @(
        'HKCU:\Software\Classes\Nuvol9BrowserPicker.Url',
        'HKCU:\Software\Classes\Nuvol9BrowserPicker.Html',
        'HKCU:\Software\Clients\StartMenuInternet\Nuvol9BrowserPicker'
    )
    foreach ($k in $keys) { if (Test-Path $k) { Remove-Item $k -Recurse -Force } }
    Remove-ItemProperty -Path 'HKCU:\Software\RegisteredApplications' -Name 'Nuvol9BrowserPicker' -ErrorAction SilentlyContinue
    foreach ($ext in '.htm', '.html', '.xhtml', '.shtml') {
        Remove-ItemProperty -Path "HKCU:\Software\Classes\$ext\OpenWithProgids" -Name 'Nuvol9BrowserPicker.Html' -ErrorAction SilentlyContinue
    }
}

Get-Process -Name 'Nuvol9BrowserPicker' -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -and $_.Path -ieq $exe } |
    Stop-Process -Force

$shortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'Nuvol9 Browser Picker.lnk'
if (Test-Path $shortcut) { Remove-Item $shortcut -Force }
if (Test-Path $InstallDir) { Remove-Item $InstallDir -Recurse -Force }

if ($RemoveSettings) {
    $settings = Join-Path $env:APPDATA 'Nuvol9\BrowserPicker'
    if (Test-Path $settings) { Remove-Item $settings -Recurse -Force }
    Write-Host 'Settings removed.'
}

Write-Host 'Uninstalled. Pick another default browser in Settings > Apps > Default apps.'
