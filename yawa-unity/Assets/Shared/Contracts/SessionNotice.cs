namespace Yawa.Shared.Contracts
{
    public enum SessionNoticeKind
    {
        SoldWithProfit,
        SoldWithLoss,
        RoyaltyReceived,
        TaxPaid,
        AidReceived,
        NewsPublished,
        SeasonEnded,
    }

    public sealed class SessionNotice
    {
        public SessionNotice(SessionNoticeKind kind, string message, string productId = "", decimal amount = 0m, decimal profit = 0m)
        {
            Kind = kind;
            Message = message;
            ProductId = productId;
            Amount = amount;
            Profit = profit;
        }

        public SessionNoticeKind Kind { get; }

        public string Message { get; }

        /// <summary>İlgili ürün; yoksa boş.</summary>
        public string ProductId { get; }

        /// <summary>Kasaya giren ya da çıkan para; yön Kind ile bellidir. Parasız haberlerde sıfır.</summary>
        public decimal Amount { get; }

        /// <summary>Satışın ücretler düşülmüş kârı; zararda eksi.</summary>
        public decimal Profit { get; }
    }
}
