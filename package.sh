#!/bin/bash
# Baut die auslieferbare ZIP (dotnet SDK noetig).
set -e; cd "$(dirname "$0")"; export DOTNET_CLI_TELEMETRY_OPTOUT=1
P=dist/HS-Zitat; rm -rf dist; mkdir -p $P/setup
./build.sh
mkdir $P/setup/programm; cp /tmp/rel/*.dll /tmp/rel/HS-Zitat.exe /tmp/rel/HS-Zitat.exe.config $P/setup/programm/; rm $P/setup/programm/System.ValueTuple.dll; cp app/LIZENZ-PdfPig.txt $P/setup/programm/
python3 - "$P" <<'PY'
import sys
p=sys.argv[1]
def w(src,dst,bom=True): open(dst,'wb').write((b'\xef\xbb\xbf' if bom else b'')+open(src,encoding='utf-8').read().replace('\n','\r\n').encode('utf-8'))
w('setup.install.ps1',p+'/setup/install.ps1'); w('setup.uninstall.ps1',p+'/setup/uninstall.ps1'); w('anleitung.txt',p+'/Anleitung.txt')
for n,s in (('Installieren','install'),('Entfernen','uninstall')):
    open(f'{p}/{n}.cmd','wb').write(('@echo off\r\nif not exist "%%~dp0setup\\%s.ps1" (\r\n  echo Bitte zuerst die ZIP-Datei entpacken: Rechtsklick, Alle extrahieren.\r\n  pause\r\n  exit /b 1\r\n)\r\npowershell -NoProfile -ExecutionPolicy Bypass -File "%%~dp0setup\\%s.ps1"\r\n'%(s,s)).encode('ascii'))
PY
(cd dist && zip -qr HS-Zitat.zip HS-Zitat)
# Dateien fuer den Update-Ablageort
V=$(grep -oP 'CurrentVersion = "\K[^"]+' src/Updater.cs); mkdir -p dist/update; cp dist/HS-Zitat.zip dist/update/HS-Zitat-$V.zip
python3 -c "import json,hashlib,sys;v,n=sys.argv[1:];f='HS-Zitat-%s.zip'%v;json.dump({'Version':v,'File':f,'Sha256':hashlib.sha256(open('dist/update/'+f,'rb').read()).hexdigest(),'Notes':n},open('dist/update/version.json','w'),ensure_ascii=False)" "$V" "${NOTES:-}"
