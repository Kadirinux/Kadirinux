# Türkçe TTS kurulumu (denendi, çalışıyor: 28 Aralık 2026)
Seçilen: **edge-tts, tr-TR-AhmetNeural** (Whisper "small" ile replik skorları 0.96-1.00). Model dosyası gerekmez, ağ gerekir.
```bash
python3 -m venv --system-site-packages v && . v/bin/activate
pip install edge-tts soundfile scipy faster-whisper playwright pillow numpy
yarn add three@0.160 @expo-google-fonts/poppins
```
- Bulut ortamında "certificate verify failed" çıkarsa: edge-tts yalnızca certifi kullanır. gen_tts.py, SSL_CERT_FILE değişkenindeki CA paketini kendisi yükler.
- Aynı anda en fazla 2 istek aç; fazlasında servis bağlantıyı kapatıyor.
## Sabit üç ses (gen_tts.py içindeki VOICES, değiştirme)
| Kim | Ayar |
|---|---|
| N Kerem | Ahmet, rate +7%, doğal ton |
| A ikinci karakter | Ahmet, rate +10%, pitch +8Hz, formant x1.13 (daha genç, ince) |
| H üçüncü karakter / Hoca | Ahmet, rate -1%, pitch -8Hz, formant x0.86 (yaşlı, kalın) |
Neden aynı kaynak: Kerem karakterleri kendisi canlandırıyor. en-US/AU/ko Multilingual erkek sesleri de denendi; Türkçe ekleri yutuyorlar (skor 0.95, "adamın" yerine "adam"), seçilmedi.
Yedek (denenmedi, adresleri erişilebilir): sherpa-onnx vits-piper-tr_TR-dfki-medium (GitHub releases), facebook MMS tur.
## Bölüm üretimi (boş bir EP klasöründe, E=<repo>/fulia/engine)
```bash
mkdir -p site && ln -s <node_modules> site/node_modules && ln -s <node_modules>/@expo-google-fonts/poppins site/fonts
export FULIA_FONTS=$PWD/site/fonts
# script.py yaz (örnek: engine/example_script.py: HOOK, BEATS, LOOK, DIR)
python $E/gen_tts.py; python $E/check_tts.py     # skor >= 0.9 olmalı
python $E/gen_laughs.py; python $E/build_audio.py; python $E/caps.py
python $E/../tools/subscribe_button_mk.py
bash $E/render.sh; bash $E/finish.sh cikti.mp4
```
Kontrol: `python $E/shot.py shots` (plan listesi), `python $E/shot.py still 1 10 20` (deneme kareleri; önce render.sh'deki gibi site/stage.js oluştur ve sunucuyu 8791'de aç).
