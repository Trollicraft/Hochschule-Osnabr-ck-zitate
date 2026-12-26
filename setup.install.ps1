# Installiert HS-Zitat nur fuer den angemeldeten Benutzer, ohne Administratorrechte.
$ErrorActionPreference = 'Stop'
try {
    while (Get-Process WINWORD, HS-Zitat -ErrorAction SilentlyContinue) {
        Read-Host 'Word oder HS-Zitat ist noch offen. Bitte speichern, beide schliessen und dann Enter druecken'
    }
    $word = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\Winword.exe'
    if (-not (Test-Path $word)) { Write-Warning 'Es wurde kein installiertes Word gefunden. HS-Zitat braucht Word fuer Windows (nicht Word im Browser).' }

    $dir = Join-Path $env:LOCALAPPDATA 'HSZitat'
    New-Item -ItemType Directory -Force $dir | Out-Null
    $dll = Join-Path $dir 'HSZitat.dll'
    Copy-Item (Join-Path $PSScriptRoot 'programm\*') $dir -Force
    Get-ChildItem $dir -File | Unblock-File

    $id = '{6E1B7C52-3D0A-4E0F-9B57-2C1D8A94F6E3}'
    $progId = 'HSZitat.Connect'
    New-Item "HKCU:\Software\Classes\$progId\CLSID" -Force | Out-Null
    Set-Item "HKCU:\Software\Classes\$progId\CLSID" $id
    # Eintrag fuer 64-Bit- und 32-Bit-Word
    $roots = @('HKCU:\Software\Classes\CLSID')
    if ([Environment]::Is64BitOperatingSystem) { $roots += 'HKCU:\Software\Classes\Wow6432Node\CLSID' }
    foreach ($r in $roots) {
        New-Item "$r\$id\InprocServer32" -Force | Out-Null
        New-Item "$r\$id\ProgId" -Force | Out-Null
        Set-Item "$r\$id" $progId
        Set-Item "$r\$id\ProgId" $progId
        $k = "$r\$id\InprocServer32"
        Set-Item $k 'mscoree.dll'
        Set-ItemProperty $k 'ThreadingModel' 'Both'
        Set-ItemProperty $k 'Class' 'HSZitat.Connect'
        Set-ItemProperty $k 'Assembly' 'HSZitat, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null'
        Set-ItemProperty $k 'RuntimeVersion' 'v4.0.30319'
        Set-ItemProperty $k 'CodeBase' ('file:///' + $dll.Replace('\', '/'))
    }
    $a = "HKCU:\Software\Microsoft\Office\Word\Addins\$progId"
    New-Item $a -Force | Out-Null
    Set-ItemProperty $a 'FriendlyName' 'HS-Zitat'
    Set-ItemProperty $a 'Description' 'Zitieren nach dem Leitfaden der Hochschule'
    Set-ItemProperty $a 'LoadBehavior' 3 -Type DWord

    # App im Startmenue und auf dem Desktop
    $shell = New-Object -ComObject WScript.Shell
    foreach ($place in [Environment]::GetFolderPath('Programs'), [Environment]::GetFolderPath('Desktop')) {
        $link = $shell.CreateShortcut((Join-Path $place 'HS-Zitat.lnk'))
        $link.TargetPath = Join-Path $dir 'HS-Zitat.exe'
        $link.WorkingDirectory = $dir
        $link.Description = 'Quellen verwalten'
        $link.Save()
    }
    Write-Host ''
    Write-Host 'Fertig. Starte Word: Neben "Referenzen" gibt es den Reiter "HS-Zitat". Die App "HS-Zitat" liegt auf dem Desktop.' -ForegroundColor Green
} catch {
    Write-Host "Die Installation hat nicht geklappt: $_" -ForegroundColor Red
}
Read-Host 'Enter druecken zum Schliessen'
