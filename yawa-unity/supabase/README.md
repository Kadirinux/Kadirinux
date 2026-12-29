# Çevrimiçi pazar

Gerçek oyuncuların birbiriyle ticaret yaptığı sunucu. Oyuncu parasını ve deposunu telefonunda değiştiremez: telefon yalnızca "şunu almak istiyorum" der, kararı veritabanı verir.

> **Durum:** Yerel PostgreSQL 16 ve 17 ile sınandı. Gerçek bir Supabase projesinde ve Unity içinde henüz çalıştırılmadı. Oyun hâlâ botlarla açılıyor; bağlantı adımı aşağıda.

## Kurulum

1. Supabase'de **yeni ve boş** bir proje aç. Bölge olarak Türkiye'ye yakın olan Frankfurt (`eu-central-1`) uygundur.
2. **Authentication > Sign In / Providers** altında **Allow anonymous sign-ins** seçeneğini aç. Oyuncu e-posta vermeden başlar.
3. `kurulum.sql` dosyasının tamamını **SQL Editor**'e yapıştırıp çalıştır. Dosya şöyle üretilir: `(echo 'begin;'; cat migrations/*.sql; echo 'commit;') > kurulum.sql`
4. On dakika sonra şunu çalıştır; üç satırda da `tamam` sütunu `true` olmalı: `select * from yawa.health();`
5. GitHub deposunda **Settings > Secrets and variables > Actions** altına iki sır ekle:

| Sır | Nereden |
| --- | --- |
| `YAWA_SUPABASE_URL` | Proje adresi, `https://....supabase.co` |
| `YAWA_SUPABASE_KEY` | **Settings > API Keys** altındaki **publishable** anahtar (`sb_publishable_...`) |

`sb_secret_...` ile başlayan anahtarı hiçbir yere ekleme: o anahtar bütün veritabanını yönetir.

## Nasıl çalışır

- Tablolar `yawa` şemasındadır ve dışarı açık değildir. Oyun yalnızca dört fonksiyon çağırır: `yawa_register`, `yawa_command`, `yawa_snapshot`, `yawa_delete_account`.
- Her komut tek işlemdir ve sırayla yürür. İki kişi son elmayı aynı anda alamaz.
- Her komutun kimliği vardır. Bağlantı kopup istek yeniden gönderilirse iş iki kez yapılmaz.
- Paranın her hareketi deftere yazılır. `yawa.health()` defterle bakiyeleri karşılaştırır.
- Teklif para ayırmaz; alıcının parası kabul anında aynı işlemde yeniden denetlenir.
- Bağla Sat'ın tahtasını sunucu verir. Telefon hamleleri yollar, ödülü sunucu eli baştan oynatıp hesaplar.
- `pg_cron` on dakikada bir pazarı yürütür: müşteriler, fiyatlar, haberler, vergi, botlar, sezon sonu. Sezon bir takvim ayıdır.
- Beş bot pazarı canlı tutar. Oyuncu arttıkça geri çekilirler.

Denge sayıları `yawa.settings` tablosundadır; `update yawa.settings set value = ... where key = ...` ile oyun güncellenmeden değişir.

## Oyuna bağlama

`GameBootstrap` içinde, ayar dosyası varsa çevrimiçi oturum açılır:

```csharp
TextAsset? settings = Resources.Load<TextAsset>(OnlineConfig.ResourceName);
if (settings != null)
{
    var store = new FileAccountStore(Path.Combine(Application.persistentDataPath, "yawa-hesap.json"));
    var client = new SupabaseClient(OnlineConfig.Parse(settings.text), store);
    ConnectResult result = await OnlineGameSession.ConnectAsync(client); // ad gerekiyorsa IsNameNeeded olur
}
```

`OnlineGameSession` ekranların bildiği `IGameSession`'dır. Yorum bildirme, engelleme, hesap silme ve bağlantı durumu ek olarak `IOnlineMarket`'tedir. Google Play, yorum yazılabilen ve hesap açılan oyunlarda bu işlevlerin ekranda erişilebilir olmasını ister.

## Testler

```bash
export PGHOST=localhost PGUSER=postgres PGPASSWORD=postgres
./tests/run.sh       # kurallar, 12 bağlantıyla yarış, hızlandırılmış 30 günlük sezon (yaklaşık 1 dakika)
./tests/run_e2e.sh   # gerçek C# istemci, PostgREST üzerinden (POSTGREST=/yol/postgrest)
```

Kurallar iki yerde yazılıdır: tek oyunculu C# ve buradaki SQL. `EconomyConfig`, `NewsCatalog`, `LinkGame` ya da `DeterministicRandom` değişirse SQL'i de değiştir; ayrışınca `ServerContractTests` ve `EndToEndTests` kırılır.

## Bilinen sınırlar

- **Hesap kaybı:** Hesap telefona bağlıdır. Oyun silinirse ya da telefon değişirse hesap geri gelmez. Google ile giriş sonraki adımdır.
- **Çoklu hesap:** Yeni hesap ilk üç gün piyasadan uzak fiyatla ticaret yapamaz. Üç günden sonra sabırlı biri yan hesaplarından kendine hâlâ para aktarabilir.
- **Ücretsiz plan:** Bir hafta kullanılmayan proje durdurulur, veritabanı 500 MB, aylık veri çıkışı 5 GB'tır ([fiyatlar](https://supabase.com/pricing)). Oyun açıkken 12 saniyede bir yaklaşık 30 KB'lık (sıkıştırılmadan) görüntü çeker; ilk dolacak sınır veri çıkışıdır.
- **Tek sıra:** Komutlar sırayla yürür. 1000 oyunculu ve 5000 ilanlı yerel denemede komut 4 ms, görüntü 17 ms sürdü.
- Taslaktaki özel pazarlar ve alım talepleri bilerek yapılmadı.
