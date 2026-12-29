# Eşlikçiler

Oyuncuya öğreticide ve oyun boyunca eşlik eden dört karakter, hareketleri ve diyalog balonları.

| Karakter | Görevi |
| --- | --- |
| Tombik (hamster) | Rehber. Alış, satış, ilan, marka, küçük zarar |
| Telaş (martı) | Haberler ve yeni takipçi |
| Hesna Hanım (kaplumbağa) | Büyük zarar, vergi, yardım, sezon sonu |
| Fiyaka (tilki) | Teklifler, fazla pahalı ilan |

## Kabuğa ekleme

`Yawa.App.asmdef` dosyasına `Yawa.Companions` ve `Yawa.Companions.Core` başvurularını, `AppShell` kurucusuna şu satırı ekle:

```csharp
companionLayer.Add(new Yawa.Companions.CompanionHost());
```

`CompanionHost`, `GameEvents.Raised` olayını kendisi dinler. Ürün adı ya da tutar söylemesi için ayrıntı verilebilir:

```csharp
host.Raise(CompanionEvent.BigLoss, new EventDetails().With(Slot.BoughtFor, 900).With(Slot.Price, 640));
```

Değeri verilmeyen kalıplar atlanır, oyuncu hiçbir zaman boş yer tutucu görmez.
`Overpriced`, `NotEnoughMoney`, `OfferReceived`, `GotFollower`, `BigLoss`, `NewsUp`, `NewsDown` ve
`SeasonEnding` için `GameEvents` içinde karşılık yoktur; bunlar yalnızca `Raise` ile çalışır.

## Öğretici

Kendiliğinden başlamaz: `host.Tutorial.Start()`. Kaldığı adımı `PlayerPrefs` içinde tutar.

- Işık tutulan öğelerin `name` değeri: `tutorial-item`, `tutorial-price`, `tutorial-customer`, `tutorial-news`,
  `tutorial-buy`, `tutorial-sell`, `tutorial-name`.
- `ItemPurchased`, `PriceConfirmed`, `ItemSold` ve `StallNamed` oyun olaylarından kendiliğinden gelir.
  `ItemPlaced` ve `NewsOpened` için kabuk `host.Tutorial.Notify(...)` çağırmalıdır.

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
cd Preview~/UnityCheck && dotnet build            # View'i Unity 2021.3 başvurularıyla derler
cd Preview~/Web && dotnet publish -c Release -o /tmp/pub && node pack.mjs /tmp/pub /tmp/onizleme
```

## Henüz doğrulanmayanlar

Kod Unity 6.7 düzenleyicisinde ya da telefonda çalıştırılmadı. `UnityCheck` yazım ve tür hatalarını yakalar ama
6.7'de derleneceğini kanıtlamaz. Cihazda bakılacaklar: `<alpha>` etiketiyle harf harf yazım, balon yerleşimi,
kare süresi.
