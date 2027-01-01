#nullable enable
namespace Yawa.Economy
{
    public enum EconomyEventType
    {
        WholesaleBought,
        ListingCreated,
        ListingCancelled,
        ListingBought,

        /// <summary>TraderId'nin ilanı satıldı. Profit eksiyse zarar animasyonu oynatılır.</summary>
        ListingSold,
        RoyaltyReceived,
        OrderCompleted,
        OrdersRefreshed,
        BrandCreated,
        Produced,
        CollectibleBought,
        TaxPaid,
        AidReceived,

        /// <summary>Açtığı bina TraderId'ye mal bıraktı; SubjectId hayalin kimliğidir.</summary>
        MorningGoodsReceived,
        NewsPublished,

        /// <summary>Yeni söylenti çıktı; SubjectId söylentinin kimliğidir.</summary>
        RumorHeard,
        DayStarted,
        SeasonEnded,

        /// <summary>TraderId'nin ilanına teklif geldi.</summary>
        OfferReceived,

        /// <summary>TraderId'nin verdiği teklif kabul edildi, mal deposunda.</summary>
        OfferAccepted,
        OfferRejected,

        /// <summary>Teklif yanıtsız düştü: süresi doldu, mal satıldı ya da ilan kalktı.</summary>
        OfferClosed,

        /// <summary>TraderId'nin ilanına yorum ya da yorumuna yanıt geldi.</summary>
        CommentReceived,
        SideGameRewarded,

        /// <summary>TraderId bir kasabalının hayalini tamamladı; SubjectId hayalin kimliğidir.</summary>
        DreamCompleted,

        /// <summary>Açılmış bir yerin devam dileği bugün açıldı; SubjectId dileğin kimliğidir.</summary>
        ChapterOpened,
        ChapterCompleted,
    }

    /// <summary>Arayüzün animasyon ve diyalog için dinlediği olay.</summary>
    public sealed class EconomyEvent
    {
        public EconomyEvent(
            EconomyEventType type,
            int hour,
            string? traderId = null,
            string? productId = null,
            int quantity = 0,
            decimal amount = 0m,
            decimal profit = 0m,
            string? counterpartyId = null,
            string? subjectId = null)
        {
            Type = type;
            Hour = hour;
            TraderId = traderId;
            ProductId = productId;
            Quantity = quantity;
            Amount = amount;
            Profit = profit;
            CounterpartyId = counterpartyId;
            SubjectId = subjectId;
        }

        public EconomyEventType Type { get; }
        public int Hour { get; }
        public string? TraderId { get; }
        public string? ProductId { get; }
        public int Quantity { get; }
        public decimal Amount { get; }
        public decimal Profit { get; }

        /// <summary>Karşı taraftaki tüccar; müşteri veya sistemse null.</summary>
        public string? CounterpartyId { get; }

        /// <summary>İlgili teklifin veya yorumun kimliği.</summary>
        public string? SubjectId { get; }
    }
}
