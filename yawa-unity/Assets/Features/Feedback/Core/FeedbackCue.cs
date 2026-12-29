namespace Yawa.Feedback.Core
{
    /// <summary>Oyuncunun görmesi, duyması ve hissetmesi gereken anlar.</summary>
    public enum FeedbackCue
    {
        Tap,
        TabTap,
        Purchased,
        Listed,
        ListingCancelled,
        Sold,
        SmallLoss,
        BigLoss,
        OrderCompleted,
        Followed,
        Unfollowed,
        FollowerGained,
        RoyaltyReceived,
        TaxPaid,
        AidReceived,
        NewsPublished,
        BrandCreated,
        SeasonEnded,
        Rejected,
    }

    public enum HapticCue
    {
        /// <summary>Düğmeye değme.</summary>
        Tick,

        /// <summary>İşlem tamamlandı.</summary>
        Confirm,

        /// <summary>Mühür, damga ve büyük zarar.</summary>
        Heavy,

        /// <summary>İşlem geri çevrildi.</summary>
        Reject,
    }
}
