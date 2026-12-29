namespace Yawa.Shared.Contracts
{
    public enum SocialNoticeKind
    {
        OfferReceived,
        OfferAccepted,
        OfferRejected,

        /// <summary>Teklif yanıtsız düştü: süresi doldu ya da ilan kalktı.</summary>
        OfferClosed,
        CommentReceived,

        /// <summary>Takip edilen tüccar piyasanın altında ilan açtı.</summary>
        BargainListed,
    }

    /// <summary>Başka bir tüccarın yaptığı ve oyuncuyu ilgilendiren hareket.</summary>
    public sealed class SocialNotice
    {
        public SocialNotice(SocialNoticeKind kind, string message, string productId, string personName, decimal amount = 0m)
        {
            Kind = kind;
            Message = message;
            ProductId = productId;
            PersonName = personName;
            Amount = amount;
        }

        public SocialNoticeKind Kind { get; }

        public string Message { get; }

        public string ProductId { get; }

        /// <summary>Hareketi yapan tüccar; süre dolmasında boş.</summary>
        public string PersonName { get; }

        /// <summary>Teklifin toplam tutarı; yorumda sıfır.</summary>
        public decimal Amount { get; }
    }
}
