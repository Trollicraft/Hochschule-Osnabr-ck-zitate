#!/bin/bash
# Fensterprüfung bei mehreren Anzeigegrößen; braucht /tmp/hst aus build.sh.
cd "$(dirname "$0")"; export LC_ALL=C.UTF-8
mcs -nowarn:414 -langversion:7 -lib:/tmp/hst -r:HSZitat.dll -r:System.Windows.Forms.dll -r:System.Drawing.dll -out:/tmp/hst/k.exe test/Clip.cs || exit 1
run() { xvfb-run -a -s "-screen 0 $3x24" mono /tmp/hst/k.exe /tmp/s.bib $1 $2 2>&1 | grep -v -e Gtk -e locale > /tmp/clip_$1.txt; }
rm -f /tmp/clip_*.txt
run 100 1 1366x728 & sleep 0.7; run 125klein 1.25 1366x728 & sleep 0.7; run 150klein 1.5 1366x728 & sleep 0.7; run 150 1.5 1920x1040 & sleep 0.7; run 200 2 1920x1040 & wait
head -${1:-14} /tmp/clip_*.txt
