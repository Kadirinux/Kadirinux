#nullable enable
namespace Yawa.Economy
{
    /// <summary>Beklenen kural ihlalleri. Oyuncuya gösterilecek metni arayüz seçer.</summary>
    public enum EconomyError
    {
        None,
        TraderNotFound,
        ProductNotFound,
        ListingNotFound,
        OrderNotFound,
        InvalidQuantity,
        InvalidPrice,
        InvalidName,
        NameAlreadyUsed,
        NotEnoughBalance,
        NotEnoughStock,
        QuotaExceeded,
        NotSoldByWholesaler,
        OwnListing,
        NotOwner,
        TooManyListings,
        BrandLimitReached,
        CollectiblesClosed,
        OrderAlreadyCompleted,
        OfferNotFound,
        OfferAlreadyMade,
        TooManyOffers,
        BuyerCannotPay,
        InvalidComment,
        CommentNotFound,
        TooManyComments,
        DreamNotOpen,
        DreamDoesNotNeed,
        StorageFull,

        /// <summary>Yer henüz açılmadı.</summary>
        PlaceClosed,
        PlaceUsedToday,

        /// <summary>Bu iş seçilen malla ya da şu an yapılamaz.</summary>
        WorkNotPossible,
    }

    public readonly struct CommandResult
    {
        private CommandResult(EconomyError error, string? createdId, decimal amount)
        {
            Error = error;
            CreatedId = createdId;
            Amount = amount;
        }

        public EconomyError Error { get; }

        /// <summary>Oluşan ilanın, teklifin, yorumun veya marka ürününün kimliği.</summary>
        public string? CreatedId { get; }

        /// <summary>İşlemde el değiştiren toplam tutar.</summary>
        public decimal Amount { get; }

        public bool IsSuccess => Error == EconomyError.None;

        public static CommandResult Success(decimal amount = 0m, string? createdId = null) =>
            new CommandResult(EconomyError.None, createdId, amount);

        public static CommandResult Failure(EconomyError error) => new CommandResult(error, null, 0m);
    }
}
