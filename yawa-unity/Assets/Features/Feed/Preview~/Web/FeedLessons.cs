using System.Collections.Generic;
using Yawa.Companions.Core;
using Yawa.Shared.Contracts;

/// <summary>
/// İlk dakika: fırını aç, sonra ilk satışını yap. Her adım bir iştir, yalnızca sonuncusu okunur. Söylenti, sezon
/// ve tanıdıklar burada anlatılmaz; oyuncu onlarla karşılaştığında ekranın kendisi açıklar. Hedef adları
/// ortaktır: "depo" sekmesi burada sat düğmesi, "dükkân" sekmesi meydandır.
/// </summary>
internal static class FeedLessons
{
    private const float MAX_SALE_WAIT_SECONDS = 60f;

    public static readonly IReadOnlyList<TutorialStep> FirstMinutes = new[]
    {
        new TutorialStep(CompanionId.Tombik, Reaction.Greet, "Hoş geldin! Nermin Teyze fırınını açacak. Depondaki malı ona ver.",
            TutorialTrigger.GoodsGiven, new[] { TutorialTargets.GiveButton, TutorialTargets.ShopTab }),
        new TutorialStep(CompanionId.Tombik, Reaction.PointDown, "Birkaç ekmek eksik kaldı. Toptancı bugün ucuz, hemen al.",
            TutorialTrigger.ItemPurchased, new[] { TutorialTargets.BuyButton, TutorialTargets.ShopTab }),
        new TutorialStep(CompanionId.Tombik, Reaction.PointDown, "Tamamdır, bunları da ver. Bacayı izle!",
            TutorialTrigger.GoodsGiven, new[] { TutorialTargets.GiveButton, TutorialTargets.ShopTab }),
        new TutorialStep(CompanionId.Tombik, Reaction.PointDown, "Fırın artık her sabah ekmek getirecek. Artanı satalım, ortadaki artıya dokun.",
            TutorialTrigger.SellSheetOpened, new[] { TutorialTargets.StorageTab }),
        new TutorialStep(CompanionId.Tombik, Reaction.Think, "Fiyatı ben yazdım, kâr bırakıyor. Satışa koy gitsin!",
            TutorialTrigger.ListingCreated, new[] { TutorialTargets.ListButton, TutorialTargets.StorageTab }),
        new TutorialStep(CompanionId.Tombik, Reaction.Think, "Müşterin yolda. Beklerken Meydan'daki ilanlara göz at, ucuzunu kaçırma.",
            TutorialTrigger.ItemSold, timeoutSeconds: MAX_SALE_WAIT_SECONDS),
        new TutorialStep(CompanionId.Tombik, Reaction.Sell, "İlk satışın! Ucuza al, değerine sat, kasabayı aç. Gerisi sende.",
            TutorialTrigger.Tap, onlyAfter: TutorialTrigger.ItemSold),
    };
}
