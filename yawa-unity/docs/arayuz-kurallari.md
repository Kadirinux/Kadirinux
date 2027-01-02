# Arayüz kuralları

31 Aralık 2026. Kadir'in son kararı: "Daha sade bir arayüz olmalı, ilanlar, vs sosyal medya gibi olsun tekrar." ve "Ayrıca bileşenler çok büyük". Önceki tente, ahşap ve kabartmalı düğmeler bu kararla kalktı. Değerler `Features/Feed/Preview~/Web/style.css` içinde; Unity'ye aynı adlarla geçer.

## Görünüm

- **İlan bir gönderidir:** satıcının yüzü ve adı, fotoğraf, tek satır eylem, altında satıcının sözü. Söylenti, sipariş ve kasabalı dilekleri de aynı başlıkla akar.
- **Beyaz zemin, ince çizgi.** Akışta ve listelerde kutu yoktur; gri kutu yalnızca bir işi gruplar (toptancı, kasa). Gölge, kabartma ve doku yoktur.
- **Bir gönderide tek dolu renkli düğme** vardır. Yanındaki iş gri, bağlantı mavidir.
- **Renklerin işi:** yeşil al ve onayla, sarı sat ve fiyat, mavi seçili ve bağlantı, kırmızı düşüş ve uyarı.
- **Bizi ayıran üç küçük iz:** beğeni yerine nazar boncuğu, delikli sarı fiyat etiketi, Kasaba sekmesi. Bunlara yenisi eklenmez.
- **Kutlama istisnadır:** bina açılışı ve sezon sonu tam ekran sarıdır, çünkü ödül en parlak an olmalıdır.

## İlk dakika ve açılış

- Oyun kayıt formuyla başlamaz. Ad, ilk bina açılınca sorulur ve "Sonra" denebilir.
- Öğretici yalnızca iş yaptırır. Söylenti, sezon ve tanıdıklar, oyuncu karşılaştığında kendi ekranında açıklanır.
- Hedef şeridindeki düğme sıradaki işi söyler: ver, al, sat. Kasanın yarısından fazlasını harcatmaz.
- Bir mal, onu isteyen kasabalıyla birlikte ortaya çıkar; uzak mallar Pazar'ın altında durur ve yasak değildir.

## Ölçü

| Parça | Görünen | Dokunulan |
| --- | --- | --- |
| Düğme | 36 px | 48 px (`--reach`) |
| Sayfanın asıl düğmesi | 42 px | 54 px |
| Üst çubuk, alt çubuk | 46 px, 52 px | 44 px ve üstü |
| Yüz (akış, liste, profil) | 34, 44, 72 px | |
| Simge | 23 px | en az 42 px |

- Yazı kökü 15 px'tir ve `rem` ile ölçülür. Kalın yazı ad, başlık, fiyat ve asıl düğmededir.
- Üç köşe: `--r1` 5 px etiket, `--r2` 10 px düğme ve kutu, `--r3` 16 px alttan açılan sayfa.

## Değişmeyen oyun kuralları

- Bilgi yalnızca renkle verilmez: artış ve düşüşte ▲▼, nadirlikte zemin rengi ve nokta sayısı ([Apple](https://developer.apple.com/design/human-interface-guidelines/designing-for-games)).
- Kullanılamayan düğme griye döner ve nedenini yazar: "Paran yetmiyor", "Depon dolu".
- Adet, fotoğrafın üstünde seçilir; toplam tutar "Al" düğmesinde yazar.
- Üst çubuk aşağı inerken çekilir, yukarı dönünce gelir. Öğreticide hep durur, "hareketi azalt" açıksa kaymaz.
- Bildirim fiyat ve düğme örtmez; boş yer yoksa üst çubuğun üstüne iner.
- Kasabada etiket binanın önündeki yola konur (`PIN_FRONT`); uyuyan bina gri ve tahta çakılıdır.

## Henüz denenmeyenler

Ölçüler gerçek telefonda ve Unity'de denenmedi.
