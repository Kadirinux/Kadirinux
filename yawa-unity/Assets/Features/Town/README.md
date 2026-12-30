# Yaşayan çarşı

Kadir bu görünümü 30 Aralık 2026'da beğenmedi; oyunun arayüzü artık `Features/Feed`. Modeller (`Core/`) gönderi fotoğraflarında kullanılıyor, `View/` ise kullanılmıyor ve yeni ekranlar Unity'ye taşınınca silinecek.

Eski fikir: kuşbakışı bir mahalle. Her ürünün dükkânı var; kasalar arzı, kuyruk talebi gösterir. Sekmeler ayrı sayfa değil, mahallede bir yerdir: kamera oraya uçar.

| Klasör | İçinde |
| --- | --- |
| `Core/` | Modeller ve mahalle planı. Motordan bağımsız C#; renkler yalnızca `TownPalette.cs` içinde. |
| `View/` | Unity sahnesi: `TownView` yapıları, kalabalığı, malları, ışığı ve kamerayı çizer. |

Yeni model: `Goods.cs`, `Buildings.cs`, `Landmarks.cs` ya da `Cast.cs` içine çizimi yaz, `TownModels.cs` listesine ekle. Testler her modelin çizildiğini ve üçgenlerin doğru yöne baktığını denetler.

Durum: `TownView` Unity 2021.3 referanslarıyla derleniyor, Unity'de çalıştırılıp görülmedi.
