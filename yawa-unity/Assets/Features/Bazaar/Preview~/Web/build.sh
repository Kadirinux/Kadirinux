#!/bin/sh
# Oynanabilir önizlemeyi derler ve tek klasöre toplar: [AOT=1] ./build.sh <hedef klasör>
set -e
target="$1"
cd "$(dirname "$0")"
if [ -n "$AOT" ]; then
  # Yarım kalmış eski çıktı, önceden derlenen dosyalarla karışmasın.
  rm -rf obj bin
  dotnet publish -c Release -o obj/publish -p:RunAOTCompilation=true -p:WasmStripILAfterAOT=true
else
  dotnet publish -c Release -o obj/publish
fi
node pack.mjs obj/publish "$target"
