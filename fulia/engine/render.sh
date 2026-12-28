#!/bin/bash
# EP klasöründe çalıştır: bash <engine>/render.sh  (eksik kareleri tamamlar; 4 işçi)
E=$(cd "$(dirname "$0")" && pwd); export PORT=${PORT:-8791}; N=${N:-4}
cat $E/head.js $E/tail.js > site/stage.js; cp $E/index.html site/
curl -s -o /dev/null http://127.0.0.1:$PORT/ || { (cd site; nohup python3 -m http.server $PORT >/dev/null 2>&1 &); sleep 1; }
for k in $(seq 0 $((N-1))); do python $E/shot.py frames $k $N > r$k.log 2>&1 & done; wait; tail -qn1 r?.log; ls frames | wc -l
