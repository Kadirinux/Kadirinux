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
        FollowerGained,

        /// <summary>Bir kasabalının hayali gerçekleşti.</summary>
        DreamCompleted,

        /// <summary>Yeni söylenti çıktı; olay gerçekleşmeden önce hazırlanma fırsatı.</summary>
        RumorHeard,

        /// <summary>Açılmış bir yerin sahibi yeni bir şey istiyor.</summary>
        ChapterOpened,

        ChapterCompleted,

        /// <summary>Komşu köye yollanan mal satıldı, kamyon parayı getirdi.</summary>
        TruckReturned,
    }

    public sealed class SessionNotice
    {
        public SessionNotice(SessionNoticeKind kind, string message, string productId = "", decimal amount = 0m, decimal profit = 0m, string personName = "")
        {
            Kind = kind;
            Message = message;
            ProductId = productId;
            Amount = amount;
            Profit = profit;
            PersonName = personName;
        }

        public SessionNoticeKind Kind { get; }

        public string Message { get; }

        /// <summary>İlgili ürün; yoksa boş.</summary>
        public string ProductId { get; }

        /// <summary>Kasaya giren ya da çıkan para; yön Kind ile bellidir. Parasız haberlerde sıfır.</summary>
        public decimal Amount { get; }

        /// <summary>Satışın ücretler düşülmüş kârı; zararda eksi.</summary>
        public decimal Profit { get; }

        /// <summary>Haberdeki tüccar; yoksa boş.</summary>
        public string PersonName { get; }
    }
}
