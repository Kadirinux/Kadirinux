using System;
using System.Collections.Generic;
using System.Text;

namespace Yawa.Companions.Core
{
    /// <summary>Eşlikçilerin tepki verdiği oyun olayları.</summary>
    public enum CompanionEvent
    {
        Welcome, Poked, Purchased, Listed, Overpriced, Sold, FollowedSomeone, GotFollower, SmallLoss, BigLoss,
        Tax, NotEnoughMoney, OfferReceived, BrandCreated, NewsUp, NewsDown, News, OrderCompleted, RoyaltyReceived, AidReceived, SeasonEnding, SeasonEnded, IdleTip
    }

    /// <summary>Metinlerdeki yer tutucular.</summary>
    public static class Slot
    {
        public const string Item = "urun";
        public const string Price = "fiyat";
        public const string BoughtFor = "alis";
        public const string Amount = "miktar";
        public const string Person = "kisi";
        public const string Brand = "marka";
        public const string Days = "gun";
    }

    /// <summary>Olayla gelen değerler. Oyuncu adı gibi dışarıdan gelen metinler burada temizlenir.</summary>
    public sealed class EventDetails
    {
        private const int MaxTextLength = 18;
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>();

        public static readonly EventDetails None = new EventDetails();

        public EventDetails With(string slot, string text)
        {
            string clean = Sanitize(text);
            if (clean.Length > 0) _values[slot] = clean;
            return this;
        }

        public EventDetails With(string slot, double number)
        {
            _values[slot] = TurkishFormat.Number(number);
            return this;
        }

        public bool TryGet(string slot, out string value) => _values.TryGetValue(slot, out value);

