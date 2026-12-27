& "$PSScriptRoot\clean.ps1"
$dir = Join-Path $env:LOCALAPPDATA "Nexora"
if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }
Write-Host "Uninstalled."
