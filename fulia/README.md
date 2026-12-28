# Fulia stand-up üretim motoru (ses modeli YOK, bilerek)
Three.js (r0.160) ile render edilen 3D stand-up videoları: sabit mekân (kırmızı tuğla kulüp sahnesi, pembe neon STAND-UP + küçük "fulia") ve sabit karakter Kerem.
- engine/head_ep3.js  : sahne + Kerem rig'i (saç, gözlük, sakal, hardal ceket, mikrofon, dudak senkronu, jestler)
- engine/tail_ep11.js : bölüm başına animasyon kuyruğu (SPECIAL: beat id -> kamera hedefi, MOOD_OVR, PUNCH). Yeni bölüm için kopyala/uyarla.
- engine/build_audio.py : script.py + ses parçalarından timeline.json, mix.wav, lip.json üretir (örnek: example_script.py). ses üretimi (TTS) bu repoda YOK; her oturum kendi sesini bulur/üretir.
- engine/shot.py, run.sh : headless Chrome (SwiftShader) ile kare kare render. window.renderFrame(i), window.renderStill(t), window.READY. ~3 fps, 2 CPU.
- engine/caps.py : altyazı katmanı (caps.txt, PNG)
- tools/subscribe_button_mk.py : jenerik abone butonu animasyonu (PNG kareleri)
- RUNBOOK.md, story_log.md : iş akışı kuralları ve kullanılmış hikâyeler
Not: Dosya yolları /tmp/work/... eski çalışma alanına göre; yeni ortamda uyarla. node_modules: `yarn add three@0.160` (veya npm).
