# Yawa ekonomisi

Oyunun ticaret kuralları. Unity'ye bağımlı olmayan saf C#'tır (C# 9, .NET Standard 2.1), bu yüzden
aynı kod telefonda botlarla da ileride sunucuda da çalışabilir.

## Kullanım

```csharp
SinglePlayerWorld world = SinglePlayerWorld.CreateNew("Kadir", seed: 123UL);
CommandResult result = world.Engine.BuyFromWholesaler(SinglePlayerWorld.PLAYER_ID, ProductIds.APPLE, 5);
if (!result.IsSuccess) { /* result.Error'a göre mesaj göster */ }
world.AdvanceHour();                                  // bir oyun saati
foreach (EconomyEvent item in world.Engine.DrainEvents()) { /* animasyon ve diyalog */ }
```

- Oyuncu hataları istisna değil `EconomyError` olarak döner.
- `Engine.State` kaydedilir, `SinglePlayerWorld.Load` ile geri yüklenir. Aynı kayıt aynı şekilde devam eder.
- Bir oyun saatinin gerçekte kaç saniye süreceğine arayüz karar verir.
- `ListingSold` olayındaki `Profit` eksiyse satış zararınadır.

## Kurallar

| Kural | Taslak | Şimdi | Neden |
| --- | --- | --- | --- |
| Ürün kaynağı | Telefon, bilgisayar, altın ve arabanın kaynağı yok | Toptancı her sabah her mal için piyasanın %78'i ile %110'u arasında yeni fiyat koyar, günlük kotayla satar | Bazı günler almamak doğru karar olsun |
| Alıcı | Yalnızca diğer tüccarlar | Halktan müşteriler de ilanlardan alır | Satış ve yeni para oluşsun |
| Sezon başı | Para 100, mal yok | Para 1.000, 5 elma, 5 ekmek | Pazar boşalmasın |
| İlan ücreti | Sabit 2 Yawa | Tutarın %2'si, en az 1; bakiye yetmezse eldeki kadar | Ucuz mal satılabilsin, parasız kalan kilitlenmesin |
| İlan | Tek ürün, her fiyat | Çok adet; piyasanın 0,25 ile 3 katı arası | Eksi fiyat engellensin |
| Fiyat | Taban fiyata dönmüyor | Saatte farkın %6'sı kadar gerçek değere döner | Fiyat sınıra yapışmasın |
| Para | Kuruşlu | Bütün tutarlar 10 katına çıktı ve tam sayı; `Money.Round` kuruşu gerçekten atar | Ekranda görülen tutar kasadaki tutarla aynı olsun |
| Haber | Kıtlık fiyatı düşürüyor | Kıtlık ve ilgi artırır, bolluk ve ilgi kaybı düşürür; etki %20–50, 48 saat sürer | Haber okuyarak kazanılabilsin |
| Söylenti | Yok | Haberden 24 saat önce duyulur. Malı bilen kasabalı söylerse %85, kaynağı belirsizse %50 çıkar | Risk okunabilsin, ezber kazanmasın |
| Depo | Sınırsız | 50 yer; her açılan bina 10 yer ekler. Elma ve ekmek 1, araba 10 yer kaplar, tezgâhtaki mal da sayılır | Neyi tutacağını seçmek gereksin |
| Marka | Tek ürün, üretim yok | Taban fiyatın %60'ına günlük üretim; en çok 3 marka, 200–5.000 Yawa | 20.000 Yawa'lık ücret geri kazanılsın |
| Vergi | İlk 10'un varlığının %1'i | Aynı, ilk 10.000 Yawa muaf | Altı tüccarlı pazarda yeni başlayan vergi ödemesin |
| Sıralama | Servete göre | Sevgi puanı: varlığın onda biri, bağışlanan malın değerinin onda üçü, teslim edilen siparişin onda biri. Bağış ve sipariş puanı sezon başında sıfırlanır | Bağış yapan sonuncu kalmasın |
| Günlük sipariş | Yok | Günde en çok 3, piyasanın 1,2 katı ödül | Başlangıç hızlansın, günlük hedef olsun |
| Teklif | Tablosu var, ekranı yok | İlan fiyatının en az yarısı; 24 saatte düşer; para kabul anında çekilir | Pazarlık tüccarlar arasında olsun, bakiye kilitlenmesin |
| Yorum | Tablosu var, ekranı yok | 140 harf, ziyaretçi başına ilanda 3; botlar gerçekten kabul edecekleri son fiyatı söyler | Sormak işe yarasın |
| Takip | Etkisi yok | Takipçi tezgâha iki kat sık teklif verir; takip edilenin ucuz ilanı haber verilir | Takipçi kazanmanın karşılığı olsun |
| Hayaller | Yok | Yedi yer, aynı anda ikisi açık. Her yer mal vererek değil ticaret yaparak açılır (`Deed`): fırın 3 ekmek satışı, manav elmadan 100 Yawa kâr, santral 2 telefon satışı, okul 5 sipariş, belediye 3 pazarlık, garaj 1 araba satışı ve 4.000 Yawa kâr, meydan hepsinden birer parça. Sezon sonunda silinmez | Kadir: "Kasabanın bir amacı olmalı. Ve açmak başka türlü olmalı." |
| Yerlerin işi | Yok | Açılan yer oyun gününde bir kez oyuncunun seçtiği işi yapar (`PlaceWork`), kullanılmayan hak birikmez: fırın 8 ekmek, manav 6 ekmeğe 3 elma, santral seçilen malı %12 ucuza, okul müşterinin %30'una öncelik, belediye seçilen malın günü (+%20), garaj 10 yerlik malı köyde %10 fazlasına, meydan bütün haklar ikişer | Açılan yer yeni bir karar getirsin, kendiliğinden işleyen gizli bir sayı olmasın |
| Devam dilekleri | Yok | Açılan yerin sahibi ertesi oyun günü yeni bir şey ister (`Chapters`). Ödülü öykü ve sevgi puanı, depo ya da kota değil | Açılan binalar yaşamaya devam etsin |
| Oyun kapalıyken | Yok | 10 dakikadan uzun yoklukta tezgâha müşteri uğrar; 8 saatte bir oyun günlük müşteriye ulaşır ve durur. Hak oyun gününde bir kez yenilenir. Fiyat, haber, vergi ve sezon ilerlemez | Dönmek ödül olsun, yokluk ceza olmasın, cihaz saatiyle para basılamasın |
| Yan oyun | Yok | Günlük ödül varlığın %4'ü, 50 ile 1.500 Yawa arası | Ticaretin önüne geçmesin |
| Destek | Yok | Varlığı 250 Yawa'nın altına inene mal | Oyuncu iflas edip takılmasın |

Taslaktan (10 katına çevrilerek) korunanlar: 1.000 Yawa başlangıç, 20.000 Yawa'ya marka, %5 telif,
haftalık vergi, 30 günlük sezon, son 3 günde koleksiyon, taban fiyatlar ve 0,5 ile 5 kat fiyat sınırı.
Marka için gereken bakiye 40.000: ticaret zorlaştığı için eski 50.000 sınırına çoğu oyuncu ulaşamıyordu.

Bütün sayılar `EconomyConfig` içindedir.

## Test

Unity'de Test Runner ile veya Unity olmadan (.NET 8 SDK):

```bash
dotnet test "Assets/Features/Economy/Tests~/Yawa.Economy.Tests.csproj"
```

`Tests~` klasörünü Unity yok sayar. Denge sayılarını değiştirince `SeasonBalanceTests` sonucuna bakın.

### Dört oyuncu tarzı

`StrategyTests` aynı 24 tohumda dört oyuncuyu 25 gün oynatır. Eski kuralların sütunu 10 katına çevrildi.

| Oyuncu | Eski varlık | Yeni varlık | Eski sıra | Yeni sıra |
| --- | --- | --- | --- | --- |
| Ezbere alıp satan | 129.149 | 52.712 | 1,3 | 2,7 |
| Söylentiyi izleyen | 123.891 | 97.257 | 1,5 | 1,2 |
| Pazarlık yapıp yedi yeri açan, işlerini kullanmayan | yok | 62.074 | yok | 2,3 |
| Aynısı, yerlerin işini her gün kullanan | yok | 150.679 | yok | 1,0 |

Varlık ortanca, sıra ortalamadır. Oynatanlar bot, gerçek oyuncuyla sınanmadı.
