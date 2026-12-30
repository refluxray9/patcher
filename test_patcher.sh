#!/bin/bash
# Patchertest auf dem gaming-pc in der SSH-Sitzung (niemand sieht die Fenster), eigener Ordner, danach wieder weg. Nur wenn dort kein FIFA laeuft. Bilder landen in bau/bilder
cd "$(dirname "$0")"; Z='C:\Spiele\FIFA12-Server\_tmp\bbgtest'; S="ssh -o BatchMode=yes gaming-pc"
$S 'tasklist' 2>/dev/null | grep -qiE '^(fifa|fifaconfig|fifawc10)\.exe' && { echo "Auf dem gaming-pc laeuft gerade ein FIFA, nichts gestartet."; exit 2; }
$S "(if exist $Z rmdir /s /q $Z) & mkdir $Z" 2>/dev/null
tar cf - --exclude=__pycache__ --exclude='wm2010.paket' -C ../.. $(cd ../..; ls fifa-online-server/*.py fifa-online-server/*.json fifa-online-server/*.der fifa-online-server/test_*.pem) fifa-online-server/client fifa-online-server/web fifa-online-server/wm2010 $(cd ../..; ls bringbackgaming/patcher/*.py bringbackgaming/patcher/*.cs bringbackgaming/patcher/*.txt bringbackgaming/patcher/*.ico bringbackgaming/patcher/*.manifest) | $S "tar xf - -C $Z" 2>/dev/null
$S "python -X utf8 $Z\\bringbackgaming\\patcher\\test_patcher.py" 2>&1 | grep -v 'post-quantum\|store now\|upgraded\|^\*\*'; f=${PIPESTATUS[0]}
mkdir -p bau/bilder; $S "tar cf - -C $Z\\bringbackgaming\\patcher\\test_bilder ." 2>/dev/null | tar xf - -C bau/bilder; $S "rmdir /s /q $Z" 2>/dev/null; exit $f
