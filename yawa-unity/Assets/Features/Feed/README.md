# Akış

Kadir'in 30 Aralık 2026'da istediği görünüm: oyun bir sosyal medya uygulaması gibi. Kurallar değişmedi, yalnızca dili değişti.

| Oyundaki | Uygulamadaki |
| --- | --- |
| İlan | Fotoğraflı gönderi; beğeni, fiyatı uygun bulan müşteri sayısıdır |
| Ürünün fiyatı, arzı, talebi | Hikâyeler ve Gündem |
| Haber | Çarşı Haber hesabının gönderisi |
| Günlük sipariş | Müşterinin "arıyorum" gönderisi |
| Teklif ve son fiyat sorusu | Mesajlar |
| Depo, koleksiyon, sıralama | Profil |
| Marka | Mavi tik |
| Bağla Sat | Mesajlarda Tombik'in daveti |

| Klasör | İçinde |
| --- | --- |
| `Core/` | Yüzler (`Portraits`), gönderi yazısı ve beğeni (`PostWriter`), sohbetler ve bildirimler (`Inbox`). Motordan bağımsız C#. |
| `Preview~/Web/` | Tarayıcıda oynanan sürüm. Kurallar, modeller, sözler ve sesler oyunun kendi C# kodudur; renkler yalnızca `style.css` başında. |

Akış oyuncu bakarken kendiliğinden değişmez: yeni ilanlar "yeni gönderi" düğmesinde birikir, satılanlar damgalanır.

Önizleme: `Preview~/Web/build.sh <hedef klasör>`, telefonda hızlı açılması için başına `AOT=1` yaz. `?atla` öğreticiyi geçer, `?seed=7` aynı pazarı açar ve kaydetmez.

Durum: Unity ekranları henüz bu görünümde değil. Önizleme ilerlemeyi yalnızca o tarayıcıda saklar.
