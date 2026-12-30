# Not Defteri

Android için yapay zekâ destekli, gizlilik odaklı, tamamen çevrimdışı çalışan not uygulaması.
Kotlin, Jetpack Compose, tek kişilik kullanım, Türkçe ve İngilizce arayüz.

Uygulamanın **internet izni yoktur**. Sesin yazıya dökülmesi, komutların anlaşılması ve öneriler telefonda yapılır.

## Çalıştırma

Gerekenler: JDK 17 veya üstü, Android SDK 36, Android Studio'nun güncel bir sürümü.

1. Android Studio'da `not-defteri/` klasörünü aç (deponun kökünü değil).
2. Gradle eşitlemesi bitince `app` yapılandırmasını çalıştır.

Komut satırından:

```bash
cd not-defteri
./gradlew :app:installDebug                      # derle ve bağlı telefona kur
./gradlew :core:test :app:testDebugUnitTest      # birim testleri
./gradlew :app:connectedDebugAndroidTest         # akış testleri (cihaz ya da emülatör)
```

İlk derleme, konuşma modellerini (yaklaşık 75 MB) indirip APK'ya gömer. Bu yüzden **derleme** internet ister, **uygulama** istemez.

Hazır APK, GitHub'da Actions sekmesindeki son "Not Defteri" çalışmasının `not-defteri-apk` ekindedir. Bu bir deneme (debug) sürümüdür.

## Plan ve kapsam

| Alan | Durum |
| --- | --- |
| Biçimli not, otomatik kayıt, geri al/yinele, arama, klasör, etiket, renk, sabitleme, çöp kutusu | Var |
| Fotoğraf, dosya, çizim, ses, konum ve zaman damgası, PDF/metin içe aktarma, web sayfası kartı | Var |
| Yazıya dökme, konuşmacı ayırma, hedef konuşmacı seçimi, gürültü azaltma | Var, sadeleştirilmiş |
| Sesli ve yazılı komutlar (onay ve geri alma ile), öneriler, özet | Var, kural tabanlı |
| Hatırlatıcı, takvime ekleme, yapılacaklar, şablonlar, notlar arası bağlantı, paylaşım | Var |
| PIN ve biyometrik kilit, şifreleme, şifreli yedek, Markdown/PDF/TXT/JSON dışa aktarma, gizlilik paneli | Var |
| Widget, uygulama kısayolları | Var |
| Bulut eşitleme | Yalnızca arayüz (`SyncProvider`), kapalı |
| Sürüm geçmişi, tarayıcı eklentisi, grafik görünümü, tam web kırpıcı | Kapsam dışı |

## Dizin yapısı

```text
not-defteri/
├── core/                   Android'e bağlı olmayan saf Kotlin; JVM'de hızla test edilir
│   └── …/core/
│       ├── text/           biçimli metin modeli, düzenleme, Markdown
│       ├── nlu/            tarih, komut, kişi ve görev ayrıştırma
│       ├── ai/             öneri, otomatik etiket, özet
│       ├── audio/          ses özellikleri, konuşmacı ayırma, gürültü azaltma
│       ├── security/       parçalı AES-GCM, PIN özeti, yedek şifreleme
│       └── export/         dışa aktarma biçimleri
├── app/                    Android uygulaması
│   └── …/notdefteri/
│       ├── domain/         modeller, depo arayüzleri, kullanım senaryoları
│       ├── data/           Room + SQLCipher, dosyalar, anahtarlar, ayarlar
│       ├── speech/         mikrofon, Vosk, kayıt servisi, oynatıcı
│       ├── reminder/       alarm, bildirim, takvim
│       ├── export/         PDF, içe aktarma, yedek
│       ├── ui/             her ekran kendi klasöründe
│       ├── widget/         ana ekran widget'ı
│       └── di/             Hilt modülleri
├── licenses/               gömülü yazı tipinin lisansı
└── .ci/                    derleme hatası özeti ve emülatör betiği
```

Bağımlılık yönü: `ui → domain ← data`. `core` hiçbir katmanı bilmez.

## Kararlar

- **Konuşma tanıma: Vosk.** Kelime zamanlarını verir (konuşmacı ayırmak için şart), Türkçe ve İngilizce çevrimdışı modeli vardır. Android'in kendi tanıyıcısı cihazdan cihaza değişir ve sesi buluta gönderebilir.
- **Modeller APK'nın içinde.** İlk açılışta indirmek internet izni gerektirirdi. Karşılığı daha büyük bir APK'dır. İndirilen dosyaların SHA-256 değeri sabittir, değişmiş dosya derlemeyi durdurur.
- **Yapay zekâ kural tabanlı.** Tarih, komut ve öneriler dil kurallarıyla bulunur. Hızlı ve açıklanabilirdir, sonucu hep aynıdır. Özet, metindeki en önemli cümleleri seçer, yeni cümle yazmaz.
- **Konuşmacı ayırma.** Ses 1,5 saniyelik parçalara bölünür, benzer tınıdaki parçalar gruplanır. Hedef kişi kayıt sırasında düğmeyi basılı tutarak ya da kayıttan sonra seçilir.
- **Şifreleme.** Veritabanı SQLCipher ile, ekler AES-256-GCM ile şifrelenir. Anahtarları Android Keystore sarar. Kilitli notların metni ayrı bir anahtarla ikinci kez şifrelenir.
- **Kamera izni istenmez.** Fotoğrafı telefonun kendi kamera uygulaması çeker. Bu yüzden izin listesinde kamera yoktur.
- **Konum yalnızca koordinattır.** Adres çevirmek ağ isteği demektir.
- **Web sayfası indirilmez.** Bağlantı, başlık ve özet paylaşımdan ya da elle girilir.
- **Google yedeklemesi kapalı.** Keystore anahtarı yeni telefona taşınmaz, yedek açılamazdı. Taşımak için parolalı yedek vardır.
- **Alarm.** Tam zamanlı alarm izni yoksa hatırlatıcı yine çalar, birkaç dakika gecikebilir.
- **Widget not içeriği göstermez.** Ana ekranı kilitsiz herkes görebilir.
- **Komutlar** mevcut bir notu değiştirecekse onay ister ve hepsi geri alınabilir.

## Bilinen sınırlar

- Küçük Türkçe model gürültüde, şivede ve özel adlarda hata yapar. Üretici bu model için doğruluk oranı yayımlamıyor.
- Aynı anda konuşan kişiler ve birbirine çok benzeyen sesler ayrılamaz. Kısa sözler yanlış kişiye yazılabilir.
- Ses sıkıştırılmadan saklanır: saati yaklaşık 115 MB.
- Taranmış PDF'den metin çıkmaz (OCR yok).
- Kilitli notun başlığı, ekleri ve ses dökümü ikinci şifreleme katmanında değildir. Kilit ekranı bir arayüz engelidir, anahtarın kendisi PIN'den türetilmez.
- Unutulan PIN kurtarılamaz.
- Takvime eklenen etkinliği, takvim hesabının kendi uygulaması buluta eşitleyebilir.

## Sonraki adımlar

Uçtan uca şifreli eşitleme ve çakışma çözümü, sürüm geçmişi, sesin sıkıştırılması, OCR, isteğe bağlı büyük konuşma modeli.

## Lisanslar

Vosk ve modelleri Apache 2.0, SQLCipher Community BSD, PdfBox-Android Apache 2.0, Nunito OFL 1.1 (`licenses/`).
