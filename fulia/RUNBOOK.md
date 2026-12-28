# Fulia Stand-up: günlük üretim ve yayın talimatı

Kanal: Fulia. Sabit mekan (kırmızı tuğlalı stand-up kulübü) ve sabit karakter Kerem (kıvırcık saç, yuvarlak gözlük, sakal, hardal ceket). Her bölüm dikey (1080x1920) Shorts, 60-100 sn, sonunda seyirci kahkahası ve sakin alkış.

## Yazım kuralları (kullanıcının talebi, kesin)
- Kelime cimriliği yapma. Cümleler anlaşılır olacak kadar açık olsun: kurulum, kişilerin ne istediği ve esprinin neden çalıştığı net anlatılsın. Aşırı uzun da olmasın, konuşma diline uygun olsun.
- Yazdıktan sonra her cümleyi "tek başına anlaşılıyor mu?" diye oku. Çok kısa, komik olmayan diyalog bırakma. Bir fıkra en az 4-6 replik olsun.
- Çeşitlilik zorunlu: Temel ve Nasreddin Hoca fıkraları sadece arada, üst üste iki gün aynı karakter olmasın. Her gün web araması yap; farklı kaynak, farklı karakter (İncili Çavuş, Bektaşi dışı halk fıkraları, Laz/Karadenizli dışı kalıplara dikkat, modern günlük hayat, apartman, iş, okul, aile, teknoloji, seyahat, yemek vs.) kullan. Aynı hikâyeyi tekrarlama: /tmp/work/story_log.md dosyasına bak, yeni konu ekle. Dosya yoksa aşağıdaki "Kullanılan hikâyeler" listesini kullan.
- Yasak: nefret, ayrımcılık, siyaset, din, gerçek kişiler, cinsel içerik, şiddet. Telif: şarkı sözü, kitap alıntısı yok; halk fıkralarını kendi sözlerinle anlat.
- Rakamları yazıyla yaz (ör. "bin dokuz yüz seksen yedi"), TTS bozmasın.

## Kullanılan hikâyeler
Bölüm 1 iki deli (hastaneden kaçış), 2 nine anlatımı, 3 Nasreddin Hoca (göle maya, ye kürküm ye, kazan doğurdu), 4 Temel-Dursun (kayık deliği, hamsi), 5 Apartman toplantısı (yönetici, boş poşet), 6 Temel (ağaç dalı, falcı, ay-güneş), 7 Hoca (ahırdaki eşek, hırsız), 8 Hasan Amca-navigasyon + Ahmet (tatil zamanı).