        /// <summary>Balon zengin metin gösterdiği için etiket açabilecek işaretler ve satır sonları atılır.</summary>
        private static string Sanitize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var clean = new StringBuilder();
            foreach (char letter in text.Trim())
                if (letter != '<' && letter != '>' && letter != '{' && letter != '}' && !char.IsControl(letter)) clean.Append(letter);
            if (clean.Length <= MaxTextLength) return clean.ToString();
            int cut = MaxTextLength - 1;
            if (char.IsHighSurrogate(clean[cut - 1])) cut--;
            return clean.ToString(0, cut).TrimEnd() + "…";
        }
    }

    /// <summary>Bir olayın ne sıklıkla konuşma hakkı doğurduğu.</summary>
    public enum SpeechKind
    {
        /// <summary>Oyuncunun kendi yaptığı işe cevap: hareket hep var, söz ara sıra.</summary>
        Answer,

        /// <summary>Kendiliğinden gelen söz: oturumda sayılı.</summary>
        Chatter,

        /// <summary>Oyuncunun bilmesi gereken şey: her zaman söylenir.</summary>
        Explain
    }

    public sealed class EventRule
    {
        public CompanionId Speaker { get; }
        public Reaction Reaction { get; }
        public SpeechKind Kind { get; }
        public BubbleStyle Style { get; }
        public IReadOnlyList<string> Lines { get; }

        /// <summary>İlk balondan sonra gelen ikinci cümle; yoksa null.</summary>
        public string FollowUp { get; }

        public EventRule(CompanionId speaker, Reaction reaction, SpeechKind kind, BubbleStyle style, string followUp, params string[] lines)
        {
            Speaker = speaker;
            Reaction = reaction;
            Kind = kind;
            Style = style;
            FollowUp = followUp;
            Lines = lines;
        }
    }

    /// <summary>
    /// Bütün oyun içi sözler. Sınır: balon başına en çok 12 kelime. Yer tutuculara ek getirilmez
    /// ("{urun}'i" gibi), çünkü doğru ek kelimeye göre değişir.
    /// </summary>
    public static class DialogueLibrary
    {
        private const string CurrencySuffix = " Yawa";
        private const char NonBreakingSpace = '\u00A0';

        private static readonly Dictionary<CompanionEvent, EventRule> Rules = new Dictionary<CompanionEvent, EventRule>
        {
            [CompanionEvent.Welcome] = Rule(CompanionId.Tombik, Reaction.Greet, SpeechKind.Chatter,
                "Hoş geldin! Çarşı seni bekliyordu.", "Yine buradasın! Kepengi birlikte açalım.", "Günaydın ortak! Bugün ne satıyoruz?"),
            [CompanionEvent.Purchased] = Rule(CompanionId.Tombik, Reaction.Buy, SpeechKind.Answer,
                "{urun} depoda! Şimdi fiyatını kolla.", "Hayırlı olsun! {fiyat} Yawa'ya güzel mal.", "Yanağım doldu, depomuz da!"),
            [CompanionEvent.Listed] = Rule(CompanionId.Tombik, Reaction.ListItem, SpeechKind.Answer,
                "Etiketi astım. Şimdi müşteri bekleriz.", "{urun} tezgâhta. Göz alıcı duruyor!", "İlan ücretini yaktık, gözler tezgâhta."),
            [CompanionEvent.Overpriced] = Rule(CompanionId.Fiyaka, Reaction.Think, SpeechKind.Explain,
                "Piyasanın çok üstü bu. Biraz insen kapışırlar.", "Cesur fiyat! Piyasada {fiyat} Yawa'ya gidiyor."),
            [CompanionEvent.Sold] = Rule(CompanionId.Tombik, Reaction.Sell, SpeechKind.Answer,
                "Satıldı! Kasaya {fiyat} Yawa girdi.", "Bereketini gör! Müşteri memnun gitti.", "İşte esnaflık bu! Sıradaki malı seçelim."),
            [CompanionEvent.FollowedSomeone] = Rule(CompanionId.Tombik, Reaction.Wave, SpeechKind.Answer,
                "Takiptesin! Sezon sıralamasında gözümüz onda.", "İyi komşu iyi ticarettir. Takibe aldık!"),
            [CompanionEvent.GotFollower] = Rule(CompanionId.Telas, Reaction.Followed, SpeechKind.Chatter, BubbleStyle.Shout, null,
                "Müjde! Yeni takipçin var: {kisi}!", "Duydun mu? Tezgâhını takip eden biri var!"),
            [CompanionEvent.SmallLoss] = Rule(CompanionId.Tombik, Reaction.Shrug, SpeechKind.Answer,
                "{miktar} Yawa eksildi. Esnaflıkta olur öyle.", "Bu sefer kâr yok. Sıradakinde çıkarırız."),
            [CompanionEvent.BigLoss] = Rule(CompanionId.Hesna, Reaction.Loss, SpeechKind.Explain, BubbleStyle.Speech,
                "Fiyat düşerken bekle, çıkarken sat. Toparlarız.",
                "{alis} Yawa'ya mal oldu, {fiyat} Yawa'ya sattın.", "Kasadan {miktar} Yawa eksildi, evladım."),
            [CompanionEvent.Tax] = Rule(CompanionId.Hesna, Reaction.Tax, SpeechKind.Explain,
                "Vergi günü. Kasadan {miktar} Yawa çıktı.", "Vergiyi ödedik, evladım. Defterimiz temiz.", "Benim de elim titriyor: {miktar} Yawa vergi."),
            [CompanionEvent.NotEnoughMoney] = Rule(CompanionId.Tombik, Reaction.Reject, SpeechKind.Explain,
                "Kasa yetmiyor. {miktar} Yawa daha lazım.", "Buna gücümüz yetmiyor. Önce bir şey satalım."),
            [CompanionEvent.OfferReceived] = Rule(CompanionId.Fiyaka, Reaction.Offer, SpeechKind.Explain,
                "{kisi} sana {fiyat} Yawa teklif ediyor. Ne dersin?", "Masada {fiyat} Yawa var. Kabul mü?"),
            [CompanionEvent.BrandCreated] = Rule(CompanionId.Tombik, Reaction.Brand, SpeechKind.Explain, BubbleStyle.Shout, null,
                "Tabelayı astık: {marka}! Çarşıya hayırlı olsun!", "Artık kendi markan var, ortak!"),
            [CompanionEvent.NewsUp] = Rule(CompanionId.Telas, Reaction.NewsUp, SpeechKind.Chatter, BubbleStyle.Shout, null,
                "Son dakika! {urun} fiyatı tırmanabilir!", "Koş koş! Çarşıda fiyatlar yükselebilir!"),
            [CompanionEvent.NewsDown] = Rule(CompanionId.Telas, Reaction.NewsDown, SpeechKind.Chatter, BubbleStyle.Shout, null,
                "Eyvah! {urun} fiyatı düşebilir!", "Kötü haber getirdim. Çarşıda fiyatlar inebilir."),
            [CompanionEvent.News] = Rule(CompanionId.Telas, Reaction.Greet, SpeechKind.Chatter, BubbleStyle.Shout, null,
                "Haber var! Pazara bir göz at!", "Taze haber getirdim! Fiyatlar oynayabilir."),
            [CompanionEvent.OrderCompleted] = Rule(CompanionId.Tombik, Reaction.Sell, SpeechKind.Answer,
                "Sipariş teslim! Müşterinin yüzü güldü.", "Söz verdik, yetiştirdik. Aferin bize!"),
            [CompanionEvent.RoyaltyReceived] = Rule(CompanionId.Tombik, Reaction.Sell, SpeechKind.Chatter,
                "Markan biz uyurken bile kazandırıyor!", "Telif geldi. Tabelayı astığımıza değdi!"),
            [CompanionEvent.AidReceived] = Rule(CompanionId.Hesna, Reaction.Greet, SpeechKind.Explain,
                "Komşular el uzattı. Yeniden başlarız, evladım.", "Çarşıda kimse aç kalmaz. Hadi, toparlanalım."),
            [CompanionEvent.SeasonEnding] = Rule(CompanionId.Hesna, Reaction.Think, SpeechKind.Explain,
                "Sezonun bitmesine {gun} gün kaldı. Vitrine bak.", "Sezon bitiyor. Yawa'nı koleksiyona çevirme vakti."),
            [CompanionEvent.SeasonEnded] = Rule(CompanionId.Hesna, Reaction.SeasonEnd, SpeechKind.Explain, BubbleStyle.Speech,
                "Kasa sıfırlandı ama koleksiyonun ve markan seninle.",
                "Bu sezonun defterini kapattım. Eline sağlık!"),
            [CompanionEvent.IdleTip] = Rule(CompanionId.Fiyaka, Reaction.Offer, SpeechKind.Chatter,
                "Çarşı sakin. Tezgâhları gezmenin tam sırası.", "Bir sır: Herkes satarken al, herkes alırken sat.")
        };

        private static readonly Dictionary<CompanionId, string[]> PokeLines = new Dictionary<CompanionId, string[]>
        {
            [CompanionId.Tombik] = new[] { "Hihi! Gıdıklanıyorum!", "Yanağıma dokunma, para dolu!" },
            [CompanionId.Telas] = new[] { "Dur! Tüylerim bozuluyor!", "Acelem var, haber bayatlıyor!" },
            [CompanionId.Hesna] = new[] { "Dur evladım, hesap şaşacak.", "Yavaş yavaş. Acelemiz yok." },
            [CompanionId.Fiyaka] = new[] { "Papyona dikkat, yeni aldım!", "Dokunmak bedava, bu seferlik." }
        };

        public static EventRule Get(CompanionEvent companionEvent) => Rules[companionEvent];
        public static IReadOnlyList<string> GetPokeLines(CompanionId id) => PokeLines[id];

        /// <summary>Yer tutucuları doldurur. Değeri olmayan bir yer tutucu varsa false döner.</summary>
        public static bool TryFormat(string template, EventDetails details, out string text)
        {
            var result = new StringBuilder();
            text = string.Empty;
            for (int i = 0; i < template.Length; i++)
            {
                if (template[i] != '{')
                {
                    result.Append(template[i]);
                    continue;
                }

                int end = template.IndexOf('}', i);
                if (end < 0) throw new FormatException("Kapanmamış yer tutucu: " + template);
                if (!details.TryGet(template.Substring(i + 1, end - i - 1), out string value)) return false;
                result.Append(value);
                i = end;
                // Sayı ile para birimi satır sonunda ayrılmasın ("640 / Yawa'ya").
                if (string.CompareOrdinal(template, end + 1, CurrencySuffix, 0, CurrencySuffix.Length) != 0) continue;
                result.Append(NonBreakingSpace);
                i++;
            }

            text = result.ToString();
            return true;
        }

        private static EventRule Rule(CompanionId speaker, Reaction reaction, SpeechKind kind, params string[] lines) =>
            new EventRule(speaker, reaction, kind, BubbleStyle.Speech, null, lines);

        private static EventRule Rule(CompanionId speaker, Reaction reaction, SpeechKind kind, BubbleStyle style, string followUp,
            params string[] lines) => new EventRule(speaker, reaction, kind, style, followUp, lines);
    }
}
