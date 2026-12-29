# Eşlikçiler

Oyuncuya öğreticide ve oyun boyunca eşlik eden dört karakter, hareketleri ve diyalog balonları.

| Karakter | Görevi |
| --- | --- |
| Tombik (hamster) | Rehber. Alış, satış, ilan, marka, küçük zarar |
| Telaş (martı) | Haberler ve yeni takipçi |
| Hesna Hanım (kaplumbağa) | Büyük zarar, vergi, yardım, sezon sonu |
| Fiyaka (tilki) | Teklifler, fazla pahalı ilan |

## Oyuna bağlantı

`AppShell`, eşlikçi katmanına tek bir `CompanionHost` ekler. Oyuncunun yaptıkları `GameEvents` üzerinden,
kendiliğinden olanlar (satış, zarar, vergi, haber, sezon) `IGameSession.NoticeRaised` üzerinden gelir.
Olayı ve söylenecek tutarı `Core/Dialogue/CompanionCues.cs` seçer: zarar toplam varlığın %5'ini aşarsa Hesna Hanım konuşur.

- Pencere açıkken eşlikçi bekler, sözünü pencere kapanınca söyler.
- Dokunulacak öğe alttaysa eşlikçi onun üstüne çıkar, yer yoksa saklanır (`CompanionPlacement`).
- `GotFollower`, `OfferReceived` ve `NotEnoughMoney` sözleri hazırdır ama oyunda bunları bildiren bir olay henüz yok.

## Öğretici

Yeni oyunda "Dükkânı aç" ile başlar, yarıda kalırsa sonraki açılışta aynı adımdan sürer, her an geçilebilir.
Adımlar: selam, depoda "Sat", "Tezgâha koy", pazara geçiş, toptancıdan alım, ilk satış, haber, sezon, kapanış.
İlk satış 60 saniyede olmazsa öğretici kutlama yapmadan sürer.

Işık tutulan öğelerin adları `Yawa.Shared.Contracts.TutorialTargets` içindedir; ekran öğesine bu adı vermek yeterlidir.

## Konuşma sıklığı

Hareket her olayda oynar, söz her olayda çıkmaz. Kendiliğinden gelen sözler oturumda en çok üç kez ve en az
60 saniye arayla söylenir. Metinler `Core/Dialogue/DialogueLibrary.cs` içindedir: balon başına en çok 12 kelime,
yer tutucuya ek getirilmez.

## Yapı

- `Core/`: Unity'ye bağlı olmayan çizim, animasyon ve diyalog. Karakterler resim değil, kodla çizilen ağlardır.
- `View/`: UI Toolkit katmanı.
- `Tests/EditMode/`: Unity Test Runner ve `dotnet test` ile çalışan sınamalar.
- `Preview~/`: Unity'nin yok saydığı araçlar.

```bash
cd Preview~/Tests && dotnet test                  # .NET 8 SDK yeterli
cd Preview~/UnityCheck && dotnet build            # eşlikçileri, ekranları ve kabuğu Unity 2021.3 başvurularıyla derler
cd Preview~/Web && dotnet publish -c Release -o /tmp/pub && node pack.mjs /tmp/pub /tmp/onizleme
```

## Henüz doğrulanmayanlar

Kod Unity 6.7 düzenleyicisinde ya da telefonda çalıştırılmadı. `UnityCheck` yazım ve tür hatalarını yakalar ama
6.7'de derleneceğini kanıtlamaz. Cihazda bakılacaklar: `<alpha>` etiketiyle harf harf yazım, balon yerleşimi,
kare süresi.
