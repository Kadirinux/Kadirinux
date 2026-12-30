using System.Collections.Generic;
using Yawa.Companions.Core;
using Yawa.Shared.Contracts;

/// <summary>
/// Sosyal medya görünümünün ilk dakikaları. Hedef adları ortaktır: "depo" sekmesi burada paylaş düğmesi,
/// "pazar" sekmesi keşfet, "dükkân" sekmesi akıştır.
/// </summary>
internal static class FeedLessons
{
    private const float MAX_SALE_WAIT_SECONDS = 60f;

    public static readonly IReadOnlyList<TutorialStep> FirstMinutes = new[]
    {
        new TutorialStep(CompanionId.Tombik, Reaction.Greet, "Hoş geldin! Ben Tombik. Burada herkes paylaşır, herkes satar.", TutorialTrigger.Tap),
        new TutorialStep(CompanionId.Tombik, Reaction.PointDown, "İlk gönderini paylaşalım. Ortadaki artıya dokun.",
            TutorialTrigger.SellSheetOpened, new[] { TutorialTargets.StorageTab }),
        new TutorialStep(CompanionId.Tombik, Reaction.Think, "Fiyatı ben yazdım, kâr bırakıyor. Paylaş gitsin!",
            TutorialTrigger.ListingCreated, new[] { TutorialTargets.ListButton, TutorialTargets.StorageTab }),
        new TutorialStep(CompanionId.Tombik, Reaction.PointDown, "Müşteri gelene kadar gündeme bakalım.",
            TutorialTrigger.MarketOpened, new[] { TutorialTargets.MarketTab }),
        new TutorialStep(CompanionId.Fiyaka, Reaction.Offer, "Ben Fiyaka! Toptancıdan ucuza al, sonra paylaşıp sat.",
            TutorialTrigger.ItemPurchased, new[] { TutorialTargets.BuyButton, TutorialTargets.ProductCard, TutorialTargets.MarketTab }),
        new TutorialStep(CompanionId.Tombik, Reaction.Think, "İyi seçim. İlk müşterin birazdan gelir.",
            TutorialTrigger.ItemSold, timeoutSeconds: MAX_SALE_WAIT_SECONDS),
        new TutorialStep(CompanionId.Tombik, Reaction.Sell, "İlk satışın! Kârlı sattıkça takipçin artar.",
            TutorialTrigger.Tap, onlyAfter: TutorialTrigger.ItemSold),
        new TutorialStep(CompanionId.Telas, Reaction.Wave, "Ben Telaş! Fiyat hikâyeleri akışın en üstünde, kaçırma!",
            TutorialTrigger.Tap, new[] { TutorialTargets.News, TutorialTargets.ShopTab }, BubbleStyle.Shout),
        new TutorialStep(CompanionId.Hesna, Reaction.FidgetGlasses, "Ben Hesna. Sezon bitince kasa sıfırlanır, koleksiyonun profilinde kalır.",
            TutorialTrigger.Tap),
        new TutorialStep(CompanionId.Tombik, Reaction.Brand, "Pazarlık için tüccarlara mesaj at. Kolay gelsin!", TutorialTrigger.Tap),
    };
}
