# Fulia stand-up üretim motoru (ses modeli YOK, bilerek)
Three.js (r0.160) ile render edilen 3D stand-up videoları: sabit mekân (kırmızı tuğla kulüp sahnesi, pembe neon STAND-UP + küçük "fulia") ve sabit karakter Kerem.
- Hızlı başlangıç: engine/tts_setup.md (kurulum + bölüm üretme komutları). Motor v2 ayrıntısı RUNBOOK.md sonunda.
- engine/head.js + tail.js: sahne, Kerem, animasyon, kamera. Bölüme özel her şey script.py içinde (örnek: example_script.py).
- engine/gen_tts.py, check_tts.py, gen_laughs.py, synth.py, build_audio.py: ses. caps.py: altyazı + hook. shot.py, render.sh, finish.sh: render ve birleştirme.
- engine/head_ep3.js, tail_ep11.js, run.sh: eski sürüm (arşiv).
- tools/subscribe_button_mk.py : jenerik abone butonu animasyonu (PNG kareleri)
- RUNBOOK.md, story_log.md : iş akışı kuralları ve kullanılmış hikâyeler
Not: v2 yolları görelidir; bölüm klasöründe çalıştırılır.
