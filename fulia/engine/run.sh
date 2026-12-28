#!/bin/bash
pkill -f shot.py; cd /tmp/work/ep11/site; pkill -f "http.server 8781"; (nohup python3 -m http.server 8781 >/dev/null 2>&1 &); sleep 2
cd /tmp/work/ep11; n=$(python3 -c "import json;print(int(json.load(open('site/timeline.json'))['dur']*30))"); h=$((n/2))
(python3 shot.py frames 0 $h frames > r0.log 2>&1 &); (python3 shot.py frames $h $n frames > r1.log 2>&1 &)
for i in $(seq 1 57); do sleep 10; [ $(ls frames | wc -l) -ge $n ] && break; done; echo $n; ls frames | wc -l
