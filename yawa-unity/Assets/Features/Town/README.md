# Yaşayan çarşı

Kadir'in seçtiği görünüm: kuşbakışı bir mahalle. Her ürünün dükkânı var; kasalar arzı, kuyruk talebi gösterir. Sekmeler ayrı sayfa değil, mahallede bir yerdir: kamera oraya uçar.

| Klasör | İçinde |
| --- | --- |
| `Core/` | Modeller ve mahalle planı. Motordan bağımsız C#; renkler yalnızca `TownPalette.cs` içinde. |
| `Preview~/Web/` | Tarayıcıda oynanan sürüm. Kurallar, modeller, sözler ve sesler oyunun kendi C# kodudur. |

Yeni model: `Goods.cs`, `Buildings.cs`, `Landmarks.cs` ya da `Cast.cs` içine çizimi yaz, `TownModels.cs` listesine ekle. Testler her modelin çizildiğini ve üçgenlerin doğru yöne baktığını denetler.

Önizleme: `Preview~/Web/build.sh <hedef klasör>`, telefonda hızlı açılması için başına `AOT=1` yaz. `?atla` öğreticiyi geçer, `?seed=7` aynı pazarı açar.

Durum: modellerin Unity'deki çizimi ve ekranların bu görünüme geçişi henüz yok. Önizleme ilerlemeyi saklamaz.
