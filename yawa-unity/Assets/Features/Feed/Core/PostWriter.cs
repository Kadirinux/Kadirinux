using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Yawa.Shared.Contracts;

namespace Yawa.Feed.Core
{
    /// <summary>İlanı gönderiye çevirir: sahibinin ağzından yazı, beğeni sayısı ve kullanıcı adı.</summary>
    public static class PostWriter
    {
        // Müşterinin fiyata bakışı: ucuzda herkes beğenir, pahalıda kimse. Ekonomideki satın alma eğrisiyle aynı uçlar.
        private const decimal EVERYONE_LIKES_RATIO = 0.95m;
        private const decimal NOBODY_LIKES_RATIO = 1.25m;
        private const decimal BARGAIN_RATIO = 0.98m;
        private const int HOURS_PER_DAY = 24;
        private const int HANDLE_LENGTH = 16;

        private static readonly Dictionary<string, string[]> Voices = new Dictionary<string, string[]>
        {
            ["Kaya"] = new[] { "Acelem yok. Değerini bilen gelsin.", "Kırk yıllık esnafım, malıma kefilim.", "İyi mal kendini belli eder." },
            ["Yıldız"] = new[] { "Vitrinimin yeni gözdesi!", "Buna bayıldım, siz de bayılacaksınız.", "Bugünün favorisi bu." },
            ["Demir"] = new[] { "Depo dolu, toplu alana buyurun.", "Kamyon yeni geldi, hepsi hazır.", "Çok alana selam olsun." },
            ["Akarsu"] = new[] { "Al gülüm ver gülüm, çabuk gider bu!", "Beklemeyi sevmem, hızlı alan kazanır.", "Taze taze, bu sabah geldi." },
            ["Ateş"] = new[] { "Bunun fiyatı uçar, benden söylemesi!", "İçime doğdu, bu iş tutacak.", "Cesareti olan alır!" },
        };

        /// <summary>
        /// Tüccarın o anki hâli. Bağlı olduğu iddia edilmez: rakipler bottur, gerçek oyuncu
        /// gibi "çevrimiçi" yazmak oyuncuyu yanıltır.
        /// </summary>
        private static readonly Dictionary<string, string> Whereabouts = new Dictionary<string, string>
        {
            ["Kaya"] = "Tezgâhının başında, çayını içiyor",
            ["Yıldız"] = "Vitrinini diziyor",
            ["Demir"] = "Kamyondan kasa indiriyor",
            ["Akarsu"] = "Müşteriye sesleniyor",
            ["Ateş"] = "Yine bir şeylerin peşinde",
        };

        private static readonly string[] BargainLines = { "Piyasanın altında, sorana değil alana!", "Fiyatı kırdım, buyurun.", "Bu etiket uzun kalmaz." };
        private static readonly string[] CommonLines = { "Yeni geldi, görmek isteyene.", "Akışta yerini aldı.", "Merak eden mesaj atsın." };

        public static string Describe(ListingView listing, ProductView product)
        {
            string[] lines = product.CurrentPrice > 0m && listing.UnitPrice / product.CurrentPrice <= BARGAIN_RATIO
                ? BargainLines
                : !listing.IsMine && Voices.TryGetValue(listing.SellerName, out string[]? voice) ? voice : CommonLines;
            return lines[Hash(listing.Id) % lines.Length];
        }

        public static string DescribeWhereabouts(string traderName) =>
            Whereabouts.TryGetValue(traderName, out string? text) ? text : "Tezgâhının başında";

        /// <summary>Siparişi verenin kim olduğu ekonomide yoktur; aynı sipariş her çizimde aynı kişiden gelir.</summary>
        public static string ChooseCustomer(OrderView order)
        {
            // Yusuf garaj açılana kadar kasabada değildir, sipariş veremez.
            string[] people = Portraits.TownspeopleNames.Where(name => name != TownStory.ReturningSon).ToArray();
            return people[(order.ProductId.Sum(letter => letter) + order.Quantity) % people.Length];
        }

        /// <summary>Beğeni süs değildir: geçen sürede ürüne bakan müşterilerden fiyatı uygun bulanların sayısı.</summary>
        public static int CountLikes(ListingView listing, ProductView product)
        {
            if (product.CurrentPrice <= 0m)
            {
                return 0;
            }

            decimal ratio = listing.UnitPrice / product.CurrentPrice;
            decimal share = Math.Clamp((NOBODY_LIKES_RATIO - ratio) / (NOBODY_LIKES_RATIO - EVERYONE_LIKES_RATIO), 0m, 1m);
            return (int)Math.Round(product.DailyDemand * listing.HoursOld / (decimal)HOURS_PER_DAY * share);
        }

        /// <summary>"Yıldız Hanım" adını "yildiz_hanim" yapar.</summary>
        public static string ToHandle(string name)
        {
            const string TURKISH = "çğıöşüÇĞİÖŞÜ", PLAIN = "cgiosuCGIOSU";
            var handle = new StringBuilder();
            foreach (char letter in name.Trim())
            {
                int index = TURKISH.IndexOf(letter);
                char plain = index >= 0 ? PLAIN[index] : letter;
                handle.Append(plain < 128 && char.IsLetterOrDigit(plain) ? char.ToLowerInvariant(plain) : '_');
            }

            string result = handle.ToString().Trim('_');
            return result.Length == 0 ? "esnaf" : result.Substring(0, Math.Min(HANDLE_LENGTH, result.Length));
        }

        /// <summary>Her cihazda aynı sonucu verir; string.GetHashCode vermez.</summary>
        internal static int Hash(string text) => text.Aggregate(17, (sum, letter) => ((sum * 31) + letter) & 0x7FFFFFFF);
    }
}
