#!/bin/sh
# Önizlemeyi kurulabilir APK yapar: ./build.sh <derlenmiş web klasörü> <android-all.jar> <npm klasörü> <çıkan.apk>
# Gerekenler: aapt2, zipalign, apksigner, dalvik-exchange (Ubuntu paketleri) ve JDK.
# npm klasöründe three@0.180.0 ve @fontsource/rubik bulunur. İmza: YAWA_KEYSTORE ve YAWA_KEY_PASS ortam değişkenleri;
# ikisi de repoya girmez. Aynı anahtar kullanılmazsa telefon güncellemeyi kabul etmez.
set -eu
web="$1"; framework="$2"; modules="$3"; out="$4"
: "${YAWA_KEYSTORE:?imza dosyası gerekli}" "${YAWA_KEY_PASS:?imza parolası gerekli}"
here="$(cd "$(dirname "$0")" && pwd)"
code="${VERSION_CODE:-1}"; name="${VERSION_NAME:-0.1}"
work="$(mktemp -d)"; trap 'rm -rf "$work"' EXIT
game="$work/assets/game"; mkdir -p "$game/fonts" "$work/classes"

cp "$web"/* "$game/"
cp "$modules/three/build/three.module.min.js" "$modules/three/build/three.core.min.js" "$game/"
for weight in 400 500 700 800; do
  for set in latin latin-ext; do cp "$modules/@fontsource/rubik/files/rubik-$set-$weight-normal.woff2" "$game/fonts/"; done
  # Türkçe'nin ğ, ı, İ, ş harfleri latin-ext dosyasındadır.
  cat >> "$game/fonts.css" <<CSS
@font-face{font-family:Rubik;font-weight:$weight;src:url(fonts/rubik-latin-ext-$weight-normal.woff2);unicode-range:U+0100-02BA,U+1E00-1E9F,U+20A0-20C0}
@font-face{font-family:Rubik;font-weight:$weight;src:url(fonts/rubik-latin-$weight-normal.woff2);unicode-range:U+0000-00FF,U+0131,U+0152-0153,U+2000-206F,U+20AC,U+2122,U+2191,U+2193,U+2212}
CSS
done
cat "$modules/three/LICENSE" "$modules/@fontsource/rubik/LICENSE" > "$game/LICENSES.txt"
# Uygulamanın internet izni yok; dışarıdan gelen iki adres paketteki dosyalara döner.
sed -i -e 's#https://fonts.googleapis.com/css2[^"]*#fonts.css#' -e 's#https://cdn.jsdelivr.net/npm/three@[^"]*#./three.module.min.js#' "$game/index.html"
if grep -Eq '(src|href)="https?://|"three":"https' "$game/index.html"; then echo "index.html hâlâ dışarıya bağlı" >&2; exit 1; fi

aapt2 compile --dir "$here/res" -o "$work/res.zip"
aapt2 link -I "$framework" --manifest "$here/AndroidManifest.xml" -A "$work/assets" \
  --min-sdk-version 26 --target-sdk-version 34 --version-code "$code" --version-name "$name" -o "$work/app.apk" "$work/res.zip"
javac --release 8 -Xlint:-options -cp "$framework" -d "$work/classes" $(find "$here/src" -name '*.java')
dalvik-exchange --dex --min-sdk-version=26 --output="$work/classes.dex" "$work/classes"
(cd "$work" && zip -q app.apk classes.dex)
zipalign -f 4 "$work/app.apk" "$work/aligned.apk"
apksigner sign --ks "$YAWA_KEYSTORE" --ks-pass env:YAWA_KEY_PASS --min-sdk-version 26 --out "$out" "$work/aligned.apk"
rm -f "$out.idsig"
apksigner verify --min-sdk-version 26 "$out"
