#!/bin/bash
# Baut App und Add-in (dotnet SDK) und führt alle Tests mit mono aus. Ergebnis in /tmp/rel.
set -e
cd "$(dirname "$0")"; export LC_ALL=C.UTF-8 DOTNET_CLI_TELEMETRY_OPTOUT=1
rm -rf /tmp/rel /tmp/hst obj app/obj; dotnet build app/HS-Zitat.csproj -c Release -o /tmp/rel 2>&1 | grep -E 'error|warn|Elapsed' | sort -u
mkdir /tmp/hst; cp /tmp/rel/*.dll /tmp/hst/
G="-nowarn:414 -langversion:7 -lib:/tmp/hst -r:HSZitat.dll -r:System.Windows.Forms.dll -r:System.Drawing.dll -r:System.IO.Compression.dll"
mcs $G -out:/tmp/hst/e.exe test/EngineTest.cs && mono /tmp/hst/e.exe
mcs $G -out:/tmp/hst/b.exe test/FakeWord.cs test/BridgeTest.cs && mono /tmp/hst/b.exe
mcs $G -out:/tmp/hst/up.exe test/UpdateTest.cs && mono /tmp/hst/up.exe
mcs $G -out:/tmp/hst/u.exe test/Ui.cs && xvfb-run -a -s "-screen 0 1100x800x24" mono /tmp/hst/u.exe ${1:-/tmp/s.bib}
