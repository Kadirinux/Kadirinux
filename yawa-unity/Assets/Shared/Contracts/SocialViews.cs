using System;

namespace Yawa.Shared.Contracts
{
    /// <summary>Yanıt bekleyen, oyuncunun aldığı ya da verdiği teklif.</summary>
    public sealed class OfferView
    {
        public OfferView(string id, string listingId, string productId, string buyerName, string sellerName, int quantity, decimal unitPrice, bool isMine, int hoursLeft)
        {
            Id = id;
            ListingId = listingId;
            ProductId = productId;
            BuyerName = buyerName;
            SellerName = sellerName;
            Quantity = quantity;
            UnitPrice = unitPrice;
            IsMine = isMine;
            HoursLeft = hoursLeft;
        }

        public string Id { get; }

        public string ListingId { get; }

        public string ProductId { get; }

        public string BuyerName { get; }

        public string SellerName { get; }

        public int Quantity { get; }

        public decimal UnitPrice { get; }

        /// <summary>Teklifi oyuncu mu verdi? Değilse oyuncu yanıtlayacak.</summary>
        public bool IsMine { get; }

        /// <summary>Teklif düşmeden kalan oyun saati.</summary>
        public int HoursLeft { get; }

        public decimal Total => UnitPrice * Quantity;
    }

    public sealed class CommentView
    {
        public CommentView(string id, string listingId, string authorName, string text, string replyToId, bool isMine)
        {
            Id = id;
            ListingId = listingId;
            AuthorName = authorName;
            Text = text;
            ReplyToId = replyToId;
            IsMine = isMine;
        }

        public string Id { get; }

        public string ListingId { get; }

        public string AuthorName { get; }

        public string Text { get; }

        /// <summary>Yanıtladığı yorum; ilk yorumda boş.</summary>
        public string ReplyToId { get; }

        public bool IsMine { get; }
    }

    /// <summary>"Bağla Sat" yan oyununun sıradaki eli ve bugün kalan ödülü.</summary>
    public sealed class SideGameView
    {
        public SideGameView(ulong seed, decimal remainingReward, decimal dailyLimit)
        {
            Seed = seed;
            RemainingReward = Math.Max(0m, remainingReward);
            DailyLimit = dailyLimit;
        }

        /// <summary>Sıradaki elin tohumu; el bitmeden değişmez, çıkıp girerek iyi tahta aranamaz.</summary>
        public ulong Seed { get; }

        public decimal RemainingReward { get; }

        public decimal DailyLimit { get; }

        /// <summary>Ödül bitince oyun yine oynanabilir, yalnızca para vermez.</summary>
        public bool HasReward => RemainingReward > 0m;
    }
}
