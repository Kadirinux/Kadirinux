# Yawa Dünyası (Unity)

Müşterinin yüzünü oku, düğmeyi basılı tut, sınırına gelmeden bırak. Yedi günlük bir çarşı pazarlığı oyunu.

> **Durum:** Uygulama artık [`Assets/Features/Bazaar`](Assets/Features/Bazaar/README.md) içindeki pazarlık oyununu açar. Eski al-sat ekranları kodda duruyor ama açılmıyor. Oyun henüz Unity'de açılıp denenmedi. Bkz. [Neler doğrulandı](#neler-doğrulandı).

## Kurulum

1. [Unity Hub](https://unity.com/download) ile **6000.7.1f1** (Unity 6.7 LTS) sürümünü kur. Kurarken **Android Build Support** ile altındaki **OpenJDK** ve **Android SDK & NDK Tools** kutularını işaretle.
2. Unity Hub'da **Add > Add project from disk** ile `yawa-unity` klasörünü aç.
3. Menüden **Yawa > Projeyi Hazırla** komutunu bir kez çalıştır. Sahne, panel ayarları ve Android ayarları oluşur.
4. `Assets/App/Main.unity` sahnesini aç ve Play'e bas. Game penceresinde dikey bir çözünürlük seç.

## APK derleme

**Bilgisayarda:** **Yawa > Android APK Derle**. Paket `Builds/Android/yawa.apk` olur.

**Komut satırında:**

```bash
Unity -batchmode -quit -projectPath yawa-unity -buildTarget Android \
  -executeMethod Yawa.Editor.AndroidBuild.Build -logFile -
```

**GitHub'da:** [`yawa-unity.yml`](../.github/workflows/yawa-unity.yml) her gönderimde testleri çalıştırır. Aşağıdaki üç sır eklenince APK'yı da derler ve çalışma sayfasına `yawa-apk` adıyla koyar.

1. Unity Hub'da hesabına gir, **Preferences > Licenses > Add > Get a free personal license** ile lisans al.
2. Lisans dosyasını bul. Windows: `C:\ProgramData\Unity\Unity_lic.ulf`, Mac: `/Library/Application Support/Unity/Unity_lic.ulf`.
3. Depoda **Settings > Secrets and variables > Actions** altında şunları ekle:

| Sır | İçeriği |
| --- | --- |
| `UNITY_LICENSE` | `.ulf` dosyasının tamamı |
| `UNITY_EMAIL` | Unity hesabının e-postası |
| `UNITY_PASSWORD` | Unity hesabının şifresi |

### Yayın imzası

İmza bilgisi verilmezse paket hata ayıklama imzasıyla çıkar: telefona kurulur, Play'e yüklenemez. Yayın için `YAWA_KEYSTORE_PATH`, `YAWA_KEYSTORE_PASSWORD`, `YAWA_KEY_ALIAS` ve `YAWA_KEY_PASSWORD` ortam değişkenlerini ver. Anahtar dosyasını repoya koyma.

## Testler

Unity gerekmez, .NET 8 yeter:

```bash
dotnet test yawa-unity/Tools/UnitTests
dotnet test yawa-unity/Assets/Features/Economy/Tests~/Yawa.Economy.Tests.csproj
dotnet test yawa-unity/Assets/Features/Feedback/Preview~/Tests
dotnet test yawa-unity/Assets/Features/Bazaar/Preview~/Tests
```

Aynı testler Unity'de **Window > General > Test Runner > EditMode** altındadır.

## Yapı

| Klasör | Görevi |
| --- | --- |
| `Assets/Shared` | Motordan bağımsız sözleşmeler, yazı ve para biçimi, renk paleti, ürün çizimleri |
| `Assets/Core` | Tema, ortak arayüz parçaları, oyun olayları |
| `Assets/Features/*` | Her ekran kendi klasöründe ve kendi assembly'sinde |
| `Assets/Features/Bazaar` | Pazarlık oyunu: kurallar, çizimler, sahneler ve tarayıcı önizlemesi |
| `Assets/Features/Economy` | Ekonomi kuralları ve botlar, motordan bağımsız |
| `Assets/Features/Feedback` | Aksiyon animasyonları, kodla üretilen sesler, titreşim |
| `Assets/Session` | Ekonomiyi ekranlara bağlar, oyun saatini işletir, ilerlemeyi kaydeder |
| `Assets/App` | Açılış, ekran geçişleri, ekonominin bağlandığı yer |
| `Assets/Editor` | Proje hazırlama ve Android derleme |

Ekranlar oyunla yalnızca `IGameSession` üzerinden konuşur. Renk değiştirmek için `Palette.cs` ve `YawaTheme.uss` birlikte güncellenir, ayrışırlarsa test kırılır.

### Taslaktaki ekranların karşılığı

| Flutter taslağı | Unity | Fark |
| --- | --- | --- |
| Giriş | `Features/Welcome` | Hesapsız başlanır, hesap çevrimiçi sürümle gelir |
| Pano | `Features/Shop` | Test düğmeleri taşınmadı |
| Piyasa | `Features/Market` | Grafik rastgele değil, gerçek geçmişi çizer |
| Portföy | `Features/Storage` | Satışta kâr ve zarar önceden yazılır |
| Sezon | `Features/Season` | Tüccar takip etme eklendi |
| Yok | `Features/Settings` | Ses, titreşim ve hareketli efektler ayrı ayrı kapatılır |

## Oyun saati ve kayıt

Oyun açıkken 10 saniye bir oyun saatidir: gün 4 dakika, sezon yaklaşık 2 saat sürer. Oyun kapalıyken pazar durur. Hız `EconomyGameSession.RealTimePerHour` ile değişir.

İlerleme, uygulama arka plana geçince telefona kaydedilir. Okunamayan kayıt silinmez, `.bozuk` uzantısıyla kenara konur ve yeni oyun başlar.

## Sunucu bağlantısı

Bu projede hiçbir Firebase veya Supabase bağlantısı yoktur. Yeni proje açılınca adresi ve istemci anahtarı koda yazılmadan, derleme sırasında ortam değişkeninden verilecek.

## Neler doğrulandı

| Konu | Durum |
| --- | --- |
| Motordan bağımsız kod | Birim testleri geçiyor (ekonomi, oturum, kayıt dosyası dahil) |
| Unity'ye bağlı C# kodu | Eski Unity 2021.3 referansları ve elle yazılmış taslak tanımlarla derlendi. Bu, 6.7'de derleneceğini **kanıtlamaz** |
| Ürün çizimleri ve aksiyon animasyonları | Oyunun C# kodu tarayıcıda çalıştırılıp bakıldı |
| Ekranların görünüşü, Unity'de açılış, telefonda kayıt, APK | **Doğrulanmadı**, Unity lisansı gerekiyor |

Kararlar ve gerekçeleri: [docs/kararlar.md](docs/kararlar.md)
