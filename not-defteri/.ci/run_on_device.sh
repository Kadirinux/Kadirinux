#!/usr/bin/env bash
# Uygulamayı bağlı cihaza kurar, akış testlerini Türkçe arayüzde çalıştırır ve ekran görüntülerini çeker.
set -uo pipefail
app=com.kadirinux.notdefteri
adb install -r app/build/outputs/apk/debug/app-debug.apk || exit 1
adb install -r app/build/outputs/apk/androidTest/debug/app-debug-androidTest.apk || exit 1
adb shell cmd locale set-app-locales "$app" --locales tr
adb logcat -c
adb shell am instrument -w -r "$app.test/androidx.test.runner.AndroidJUnitRunner" | tee instrument.log
adb pull "/sdcard/Android/data/$app/files/screenshots" screenshots
adb logcat -d -b crash > crash.log
# "am instrument" başarısız testte de 0 döndürür; sonucu çıktıdan okumak gerekir.
if ! grep -q "^OK (" instrument.log; then
  python3 .ci/annotate_failure.py --device instrument.log crash.log
  exit 1
fi
