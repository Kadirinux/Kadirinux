# Teknik kararlar

29 Aralık 2026 itibarıyla. Kadir'in onayını bekleyen varsayımlar ⚠️ ile işaretli.

| Karar | Neden |
| --- | --- |
| Unity 6.7 LTS, `6000.7.1f1` | [Aralık 2026'da çıkan](https://discussions.unity.com/t/unity-6-7-lts-is-now-available/1743329) en yeni LTS. Yeni başlayan projede sürüm yükseltme işi çıkarmaz. Sorun çıkarırsa yedek 6.3 LTS, ancak `PanelRenderer` yerine `UIDocument` gerekir. |
| En düşük Android 8.0 (API 26) | [Unity 6.7'nin alt sınırı](https://docs.unity.com/en-us/engine/6000.7/manual/platform-specific/android/introducing/requirements-and-compatibility). |
| Hedef Android 16 (API 36) | [Google Play 31 Ağustos 2026'dan beri zorunlu tutuyor](https://developer.android.com/google/play/requirements/target-sdk). |
| IL2CPP ve yalnızca ARM64 | Play 64 bit ister. 32 bit eski telefonlar kapsam dışı kalır. |
| UI Toolkit ve `PanelRenderer` | Oyun arayüz ağırlıklı. [`UIDocument` 6.7'de yeni işler için kullanımdan kalktı](https://docs.unity.com/en-us/engine/6000.7/manual/uitoolkits/uielements/uie-support-for-runtime-ui/uie-render-runtime-ui/uie-create-ui-document-component). |
| Built-in render hattı | Çarşı sahnesi tek ışık ve tek gölgelendirici kullanıyor, hazır hat yetiyor. Bu hat [6.7 LTS boyunca destekleniyor](https://docs.unity.com/en-us/engine/6000.7/manual/platform-specific/android/introducing/requirements-and-compatibility) ama kullanımdan kalkıyor. Sonraki LTS'ye geçerken URP gerekir. |
| Sahne ve ayarlar kodla üretilir | Tek kaynak `ProjectSetup.cs`. Elle yapılan ayar değişikliği derlemede ezilir. |
| Para `decimal` ve tam sayı | `double` hata biriktirir. Bütün tutarlar 10 katına çıkarıldı, kuruş kalktı. Eski kayıt `GameSaveUpgrade` ile çevrilir. |
| Söylenti haberden önce gelir | Eskiden haberi izlemek ezbere oynamaktan az kazandırıyordu. Kaynağın adı riskin ne kadar olduğunu söyler. |
| Sıralama servet değil sevgi puanı | Kasabaya mal veren sonuncu oluyordu, oyunun amacı cezalandırılıyordu. |
| Bir oyun saati 10 saniye | Rehberdeki kısa oturumlara uyar: 4 dakikada bir gün biter. Telefonda denenmeden kesin değil. |
| Oyun kapalıyken pazar durur, yalnızca tezgâhtan sınırlı satış olur | Oyuncu haber ve vergi kaçırmasın ama dönünce iyi bir haber bulsun. |
| Kayıt için Unity'nin Newtonsoft Json paketi | `JsonUtility` `decimal` ve sözlük kaydedemez. |
| Gökyüzü mavisi yerine kobalt | Cyan istenmiyor. |
| Arayüz sosyal medya düzeninde | Kadir çarşı görünümünü beğenmedi, sosyal medyayı andırmasını istedi. Oyunun al-sat, takip, yorum ve teklif kuralları bu dile doğrudan oturuyor. |
| Renk, düğme, şekil ve boyut kuralları [arayuz-kurallari.md](arayuz-kurallari.md) içinde | Kadir düzeni beğendi, görsel biçimin araştırılan oyun kurallarına uymasını istedi. |
| Sesler dosya değil, kodla üretilir | Lisans sorunu olmaz, pakete yer eklemez. Bestelenmiş müzik yok. |
| Titreşim için `performHapticFeedback` | [Android hazır efektleri öneriyor](https://developer.android.com/develop/ui/views/haptics/haptics-principles). İzin istemez, telefonun kendi ayarına uyar. |
| Kese her ekranda üst çubukta | Para uçuşlarının sabit bir hedefi olur; oyuncu alışverişte bakiyesini görür. |
| Kârlı satış takipçi getirir | "Takip edilme" anı oyunda yoktu. Takipçi, tezgâha iki kat sık teklif verir. |
| Teklifte para kilitlenmez | Alıcı beklerken ticarete devam edebilsin. Kabul anında parası yoksa teklif düşer. |
| Amaç kasabayı canlandırmak | Kadir "sadece yawa kazanmak anlamsız" dedi. Açılan her yer yeni bir ticaret imkânı verir. |
| Yerler bağışla değil ticaretle açılır | Kadir 1 Ocak 2027'de "Kasabanın bir amacı olmalı, açılması bir işe yaramalı. Ve açmak başka türlü olmalı." dedi. Açan iş oyunun bir yanını öğretir (satış, kâr, sipariş, pazarlık), açılan yer günde bir kez kullanılan bir iş yapar. Küçük mal hediyeleri yalnızca komşuların devam dileklerinde kaldı. |
| Yaşanmamış şey gösterilmez | Kadir 1 Ocak 2027'de "Oyundaki tüm sahte veriyi sil (botlar hariç)" dedi. Hesapla üretilen beğeni sayısı, "yazıyor" ve "çayını içiyor" durumları, oyuncunun yazmadığı ilan sözleri kalktı. Ekrandaki her sayı ekonominin kaydından gelir. Kasabalıların öyküleri kurgu olarak kaldı. |
| Bağla Sat ödülü hamlelerden hesaplanır | Çevrimiçi oyunda sunucu aynı eli yeniden oynatır, telefonun söylediği puana güvenmez. |
| Unity'den önce WebView'lı önizleme APK'sı | Unity lisansı gelmeden bugünkü oyun telefonda denenebilsin. Aynı C# kuralları çalışır, internet izni yoktur. Kadir 1 Ocak 2027'de bu uygulamayla devam etmeyi seçti; Unity'ye taşıma durdu. |
| ⚠️ Yalnızca dikey ekran | Taslak telefon düzenindeydi, açıkça söylenmedi. |
| ⚠️ Paket adı `com.kadirinux.yawa` | Play'e ilk yüklemeden sonra değiştirilemez. |
| ⚠️ Depo ve klasör | `Kadirinux/Kadirinux` içinde `yawa-unity/`. Depo herkese açık. |
