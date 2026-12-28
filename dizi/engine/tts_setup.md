# Sabit karakter sesleri ve üretim hattı
Ses kaynağı edge-tts (ağ gerekir). Ayarlar `gen_tts.py` içindeki VOICES'ta; DEĞİŞTİRME.

| Karakter | Ses | Hız | Perde | Formant | Ek |
|---|---|---|---|---|---|
| Nusret | tr-TR-AhmetNeural | +15% | +12Hz | 0.95 | |
| Cemil | tr-TR-AhmetNeural | -4% | -14Hz | 0.82 | çok kalın, düz |
| Mert | tr-TR-AhmetNeural | +13% | +16Hz | 1.17 | genç, ince |
| Sabiha | tr-TR-EmelNeural | -8% | -22Hz | 0.88 | hafif titreme |
| Feraye (henüz kullanılmadı) | tr-TR-EmelNeural | +12% | 0 | 1.0 | |
| Deniz (henüz kullanılmadı) | en-US-AvaMultilingualNeural | +4% | 0 | 1.0 | tek uzun cümlede doğru; kısa repliklerde mutlaka ölç |

Ölçüm (1. bölüm, wespeaker konuşmacı modeli): aynı karakter 0.81-0.95, farklı karakterler 0.21-0.46.
- en-US-Brian çok dilli sesi Mert için denendi: uzun cümlede iyi, KISA repliklerde İngilizce okuyor ("Sabia Teizi"). Kullanma.
- en-AU-William ve ko-KR-Hyunsu zaman aşımına uğradı.
- Whisper sayıları rakamla yazar (on dört -> 14), "altın üye"yi "6 Nüye" duyar; bu replikler düşük skor alsa da sorun değildir.

## Bölüm üretimi (E=dizi/engine, B=bölüm klasörünün tam yolu, W=depo dışında çalışma klasörü)
```bash
pip install edge-tts soundfile scipy faster-whisper kaldi-native-fbank
cd $W && mkdir -p npm && (cd npm && npm init -y && npm i @expo-google-fonts/poppins @expo-google-fonts/caveat)
python $E/gen_tts.py $B $W && python $E/check_tts.py $B $W [wespeaker.onnx]   # Wespeaker/wespeaker-voxceleb-resnet34-LM (Hugging Face)
python $E/gen_laughs.py $W && python $E/build_audio.py $B $W                  # mix.wav + timeline.json
node $E/render.mjs $B $W still 1 10 20                                        # deneme kareleri: W/still
node $E/render.mjs $B $W all 4                                                # kareler: W/fr (kaldığı yerden sürer, dir.js değiştiyse fr'yi sil)
(cd $W && FULIA_FONTS=$W/npm/node_modules/@expo-google-fonts/poppins python <fulia-pipeline dalı>/fulia/tools/subscribe_button_mk.py)
bash $E/finish.sh $W cikti.mp4
```
- Her bölümün klasöründe: `senaryo.md`, `script.py` (LINES + SFX), `dir.js` (plan listesi, oyuncu hareketleri, eşyalar).
- `chars.js`: 6 karakterin tamamı (görünüşleri değiştirme). `cat.js`: Paşa + zarf. `sets.js`: çizilmiş mekânlar giriş ve Sabiha'nın dairesi. Karaca salonu, bodrum ve teras HENÜZ ÇİZİLMEDİ.
- Pozlar POSE, yüzler MOOD tablosunda (`stage.js`).
