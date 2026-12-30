using System.Collections.Generic;
using Yawa.Companions.Core;
using Yawa.Shared.Contracts;

/// <summary>
/// İlk dakikalar: önce amaç (bir kasabalının hayali), sonra ona giden yol (sat, al, ver). Hedef adları
/// ortaktır: "depo" sekmesi burada sat düğmesi, "dükkân" sekmesi meydan, "sezon" sekmesi kasabadır.
/// </summary>
internal static class FeedLessons
{
    private const float MAX_SALE_WAIT_SECONDS = 60f;

    public static readonly IReadOnlyList<TutorialStep> FirstMinutes = new[]
    {
        new TutorialStep(CompanionId.Tombik, Reaction.Greet, "Hoş geldin! Ben Tombik. Bu kasaba yıllardır sessiz, onu birlikte canlandıralım.", TutorialTrigger.Tap),
        new TutorialStep(CompanionId.Tombik, Reaction.PointDown, "Nermin Teyze fırınını açmak istiyor. Depondaki ekmekleri ona ver.",
            TutorialTrigger.GoodsGiven, new[] { TutorialTargets.GiveButton, TutorialTargets.DreamCard, TutorialTargets.TownTab }),
        new TutorialStep(CompanionId.Tombik, Reaction.PointDown, "Kalanı için para lazım. Elma satalım, ortadaki artıya dokun.",
            TutorialTrigger.SellSheetOpened, new[] { TutorialTargets.StorageTab }),
        new TutorialStep(CompanionId.Tombik, Reaction.Think, "Fiyatı ben yazdım, kâr bırakıyor. Satışa koy gitsin!",
            TutorialTrigger.ListingCreated, new[] { TutorialTargets.ListButton, TutorialTargets.StorageTab }),
        new TutorialStep(CompanionId.Tombik, Reaction.PointDown, "Müşteri gelene kadar pazara bakalım.",
            TutorialTrigger.MarketOpened, new[] { TutorialTargets.MarketTab }),
        new TutorialStep(CompanionId.Fiyaka, Reaction.Offer, "Ben Fiyaka! Toptancı ucuza verir. İster sat, ister kasabaya bağışla.",
            TutorialTrigger.ItemPurchased, new[] { TutorialTargets.BuyButton, TutorialTargets.ProductCard, TutorialTargets.MarketTab }),
        new TutorialStep(CompanionId.Tombik, Reaction.Think, "İyi seçim. İlk müşterin birazdan gelir.",
            TutorialTrigger.ItemSold, timeoutSeconds: MAX_SALE_WAIT_SECONDS),
        new TutorialStep(CompanionId.Tombik, Reaction.Sell, "İlk satışın! Kârlı sattıkça takipçin artar.",
            TutorialTrigger.Tap, onlyAfter: TutorialTrigger.ItemSold),
        new TutorialStep(CompanionId.Telas, Reaction.Wave, "Ben Telaş! Fiyat etiketleri meydanda asılı, gözün üstünde olsun!",
            TutorialTrigger.Tap, new[] { TutorialTargets.News, TutorialTargets.ShopTab }, BubbleStyle.Shout),
        new TutorialStep(CompanionId.Hesna, Reaction.FidgetGlasses, "Ben Hesna. Sezon bitince kasa sıfırlanır ama kasabaya verdiğin hep kalır.",
            TutorialTrigger.Tap),
        new TutorialStep(CompanionId.Tombik, Reaction.Brand, "Şimdi fırını bitir. Bacası tütünce ne olacağını merak ediyorum!", TutorialTrigger.Tap),
    };
}
