using System;
using System.Collections.Generic;
using Yawa.Town.Core;

namespace Yawa.Feed.Core
{
    /// <summary>Hayallerin öyküsü: kasabalının dileği, teşekkürü ve yerin modeli. Sayılar ekonomidedir.</summary>
    public sealed class TownStory
    {
        // Fırıncının oğlu ilk dilekte gider, garaj açılınca döner; öyküler birbirine bağlıdır.
        private static readonly Dictionary<string, TownStory> Stories = new Dictionary<string, TownStory>
        {
            ["firin"] = new TownStory(
                "ekmek",
                "Oğlum gittiğinden beri fırının bacası tütmüyor. İlk sabahı kurtaracak kadar ekmek bulsak, gerisini ben hallederim.",
                "Sokak yine ekmek kokuyor! İlk somun senin, gel al."),
            ["manav"] = new TownStory(
                "elma",
                "Dedemin tezgâhı yerinde duruyor ama içi boş. Kasaları doldursak çocuklar yine elma aşırmaya gelir.",
                "Kasalar dolu, çocuklar geldi bile. İki elma eksik, görmezden geldim."),
            ["santral"] = new TownStory(
                "telefon",
                "Gece biri hastalanınca bana ulaşamıyor. Kasabaya bir telefon hattı lazım.",
                "Dün gece telefon çaldı, vaktinde yetiştim. Bunu sana borçluyuz."),
            ["okul"] = new TownStory(
                "bilgisayar",
                "On iki öğrencim var, hepsi tek kitaba bakıyor. Onlara gerçek bir sınıf kurmak istiyorum.",
                "Zil çaldı! Çocuklar tahtaya önce senin adını yazdı."),
            ["belediye"] = new TownStory(
                "altin",
                "Kasaba haritadan silinmek üzere. Belediyeyi ayağa kaldırırsak bizi yeniden yazarlar.",
                "Haritaya bak, yine oradayız! Yanına küçük bir yıldız koydurdum, o da sensin."),
            ["garaj"] = new TownStory(
                "araba",
                "Seferler kalkalı kimse gelmiyor. Servis çalışsa gidenler geri döner.",
                "İlk sefer dolu geldi. Nermin Teyze'nin oğlu da içindeydi."),
            ["meydan"] = new TownStory(
                TownLayout.SQUARE,
                "Herkes döndü, bir tek büyük sofra eksik. Şenliği birlikte kuralım mı?",
                "Bütün kasaba meydanda, herkes seni soruyor. Burası artık senin de kasaban."),
        };

        private TownStory(string placeId, string wish, string thanks)
        {
            PlaceId = placeId;
            Wish = wish;
            Thanks = thanks;
        }

        /// <summary>TownModels.ForPlace ile çizilen yapı.</summary>
        public string PlaceId { get; }

        public string Wish { get; }

        public string Thanks { get; }

        public static TownStory Get(string dreamId) => Stories.TryGetValue(dreamId, out TownStory? story)
            ? story
            : throw new ArgumentException($"Öyküsü yazılmamış hayal: {dreamId}", nameof(dreamId));
    }
}
