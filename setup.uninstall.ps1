# Entfernt HS-Zitat. Quellen und PDFs bleiben erhalten.
while (Get-Process WINWORD, HS-Zitat -ErrorAction SilentlyContinue) { Read-Host 'Bitte Word und HS-Zitat schliessen und dann Enter druecken' }
$id = '{6E1B7C52-3D0A-4E0F-9B57-2C1D8A94F6E3}'
'HKCU:\Software\Microsoft\Office\Word\Addins\HSZitat.Connect', 'HKCU:\Software\Classes\HSZitat.Connect',
"HKCU:\Software\Classes\CLSID\$id", "HKCU:\Software\Classes\Wow6432Node\CLSID\$id", (Join-Path $env:LOCALAPPDATA 'HSZitat'),
(Join-Path ([Environment]::GetFolderPath('Programs')) 'HS-Zitat.lnk'), (Join-Path ([Environment]::GetFolderPath('Desktop')) 'HS-Zitat.lnk') |
    Where-Object { Test-Path $_ } | ForEach-Object { Remove-Item $_ -Recurse -Force }
Write-Host 'HS-Zitat ist entfernt. Deine Quellen und PDFs sind noch da.'
Read-Host 'Enter druecken zum Schliessen'
