using System;

namespace Yawa.Bazaar.Core
{
    /// <summary>
    /// Müşterilerin sözleri. Her huy kendi ağzıyla konuşur; aynı olay iki müşteride aynı cümleyi doğurmaz.
    /// {0} mal adıdır ve hiçbir cümlede ek almaz.
    /// </summary>
    internal static class Words
    {
        private static readonly string[][] Wishes =
        {
            new[] { "Merhaba! {0} var mı?", "Kolay gelsin, {0} lazım.", "Bana bir {0}, usta." },
            new[] { "{0} kaça? Ucuz olsun.", "Bir {0}, ama param az.", "En ucuzundan {0}!" },
            new[] { "Ay, {0} arıyorum…", "Yoruldum. {0} var mı?", "Bir {0}… pahalıdır kesin." },
            new[] { "{0}.", "Hmm. {0}.", "{0} ver." },
            new[] { "En iyisinden {0}.", "{0} alacağım. Fiyat önemsiz.", "Bana yakışır bir {0}." },
            new[] { "Çabuk! {0} var mı?", "Vapur kalkıyor! {0}!", "Hadi hadi! Bir {0}!" },
            new[] { "Sende para var mı? Bende bu var.", "Şşt. Eski ama gerçek.", "Bunu başkasına göstermedim." },
        };

        private static readonly string[] Refusals =
        {
            "Yok artık, o kadar etmez!", "Soygun bu!", "Aa! Kalbime indi.", "Hayır.", "Zenginim, enayi değil.", "Olmaz! Vaktim yok!", "O paraya dedem bile vermez.",
        };

        private static readonly string[] Goodbyes =
        {
            "Bu kadarı ayıp. Gidiyorum.", "Paramı yedirmem!", "Küstüm sana.", "Gidiyorum.", "Uşağım bile gülüyor.", "Kaçırdım vapuru!", "Pazarlık bitti.",
        };

        private static readonly string[] Delights =
        {
            "Bu kadar ucuz mu? Yaşa!", "Hihi, kelepir!", "Ay, bedava gibi!", "Ucuz.", "Bahşiş verseydin bari.", "Ucuza kaptım!", "Sen bu işten anlamıyorsun.",
        };

        private static readonly string[] Deals =
        {
            "Anlaştık!", "Eh, olur.", "Peki, senin hatırına.", "Tamam.", "Makul.", "Al paranı, koştum!", "Olsun, anlaştık.",
        };

        private static readonly string[] Squeezed =
        {
            "Son kuruşumu aldın!", "Kesemin dibi göründü.", "Nereden bildin?!", "…İyisin.", "Vay. Usta işi.", "Tam üstüne bastın!", "Dibe vurdum, al götür.",
        };

        public static string Wish(CustomerKind kind, GoodId good, int variant)
        {
            string[] lines = Wishes[(int)kind];
            string line = lines[Math.Abs(variant) % lines.Length], name = Catalog.Get(good).Name;
            int at = line.IndexOf("{0}", StringComparison.Ordinal);
            bool isStart = at == 0 || ".!?".IndexOf(line[Math.Max(0, at - 2)]) >= 0;
            return line.Replace("{0}", isStart ? name : char.ToLowerInvariant(name[0]) + name.Substring(1));
        }

        public static string Refuse(CustomerKind kind) => Refusals[(int)kind];
        public static string Goodbye(CustomerKind kind) => Goodbyes[(int)kind];

        public static string Deal(CustomerKind kind, HaggleResult result) => (result switch
        {
            HaggleResult.Cheap => Delights,
            HaggleResult.Perfect => Squeezed,
            _ => Deals,
        })[(int)kind];
    }
}
