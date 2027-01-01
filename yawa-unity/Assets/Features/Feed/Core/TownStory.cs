using System;
using System.Collections.Generic;
using Yawa.Town.Core;

namespace Yawa.Feed.Core
{
    /// <summary>Hayallerin öyküsü: kasabalının dileği, teşekkürü ve yerin modeli. Sayılar ekonomidedir.</summary>
    public sealed class TownStory
    {
        public const string ReturningSon = "Fırıncı Yusuf";

        // Fırıncının oğlu ilk dilekte gider, garaj açılınca döner; öyküler birbirine bağlıdır.
        private static readonly Dictionary<string, TownStory> Stories = new Dictionary<string, TownStory>
        {
            ["firin"] = new TownStory(
                "ekmek",
                "Oğlum gittiğinden beri fırının bacası tütmüyor. Ekmek alan kalmadı diyorlar. Sen üç tane sat da göreyim, ocağı hemen yakarım.",
                "Sokak yine ekmek kokuyor! Her gün sana da bir tepsi pişireceğim, gel al."),
            ["manav"] = new TownStory(
                "elma",
                "Dedemin tezgâhı yerinde duruyor ama herkes elmadan para kazanılmaz diyor. Kazanıldığını göster, kepengi kaldırayım.",
                "Kasalar dolu, çocuklar geldi bile. İki elma eksik, görmezden geldim. Sen ekmek getir, elmayla değişelim."),
            ["santral"] = new TownStory(
                "telefon",
                "Gece biri hastalanınca bana ulaşamıyor. İki eve telefon girse hattı çekmeye mecbur kalırlar.",
                "Dün gece telefon çaldı, vaktinde yetiştim. Toptancıyı da buradan ararız, sana iyi fiyat versin."),
            ["okul"] = new TownStory(
                "bilgisayar",
                "Aileler bu kasabaya güvenmiyor, çocukları uzağa yolluyor. Sözünü tutan bir esnaf görseler dönerler. Beş sipariş yetiştirir misin?",
                "Zil çaldı! Çocuklar tahtaya önce senin adını yazdı. Tezgâhını da bütün mahalleye duyururlar."),
            ["belediye"] = new TownStory(
                "altin",
                "Kasaba haritadan silinmek üzere, çünkü burada kimse el sıkışmıyor. Üç kişiyle anlaş, tutanağa geçireyim, bizi yeniden yazsınlar.",
                "Haritaya bak, yine oradayız! Mühür de bende: hangi malı istersen bugünü onun günü ilan ederim."),
            ["garaj"] = new TownStory(
                "araba",
                "Seferler kalkalı kimse gelmiyor. Bu kasabada araba satıldığını duysunlar, ben garajı ertesi gün açarım.",
                "İlk sefer dolu geldi, Nermin Teyze'nin oğlu da içindeydi. Dönüşte kasam boş, malını köye götüreyim."),
            ["meydan"] = new TownStory(
                TownLayout.SQUARE,
                "Herkes döndü, bir tek büyük sofra eksik. Önce işler iyice yoluna girsin, sonra şenliği birlikte kurarız.",
                "Bütün kasaba meydanda, herkes seni soruyor. Burası artık senin de kasaban. Kimin işi olsa iki kez koşarlar."),

            // Devam dilekleri: yer açıldıktan sonra da yaşar. Prop, dilek bitince binanın önünde duran maldır.
            ["firin_kurabiye"] = new TownStory(
                "ekmek",
                "Fırın tütüyor ama tepsinin yarısı boş. Oğlumun sevdiği elmalı kurabiyeden yapsam, belki kokusu ona kadar gider.",
                "Bir tepsi kapış kapış gitti. Birini ayırdım, belki yolu düşer diye.",
                "Elmalı kurabiye",
                "elma"),
            ["firin_telefon"] = new TownStory(
                "ekmek",
                "Santral açılmış diyorlar. Fırına bir telefon alsak Yusuf'umu arar, sesini duyarım.",
                "Aradım, açtı! \"Anne, sefer olsa gelirim\" dedi. Kaptan Cemal'in garajı bir çalışsa...",
                "Oğlunun sesi",
                "telefon"),
            ["firin_yusuf"] = new TownStory(
                "ekmek",
                "Merhaba, ben Yusuf, Nermin Teyze'nin oğluyum. Annem seni anlata anlata bitiremedi. Komşu köylere ekmek götüreceğim, bir arabam olsa yeter.",
                "İlk seferden döndüm, üç köy ekmeğimizi yedi. Artık gitmiyorum, annemin yanındayım.",
                "Yusuf'un ilk seferi",
                "araba"),
            ["manav_sepet"] = new TownStory(
                "elma",
                "Çocuklar elmayı hâlâ aşırıyor. Kapıya \"Alın, helal olsun\" diye bir sepet koyacağım ama kasa yetmiyor.",
                "Sepeti koydum, ilk gün kimse almadı! Aşırması daha tatlıymış. Akşama bitti ama.",
                "Helal sepeti",
                "elma"),
            ["manav_okul"] = new TownStory(
                "elma",
                "Selin Öğretmen meyve saati koymuş. On iki çocuğa elma yetiştireceğim, yanına da biraz ekmek.",
                "Çocuklar bana \"elma dede\" diyor. Dedem duysa gülerdi.",
                "Meyve saati",
                "ekmek"),
            ["manav_terazi"] = new TownStory(
                "elma",
                "Dedemin pirinç terazisinin bir kefesi kayıp. Muhtar müzelik diyor ama ben eksik koymam, yakışmaz.",
                "Yeni kefe pırıl pırıl. Altına ikimizin adını yazdım, dedeminkinin hemen yanına.",
                "Dedemin terazisi",
                "altin"),
        };

        private TownStory(string placeId, string wish, string thanks, string title = "", string prop = "")
        {
            PlaceId = placeId;
            Wish = wish;
            Thanks = thanks;
            Title = title;
            Prop = prop;
        }

        /// <summary>TownModels.ForPlace ile çizilen yapı.</summary>
        public string PlaceId { get; }

        public string Wish { get; }

        public string Thanks { get; }

        /// <summary>Devam dileğinin adı; ilk hayalde boş, orada yerin adı yeter.</summary>
        public string Title { get; }

        /// <summary>Dilek bitince binanın önünde kalan mal; ilk hayalde boş.</summary>
        public string Prop { get; }

        public static TownStory Get(string dreamId) => Stories.TryGetValue(dreamId, out TownStory? story)
            ? story
            : throw new ArgumentException($"Öyküsü yazılmamış hayal: {dreamId}", nameof(dreamId));
    }
}
