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
        public SessionNotice(SessionNoticeKind kind, string message, string productId = "")
        {
            Kind = kind;
            Message = message;
            ProductId = productId;
        }

        public SessionNoticeKind Kind { get; }

        public string Message { get; }

        /// <summary>İlgili ürün; yoksa boş.</summary>
        public string ProductId { get; }
    }
}
