#!/bin/sh
# Kareleri üretir ve PNG'ye çevirir: ./shoot.sh <hedef klasör> galeri|ilk|ileri|kayip [boy]
set -e
cd "$(dirname "$0")"
rm -f "$1"/*.bin "$1"/*.png
dotnet run -c Release -- "$@"
NODE_PATH=$(npm root -g) node render.cjs "$1" "${SCALE:-2}"