## Üretim hattı (şablon: /tmp/work/ep7)
1. Yeni dizin: `cp -r` YAPMA (frames büyük). Şunları /tmp/work/epN içine kopyala: build_audio.py caps.py shot.py head_ep3.js tail_ep7.js gen.py script.py run.sh site/index.html ve `ln -s /tmp/work/site/node_modules epN/site/node_modules`. Sonra tüm dosyalarda `ep7` -> `epN` (sed), shot.py ve run.sh içindeki port 8773 -> benzersiz yeni port, tail_ep7.js -> tail_epN.js, index.html içinde stage_epN.js.
2. script.py: BEATS = [(id "b01".., kim "N"|"A"|"H", metin, sonraki kahkaha saniyesi)], N=Kerem anlatıcı (male-01), A ve H karakter sesleri (male-02, male-04). Son replik teşekkür/kapanış, kahkaha 6.6. Büyük kahkahalar punchline sonrası 2-3 sn.
3. tail_epN.js içindeki `SPECIAL` ve `MOOD_OVR` anahtarları beat id'leridir; yeni id'lere göre güncelle (punchline beat'lerine `PUNCH`).
4. Ses: `cd /tmp/work/epN; for k in 0 1; do nohup python3 gen.py $k 2 > gen_$k.log 2>&1 & done` ve ön planda bekle (10 sn'lik döngü, 10 dk'yı aşma, gerekirse çağrıyı tekrarla). raw/ içinde her beat için wav olacak. `grep score gen_*.log` en düşük skor 0.9 altındaysa metni değiştirip o beat'i yeniden üret.
5. `python3 build_audio.py` (timeline.json, mix.wav, lip.json), `cat head_ep3.js tail_epN.js > site/stage_epN.js`, `python3 caps.py`.
6. Render: `./run.sh` (iki süreç, ~3 kare/sn, süreci ön planda bekler, ~9.5 dk'da biter; kareler tamamlanana kadar `./run.sh` komutunu tekrarla, eksik kareleri atlar). ÖNEMLİ: arka plan süreçleri yanıt bitince ölür; her zaman ön planda bekle.
7. Birleştir: `ffmpeg -y -framerate 30 -i frames/f_%04d.jpg -f concat -safe 0 -i caps.txt -i mix.wav -filter_complex "[1:v]format=rgba[c];[0:v][c]overlay=0:0:shortest=0:eof_action=pass[v]" -map "[v]" -map 2:a -c:v libx264 -preset veryfast -crf 23 -maxrate 6M -bufsize 12M -pix_fmt yuv420p -c:a aac -b:a 192k -shortest -movflags +faststart "Stand-up N Baslik.mp4"`
8. Kontrol: ffprobe boyut 1080x1920, süre; volumedetect max_volume >= -3 dB ve mean -10..-16 dB; 4 kare çıkarıp bak (karakter, neon, altyazı); eksik kare yok. Sorun varsa düzelt; düzeltemiyorsan YAYINLAMA, sebebini raporla.

## Yayın
- Araçlar: Windsor.ai for Social Media (ToolSearch "windsor"). Hesaplar: Instagram ifuliai (id 17841439489378140), TikTok gazetez App (id _000cgFnHeWmnTeEDvNpOqrel59LutpzAAgo), YouTube kadiride065@gmail.com (id 257438).
- Genel link üret: `upload_files` (connector instagram, action upload_video, account 17841439489378140) çağır, dönen `curl -F 'file=@video.mp4' '<link>'` komutunu shell'de çalıştır, çıktıdaki `video_url` (connectors.windsor.ai) 30 dk geçerli.
- Instagram: `instagram_create_video_post` (caption: kısa, emojili, 4-5 hashtag, `is_ai_generated` true). TikTok: `tiktok_organic_create_video_post` (kısa caption + hashtag; "post id yok" normaldir).
- YouTube: Windsor adresi reddedilir; GitHub yolu çalışır: /home/claude/kadirinux (Kadirinux/Kadirinux) içinde tmp-upload dalına videoyu commit et ve force-push et, youtube_upload_video video_url=https://raw.githubusercontent.com/Kadirinux/Kadirinux/tmp-upload/epN.mp4 (public), sonra dalı ana dalın hash 9413ba8 commitine force-push ile sıfırla (dal silme 403). Klon yoksa add_repo (push) + git clone. Başlık/açıklama/etiket yine raporda ver.
- Rapor (kullanıcıya SendUserMessage ile): bölümün konusu, süre, hangi hesaplara yayınlandı, YouTube için hazır başlık+açıklama+etiket, hata varsa net olarak. Videoyu SendUserFile ile de gönder.
- story_log.md'ye bugünün konusunu ekle.

## Sınırlar (dürüst raporla)
Sesi dinleyemiyorsun; sadece Whisper skoru ve ses seviyesine güven. Bir adım başarısızsa yayınlamadan dur ve raporla.

## Süre kuralı (kullanıcı, 25 Aralık)
- TikTok'a 2 dakika (120 sn) ve üzeri videolar paylaşılmaz. Günlük videoları 120 sn altında üret (hedef 60-100 sn).

## Hikâye türü (kullanıcı, 25 Aralık)
- Bilindik, yaygın bilinen fıkra ve hikâyeleri tercih et (halkın tanıdığı klasik fıkralar). Web aramasıyla en bilinen hâlini bul, kendi sözlerinle anlat. Daha önce kullanılanları tekrarlama (story_log.md). Çeşitlilik kuralı geçerli: aynı karakter üst üste olmasın.

## YouTube metadata (kullanıcı, 26 Aralık)
- youtube_upload_video ile yükledikten SONRA youtube_update_video_details çağır (account 257438): başlığın sonunda #Shorts, açıklamada özet + CTA + yapay zekâ notu + hashtagler (#Shorts #Standup #Fıkra #Komedi #Fulia), tags listesi. 9. bölümde yüklemedeki açıklama/etiket görünür olmadı, bu yüzden ayrıca güncelle.

## YouTube oynatma listesi (kullanıcı, 26 Aralık)
- Her stand-up videosu YouTube'a yüklenince herkese açık "Fulia | Stand-up" oynatma listesine eklenmeli: youtube_add_video_to_playlist (account 257438, playlist_id PLIQr1mo4mkNE, video_id yüklenen video). Zaten ekliyse sorun değil. Listeye ekledikten sonra raporda belirt.
- YouTube (Windsor ucretsiz plan): gunde 1 yukleme limiti; 26 Aralik'ta limit dolu (Bir Basamak Eksik). Limit doluysa atla, raporda belirt. ep10 dosyasi /tmp/work/ep10/ep10_final.mp4

## BÜYÜME KURALLARI (26 Aralık araştırması; her yeni bölümde uygula)
Kaynak özeti: Shorts'ta dağıtımı belirleyen şey "izlendi vs kaydırıldı" oranı (hedef ≥%70) ve izlenme yüzdesi/tekrar izleme. Önce küçük kitleye test edilir; zayıfsa durur. İlk 3 sn her şeydir.
1. HOOK (ilk 3 sn): "Bugün X anlatayım" tarzı yavaş girişi KALDIR. Bölüm, en komik/merak uyandıran cümle ile açılır ("Hoca'ya sormuşlar: ..."), ilk kare yakın plan Kerem + üstte 3–6 kelimelik metin hook'u (ör. "Cemaat ne dedi?"). Konuşma hook'u 5–10 kelime.
2. SÜRE: hedef 45–70 sn, TEK fıkra/Short (4–6 replik kuralı korunur, gereksiz tekrar/boşluk kes). 100 sn'lik çift fıkra bölümleri yerine tek fıkra. Kahkaha aralarını kısalt (≤1.5 sn), konuşma arası nefes boşluklarını kırp.
3. LOOP/ÇIKIŞ: Uzun "Teşekkürler, iyi geceler, bir sonraki bölümde görüşürüz" kapanışı kısalsın (≤3 sn: "Abone ol, yarın yeni fıkra!") ya da son cümle ilk cümleye bağlansın. Kahkaha kuralı aynen sürer. Sondan hemen önce izleyiciyi tutan son vurucu cümle olsun.
4. TEMPO: her 3–5 sn'de kamera/plan değişimi (SPECIAL ile yakın plan/ geniş plan), altyazı daima açık (zaten var).
5. BAŞLIK: karakter adı + merak: "Nasreddin Hoca: Cemaat 'Biliyoruz' Deyince... #Shorts". Anahtar kelime (Nasreddin Hoca, Temel, fıkra) başta. Temel fıkraları en çok izlenen oldu (1051) → ünlü karakter adı başlıkta olsun.
6. AÇIKLAMA: ilk 2 satırda özet+anahtar kelime, sonda yorum sorusu ("Sence hangisi daha komik?"), sadece 3 hashtag (#Shorts #Fıkra #Standup), 8–12 etiket. Yapay zekâ notu kalsın.
7. YORUM: açıklamada ve videoda (altyazı/son kare) soru sor; kullanıcıya "sabitlenmiş yorum" önerisi raporda (API ile sabitlenemez).
8. NİŞ/TUTARLILIK: kanal teması = "Klasik fıkralar, stand-up sahnesinde Kerem". Aynı karakter ardışık gün yok kuralı + bilindik fıkra kuralı sürer. Günde 1 Short, aynı saatte.
9. ÖLÇÜM: her raporda YouTube Studio'dan "Viewed vs swiped away" ve ort. izlenme süresi için kullanıcıdan 48 saat sonra rakam iste (get_data'da varsa çek). Hook A/B: aynı hafta 3 farklı açılış stilini dene, en iyisini sabitle.
10. HAFTALIK DERLEME: haftanın 5–7 fıkrasından tek bir "Haftanın Stand-up'ı" uzun video (yatay veya dikey, 5–8 dk) → abone ve izlenme süresi için; kullanıcı onaylarsa.
11. POLİTİKA RİSKİ: YouTube "tekrarlı/şablon" AI içeriği para kazanmaktan çıkarıyor (Tem. 2026 netleştirme). Fıkra seçimi, anlatım, sahne düzeni ve açılışlar çeşitli olsun; birebir aynı kalıp 20 kez tekrarlanmasın (kamera, sahne ışığı, açılış cümlesi, kostüm aksesuarı varyasyonu).
12. YouTube upload günlük 1 (Windsor ücretsiz); limit doluysa atla, raporda belirt.

## KURAL GÜNCELLEMESİ (26 Aralık, kullanıcı): "Önceden belirlediğim kuralları unutabilirsin. En iyi şeyi yap."
Eski içerik kuralları ARTIK ZORUNLU DEĞİL: kahkahayla bitirme, 4–6 replik, bilindik fıkra şartı, aynı karakter ardışık gün yasağı, süre sınırı, Bölüm 3 ses/kelime kuralları. Hedef: YouTube'da en çok izlenme + abone. Karar kriteri = BÜYÜME KURALLARI + kanal verisi. Format/hikâye/süre/stil serbestçe seçilir ve denenir (A/B).
Değişmeyenler (teknik/platform): günde 1 Shorts, IG+TikTok+YouTube'a yayın, YouTube'a yükledikten sonra metadata + "Fulia | Stand-up" playlist (PLIQr1mo4mkNE), IG/TikTok'ta yapay zekâ etiketi, TikTok için ≥120 sn paylaşma (kullanıcı bunu sonradan istedi; Shorts hedefi zaten <70 sn).

## HAFTALIK DERLEME: "Haftanın Stand-up'ı" (her PAZAR, günlük görevle birlikte)
- İçerik: o haftanın (Pzt–Paz) en iyi 4–7 bölümü, mevcut mp4'lerden (/tmp/work/epN/ ve final dosyalar). İzlenme verisi varsa (get_data youtube, video bazlı) en çok izlenenleri öne al; yoksa en güçlüleri seç. Toplam 4–8 dk (3 dk üstü → normal video olarak sınıflanır; izlenme süresi ve abone için).
- Üretim: ffmpeg concat (1080x1920, aynı codec; yeniden kodla: libx264 crf 23, aac 192k). Her bölümün başına 1.5 sn başlık kartı (drawtext: "1) Fıkra adı") ve ilk kareye "Haftanın Stand-up'ı #N" metni; bölümler arası 0.3 sn geçiş. Bölümlerin yavaş girişi varsa kırpabilirsin (ilk 3 sn hook). Ses seviyesi loudnorm ile eşitle.
- Yayın: YouTube'a (public, normal video; #Shorts YOK) — başlık: "Haftanın Stand-up'ı #N: <en çekici 2 fıkra adı> | Fulia"; açıklamaya bölüm zaman damgaları (00:00 ...) + CTA + AI notu; playlist "Fulia | Stand-up" + mümkünse ayrı "Haftanın Stand-up'ı" listesi (yoksa kullanıcıya söyle). YouTube günlük 1 yükleme limiti nedeniyle PAZAR günü YouTube slotu derlemeye gider; o günkü yeni günlük Short sadece Instagram+TikTok'a gider ve dosyası ertesi gün (Pazartesi) YouTube'a yüklenmek üzere saklanır (kullanıcı isterse manuel). Limit sıfırlanması: Pasifik gece yarısı = ~11:00 İstanbul.
- TikTok/Instagram'a derleme gönderme (TikTok ≥120 sn kuralı + Reels yeni kitleye ≤3 dk); isterse en iyi 2–3 dk'lık kısa kesit paylaşılabilir.
- İlk derleme: 27 Aralık (Pazar), 21–27 Aralık bölümlerinden (ep7, 8, 9, 10 + o günün yeni bölümü).

## ANALİTİK (27 Aralık): Windsor get_data ile YouTube verisi çekilebiliyor
Her günlük görevde, yeni video üretmeden ÖNCE: get_data(connector youtube, accounts ["257438"], fields: video, video_title, views, engaged_views, average_view_duration, average_view_percentage, likes, comments, shares, subscribers_gained, estimated_minutes_watched; date_from = 14 gün önce, date_to = dün [bugünün tarihi "future" hatası verir]). 
Kıyas: ort. izlenme % (hedef ≥%50), engaged_views/views (vekil), abone/izlenme. "Viewed vs swiped away" API'de yok.
İlk bulgu: Temel "sağdan giderdim" (49 sn, tek fıkra) %62 ort. izlenme ile en iyi; 100 sn'lik videolar %22–25. → Tek fıkra, ~45–60 sn. Rapora "en iyi/en kötü video + ne öğrendik" 2 cümle ekle. Aboneyi artırmak için son 3 sn'de net abone çağrısı + kanal adı Fulia/Kerem vurgusu.

## ABONE İFADESİ KURALI (27 Aralık, kullanıcı) — önceki tüm "abone ol" çağrılarını GEÇERSİZ kılar
- Videoda konuşma, altyazı veya metin olarak "abone ol / abone olun / takip et" gibi ifade KULLANMA. Kapanışta sözlü abone çağrısı yok ("Abone ol, yarın yeni fıkra!" kaldırıldı).
- Sadece bir abone butonu görseli/animasyonu ekle: son 3–4 sn'de (veya videonun ortasında kısa) köşede küçük, kırmızı YouTube tarzı "Abone" butonu belirir, imleç tıklar, zil çalar (yalnızca görsel; altyazıya yazı eklenmez). Telif/marka riski için jenerik çiz (kendi çizimin: yuvarlak köşeli kırmızı buton + zil simgesi), YouTube logosu kullanma. Three.js sahnesine overlay (HTML/canvas katmanı) veya caps.txt overlay'ine ffmpeg ile ekle; alt güvenli alan: yatayda ortalı, altyazının üstünde.
- Açıklamadaki "abone ol/beğen" satırları da kaldır; sadece yorum sorusu kalsın.

## MOTOR v2 (28 Aralık; önceki "Üretim hattı" bölümünü geçersiz kılar)
- Akış ve komutlar: engine/tts_setup.md. Artık bölüm başına JS yazılmaz: her şey script.py içindeki HOOK, BEATS, LOOK (ışık renkleri) ve DIR (replik başına yer/şapka/mikrofon eli/jest/nesne/plan/yüz) ile yönetilir.
- Dosyalar: head.js (sahne, Kerem, şapkalar: kavuk/kasket/bere, toz, bloom + alan derinliği + vinyet), tail.js (animasyon + kamera), synth.py (seyirci sesi; eski depoda eksikti), render.sh (4 işçi, kaldığı yerden sürer), finish.sh (altyazı + hook + abone butonu + ses). Eski head_ep3.js / tail_ep11.js / run.sh yalnızca arşivdir.
- Seçenekler: jest = tail.js POSE anahtarları; plan = SH anahtarları; nesne = "rabbit", "bowl" (yeni nesne gerekirse tail.js'e ekle); swap=True mikrofonu el değiştirtir; "stool" jesti x=0.95'te tabureye yaslanır (mic="L" olmalı).
- Dudak: kelime zamanlarından harf bazlı ağız şekli x ses şiddeti (lip.json).
- Çeşitlilik: her gün LOOK renklerini, açılış planını, jest ve plan sırasını değiştir.
- Instagram create_video_post 60 sn'de zaman aşımı verebilir ama gönderi yine de yayınlanır (28 Aralık). TEKRAR GÖNDERME; önce get_data (instagram: media_id, media_caption, timestamp, bugün) ile kontrol et.
