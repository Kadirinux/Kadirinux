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
        NewsPublished,
        DayStarted,
        SeasonEnded,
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
            string? counterpartyId = null)
        {
            Type = type;
            Hour = hour;
            TraderId = traderId;
            ProductId = productId;
            Quantity = quantity;
            Amount = amount;
            Profit = profit;
            CounterpartyId = counterpartyId;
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
    }
}
