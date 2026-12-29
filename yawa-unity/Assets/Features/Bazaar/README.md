# Çarşı

Oyuncu bir hayvan müşterinin karşısında düğmeyi basılı tutar, fiyat yükselir, yüz değişir. Gizli sınıra yakın bırakırsa **tam isabet**, aşarsa bir çay bardağı eksilir. Yedi gün boyunca üç kira ödenir.

| Klasör | Görevi |
| --- | --- |
| `Core/Rules` | Pazarlık, müşteriler, sezon, kayıt. Çizim bilmez. |
| `Core/Art` | Eşyalar, müşteriler, arka plan, yazı. Renkler yalnızca `Paint.cs` içinde. |
| `Core/Stage` | Dokunuş, efektler, müzik, ortak parçalar. |
| `Core/Scenes` | Ekranlar. |
| `View` | Unity köprüsü: `BazaarView` çizer ve dokunuşu iletir, `SaveFile` kaydeder. |
| `Preview~/Web` | Aynı oyunun tarayıcı sürümü. |
| `Preview~/Shots` | Yapay oyuncuyla oynayıp ekran görüntüsü çeker. |

`Core` Unity'yi bilmez. Dengeyi `Customers.cs`, `Catalog.cs` ve `Season.cs` belirler.

## Sınama

```bash
dotnet test Preview~/Tests            # kurallar, denge ve dokunarak baştan sona oyun
Preview~/Shots/shoot.sh /tmp/kareler ilk   # ilk | ileri | kayip | galeri
```

## Tarayıcı önizlemesi

```bash
Preview~/Web/build.sh <hedef klasör>          # hızlı derleme, yavaş oyun
AOT=1 Preview~/Web/build.sh <hedef klasör>    # yayın için; `dotnet workload install wasm-tools` ister
```

AOT derlemesinde bir kare yaklaşık 9 kat hızlı hesaplanır.

## Bilinen sınırlar

- Unity'de ve gerçek telefonda çalıştırılmadı.
- Sesler kodla üretilir, kulakla dinlenmedi.
- Denge yapay oyuncularla ölçüldü, insanlarla değil.
- Yazı biçimleri `Tools/FontBake` ile `GlyphData.cs` içine gömülür. Yeni bir harf gerekirse yeniden üretilir; eksik harfi testler yakalar.
