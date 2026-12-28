#!/bin/bash
# finish.sh <çalışma klasörü> <çıktı.mp4>  (fr/*.jpg + mix.wav + f/s_*.png abone butonu)
set -e; cd "$1"; D=$(python3 -c "import json;print(json.load(open('timeline.json'))['dur'])"); B=$(python3 -c "print(round($D-3.97,3))")
ffmpeg -v error -y -framerate 30 -i fr/%05d.jpg -framerate 30 -itsoffset $B -i f/s_%03d.png -i mix.wav -filter_complex "[1:v]scale=440:-1[b];[0:v][b]overlay=24:190:eof_action=pass,format=yuv420p[v]" -map "[v]" -map 2:a -t $D -r 30 -c:v libx264 -preset medium -crf 19 -maxrate 6500k -bufsize 13M -c:a aac -b:a 192k -movflags +faststart "$2"
ffprobe -v error -show_entries stream=codec_name,width,height,r_frame_rate,duration -show_entries format=duration,size -of compact "$2"; ffmpeg -hide_banner -i "$2" -af volumedetect -f null - 2>&1 | grep -E 'mean_v|max_v'
