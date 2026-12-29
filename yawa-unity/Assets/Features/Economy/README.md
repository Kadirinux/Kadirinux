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
| Ürün kaynağı | Telefon, bilgisayar, altın ve arabanın kaynağı yok | Toptancı altı temel ürünü piyasanın %12 altına, günlük kotayla satar | Bu ürünler oyuna girsin |
| Alıcı | Yalnızca diğer tüccarlar | Halktan müşteriler de ilanlardan alır | Satış ve yeni para oluşsun |
| Sezon başı | Para 100, mal yok | Para 100, 5 elma, 5 ekmek | Pazar boşalmasın |
| İlan ücreti | Sabit 2 Yawa | Tutarın %2'si, en az 0,10; bakiye yetmezse eldeki kadar | 2 Yawa'lık ekmek satılabilsin, parasız kalan kilitlenmesin |
| İlan | Tek ürün, her fiyat | Çok adet; piyasanın 0,25 ile 3 katı arası | Eksi fiyat engellensin |
| Fiyat | Taban fiyata dönmüyor | Saatte farkın %6'sı kadar gerçek değere döner | Fiyat sınıra yapışmasın |
| Haber | Kıtlık fiyatı düşürüyor | Kıtlık ve ilgi artırır, bolluk ve ilgi kaybı düşürür; 48 saat sürer | Haber okuyarak kazanılabilsin |
| Marka | Tek ürün, üretim yok | Taban fiyatın %60'ına günlük üretim; en çok 3 marka, 20–500 Yawa | 2.000 Yawa'lık ücret geri kazanılsın |
| Vergi | İlk 10'un varlığının %1'i | Aynı, ilk 1.000 Yawa muaf | Altı tüccarlı pazarda yeni başlayan vergi ödemesin |
| Sıralama | Eski koleksiyonlar da sayılıyor | Yalnızca bu sezon alınanlar sayılır | Eski taç yeni sezonu kazandırmasın |
| Günlük sipariş | Yok | Günde en çok 3, piyasanın 1,25 katı ödül | Başlangıç hızlansın, günlük hedef olsun |
| Destek | Yok | Varlığı 25 Yawa'nın altına inene mal | Oyuncu iflas edip takılmasın |

Değişmeyenler: 100 Yawa başlangıç, 5.000 Yawa bakiyeyle 2.000 Yawa'ya marka, %5 telif, haftalık vergi,
30 günlük sezon, son 3 günde koleksiyon, taban fiyatlar ve 0,5 ile 5 kat fiyat sınırı.

Bütün sayılar `EconomyConfig` içindedir.

## Test

Unity'de Test Runner ile veya Unity olmadan (.NET 8 SDK):

```bash
dotnet test "Assets/Features/Economy/Tests~/Yawa.Economy.Tests.csproj"
```

`Tests~` klasörünü Unity yok sayar. Denge sayılarını değiştirince `SeasonBalanceTests` sonucuna bakın.
