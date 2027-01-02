using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Yawa.Shared.Contracts;

namespace Yawa.Feed.Core
{
    /// <summary>İlanı gönderiye çevirir: botun ağzından yazı ve kullanıcı adı.</summary>
    public static class PostWriter
    {
        private const decimal BARGAIN_RATIO = 0.98m;
        private const int HANDLE_LENGTH = 16;

        // Botun huyunu anlatır. Olmamış bir şeyi ("bu sabah geldi" gibi) olmuş göstermez.
        private static readonly Dictionary<string, string[]> Voices = new Dictionary<string, string[]>
        {
            ["Kaya"] = new[] { "Acelem yok. Değerini bilen gelsin.", "Kırk yıllık esnafım, malıma kefilim.", "İyi mal kendini belli eder." },
            ["Yıldız"] = new[] { "Vitrinime çok yakıştı!", "Buna bayıldım, siz de bayılacaksınız.", "Zevkime güvenin." },
            ["Demir"] = new[] { "Toplu alana buyurun.", "Lafı uzatmam, malım ortada.", "Çok alana selam olsun." },
            ["Akarsu"] = new[] { "Al gülüm ver gülüm, çabuk gider bu!", "Beklemeyi sevmem, hızlı alan kazanır.", "Düşünme, al gitsin!" },
            ["Ateş"] = new[] { "Bunun fiyatı uçar, benden söylemesi!", "İçime doğdu, bu iş tutacak.", "Cesareti olan alır!" },
        };

        private static readonly string[] BargainLines = { "Piyasanın altında, sorana değil alana!", "Piyasadan ucuz, buyurun.", "Bu etiket uzun kalmaz." };
        /// <summary>Oyuncunun ilanında boştur: yazmadığı söz onun ağzından söylenmez.</summary>
        public static string Describe(ListingView listing, ProductView product)
        {
            if (listing.IsMine || !Voices.TryGetValue(listing.SellerName, out string[]? voice))
            {
                return string.Empty;
            }

            string[] lines = product.CurrentPrice > 0m && listing.UnitPrice / product.CurrentPrice <= BARGAIN_RATIO
                ? BargainLines
                : voice;
            return lines[Hash(listing.Id) % lines.Length];
        }

        /// <summary>Siparişi verenin kim olduğu ekonomide yoktur; aynı sipariş her çizimde aynı kişiden gelir.</summary>
        public static string ChooseCustomer(OrderView order)
        {
            // Yusuf garaj açılana kadar kasabada değildir, sipariş veremez.
            string[] people = Portraits.TownspeopleNames.Where(name => name != TownStory.ReturningSon).ToArray();
            return people[(order.ProductId.Sum(letter => letter) + order.Quantity) % people.Length];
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
