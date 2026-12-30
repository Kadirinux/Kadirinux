# Yaşayan çarşı

Kadir'in seçtiği görünüm: kuşbakışı bir mahalle. Her ürünün dükkânı var; kasalar arzı, kuyruk talebi gösterir. Sekmeler ayrı sayfa değil, mahallede bir yerdir: kamera oraya uçar.

| Klasör | İçinde |
| --- | --- |
| `Core/` | Modeller ve mahalle planı. Motordan bağımsız C#; renkler yalnızca `TownPalette.cs` içinde. |
| `View/` | Unity sahnesi: `TownView` yapıları, kalabalığı, malları, ışığı ve kamerayı çizer. |
| `Preview~/Web/` | Tarayıcıda oynanan sürüm. Kurallar, modeller, sözler ve sesler oyunun kendi C# kodudur. |

Yeni model: `Goods.cs`, `Buildings.cs`, `Landmarks.cs` ya da `Cast.cs` içine çizimi yaz, `TownModels.cs` listesine ekle. Testler her modelin çizildiğini ve üçgenlerin doğru yöne baktığını denetler.

Önizleme: `Preview~/Web/build.sh <hedef klasör>`, telefonda hızlı açılması için başına `AOT=1` yaz. `?atla` öğreticiyi geçer, `?seed=7` aynı pazarı açar.

Durum: `TownView` Unity 2021.3 referanslarıyla derleniyor, Unity'de çalıştırılıp görülmedi. Henüz `GameBootstrap`'a bağlı değil; ekranlar yeni görünüme geçince bağlanacak. Işık ve gölge ayarı cihazda bakılarak yapılmalı. Önizleme ilerlemeyi yalnızca o tarayıcıda saklar.
