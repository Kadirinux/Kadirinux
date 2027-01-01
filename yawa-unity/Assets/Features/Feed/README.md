# Akış

Kadir'in 30 Aralık 2026'da istediği görünüm: sosyal medya gibi tanıdık, ama kopyası değil. Al-satın amacı sessiz bir kasabayı canlandırmaktır: her yer bir ticaret işiyle açılır, gri yapısı renklenir ve o günden sonra oyuncu için her gün bir iş yapar.

| Oyundaki | Ekrandaki |
| --- | --- |
| Hayal | Kasaba sekmesinde yapı, meydanın üstünde hedef şeridi ve sıradaki işin düğmesi |
| İlan | Akışta fotoğraflı gönderi; satıcının sözü fotoğrafın altında, adet fotoğrafın üstünde. Nazar boncuğu fiyatı uygun bulan müşteri sayısıdır |
| Ürünün fiyatı, arzı, talebi | Akışın başındaki halkalar (yeşil artan, kırmızı düşen) ve Pazar |
| Haber | Gazete şeridi |
| Günlük sipariş | İğnelenmiş not |
| Teklif ve son fiyat sorusu | Sohbette teklif kutusu |
| Satıştaki mallar, depo, koleksiyon | Oyuncunun profili: tezgâh (fotoğraf ızgarası), depo, vitrin. Yüze dokununca açılır, üst çubuktaki kutu doğrudan depoya götürür |
| Sıralama | Dükkândaki sıra ve takipçi sayısına dokununca |
| Marka | Altın mühür |
| Bağla Sat | Sohbette Tombik'in daveti |

| Klasör | İçinde |
| --- | --- |
| `Core/` | Yüzler (`Portraits`), gönderi yazısı ve beğeni (`PostWriter`), sohbetler ve bildirimler (`Inbox`), kasabalıların öyküleri (`TownStory`), sıradaki iş önerisi (`NextStep`), neyin ne zaman görüneceği (`Unfolding`). Motordan bağımsız C#. |
| `Preview~/Web/` | Tarayıcıda oynanan sürüm. Kurallar, modeller, sözler ve sesler oyunun kendi C# kodudur; renkler yalnızca `style.css` başında. |

Akış oyuncu bakarken kendiliğinden değişmez: yeni ilanlar "yeni ilan" düğmesinde birikir, satılanlar damgalanır.

Önizleme: `Preview~/Web/build.sh <hedef klasör>`, telefonda hızlı açılması için başına `AOT=1` yaz. `?atla` öğreticiyi geçer, `?seed=7` aynı pazarı açar ve kaydetmez.

Telefona kurulan önizleme: `Preview~/Android/build.sh` aynı sayfaları internetsiz çalışan bir APK'ya koyar (`com.kadirinux.yawa.onizleme`, 4 MB). Unity sürümü değildir; paket adı ayrı olduğu için ikisi yan yana kurulabilir. İmza dosyası repoda durmaz.

Durum: oyunun Android sürümü bu uygulamadır (Kadir'in kararı, 1 Ocak 2027). Unity ekranları eski görünümde kaldı ve sürdürülmüyor. Önizleme ilerlemeyi yalnızca o tarayıcıda saklar.
