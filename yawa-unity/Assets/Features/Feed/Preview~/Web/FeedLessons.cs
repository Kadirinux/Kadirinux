using System.Collections.Generic;
using Yawa.Companions.Core;
using Yawa.Shared.Contracts;

/// <summary>
/// İlk dakika: ilk satışını yap, fırın onunla açılsın. Her adım bir iştir, yalnızca sonuncusu okunur. Söylenti, sezon
/// ve tanıdıklar burada anlatılmaz; oyuncu onlarla karşılaştığında ekranın kendisi açıklar. "Dükkân"
/// sekmesi burada meydandır.
/// </summary>
internal static class FeedLessons
{
    private const float MAX_SALE_WAIT_SECONDS = 60f;

    public static readonly IReadOnlyList<TutorialStep> FirstMinutes = new[]
    {
        new TutorialStep(CompanionId.Tombik, Reaction.Greet, "Hoş geldin! Nermin Teyze fırını açmak için üç ekmek satıldığını görmek istiyor. Hadi satalım.",
            TutorialTrigger.SellSheetOpened, new[] { TutorialTargets.StepButton, TutorialTargets.ShopTab }),
        new TutorialStep(CompanionId.Tombik, Reaction.Think, "Fiyatı ben yazdım, kâr bırakıyor. Satışa koy gitsin!",
            TutorialTrigger.ListingCreated, new[] { TutorialTargets.ListButton, TutorialTargets.StepButton, TutorialTargets.ShopTab }),
        new TutorialStep(CompanionId.Tombik, Reaction.Think, "Müşterin yolda. Beklerken Meydan'daki ilanlara göz at, ucuzunu kaçırma.",
            TutorialTrigger.ItemSold, timeoutSeconds: MAX_SALE_WAIT_SECONDS),
        new TutorialStep(CompanionId.Tombik, Reaction.Sell, "İlk satışın! Ucuza al, değerine sat. Ticaret yaptıkça kasaba açılır, açılan her yer senin için çalışır.",
            TutorialTrigger.Tap, onlyAfter: TutorialTrigger.ItemSold),
    };
}
