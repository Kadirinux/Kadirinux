# Arayüz kuralları

30 Aralık 2026. Kadir, tarayıcı sürümünün düzenini ve oynanışını beğendi; renk, düğme, şekil ve boyutların ise araştırılan oyun kurallarına uymasını istedi. Bu sayfa o kuralları ve oyundaki karşılıklarını tutar. Değerler `Features/Feed/Preview~/Web/style.css` içinde; Unity'ye taşınırken aynı adlarla USS'e geçer.

| Kural | Kaynak | Oyunda |
| --- | --- | --- |
| Asıl düğme diğerlerinden renk, boyut ve yerle ayrılır | [GameAnalytics](https://www.gameanalytics.com/blog/how-to-make-your-game-ui-shine-and-increase-conversions) | Al, ver, onayla: yeşil, 56-58 px. Yanındaki ikinci düğme krem renkli ve 48 px |
| Olumlu işte yeşil, kırmızı yalnızca olumsuzda | [GameAnalytics](https://www.gameanalytics.com/blog/how-to-make-your-game-ui-shine-and-increase-conversions) | Para kazandıran iş (Sat) altın sarısı, para harcatan iş (Al) yeşil. Tentedeki kırmızı düğmede kullanılmaz |
| Düğmeye ışık ve gölgeyle derinlik ver, basılı hâli görünsün | [Roblox](https://create.roblox.com/docs/production/game-design/ui-ux-design) | 5 px koyu taban, 3 px açık üst çizgi. Basınca 4 px iner ve 0,97'ye küçülür |
| Canlı renk önemli şeye, sönük renk önemsize | [Roblox](https://create.roblox.com/docs/production/game-design/ui-ux-design) | Orta tonda çimen zemin, açık kâğıt kartlar, doygun düğmeler |
| Kullanılamayan düğme gri olur | [Roblox](https://create.roblox.com/docs/production/game-design/ui-ux-design) | Gri, tabansız; üstünde nedeni yazar: "854 Yawa daha lazım" |
| Büyük olan önemlidir | [Roblox](https://create.roblox.com/docs/production/game-design/ui-ux-design) | Fiyat ve bakiye en büyük rakam, açıklama 14 px |
| Yazı en az 11 pt, düğme en az 44 pt | [Apple](https://developer.apple.com/design/human-interface-guidelines/designing-for-games) | Asıl düğmeler 56-58, diğerleri en az 44 px |
| Bilgi yalnızca renkle verilmez | [Apple](https://developer.apple.com/design/human-interface-guidelines/designing-for-games) | Artış ve düşüşte ▲▼, nadirlikte çerçeve altındaki nokta sayısı |
| Ödül daha parlak ve büyük, eşyada nadirlik rengi | Kadir'in ilkeleri | Kutlama tam ekran sarı ve ışınlı. Basamaklar: sıradan, değerli, ender, efsane (`ItemTiers`) |

## Kendi kararlarımız

- **Koyu taban = basılabilir.** Bilgi kartlarında taban yoktur.
- **Malzemenin görevi var:** çizgili tente üst çubuk, ahşap bölüm adı ve menü, kâğıt içerik, etiket fiyat, yırtık fiş teklif.
- **Mavi seçili olanı ve bağlantıyı gösterir,** satın almada kullanılmaz.

- **Dört köşe ölçüsü var:** `--r1` 7 px levha, etiket ve çubuk; `--r2` 14 px basılan her şey ve yuvalar; `--r3` 20 px kart ve pano; bir de tam yuvarlak. Başka sayı yazılmaz.
- **Kalın yazı yalnızca başlık, fiyat ve düğmede.** Açıklama, neden ve ipucu normal kalınlıktadır.
- **Bir kartta tek dolu renkli düğme.** Yanındaki iş krem düğme, etiket ya da altı çizili bağlantı olur ("Fırın için" etiketi gibi).
- **Tente aşağı inerken toplanır, yukarı dönünce açılır.** Dilimleri hep görünür. "Hareketi azalt" açıksa kaymadan yer değiştirir, öğreticide hiç toplanmaz.
- **Kasabada etiket çatıya değil binanın önündeki yola konur** ve başka etikete değmez (`PIN_FRONT`).
- **Uyuyan kasaba soğuk gridir**, camları tahta çakılıdır; arayüzün sıcak kreminden ayrılır.
- **Ölçü:** Tenteyi kapatsan burası hâlâ Yawa çarşısı mı? Değilse süs eklenmez, nesne çarşıdan seçilir (raf, tezgâh, etiket, not).

## Henüz denenmeyenler

Ölçüler gerçek telefonda ve Unity'de denenmedi.
