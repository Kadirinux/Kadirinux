using System.Linq;
using Yawa.Shared.Contracts;

namespace Yawa.Feed.Core
{
    /// <summary>
    /// Oyun ihtiyaç oldukça açılır: ilk dakikada yalnızca ekmek ve elma konuşulur, yeni mallar onları soran
    /// kasabalıyla gelir. Hepsi eldeki veriden çıkar, kayda ayrı bir şey yazılmaz. Hiçbir mal yasak değildir;
    /// uzak olanlar pazarın altında durur.
    /// </summary>
    public static class Unfolding
    {
        /// <summary>Varlığı bir malın bu kadar katına ulaşan oyuncu onu zaten alıp satabilir.</summary>
        private const decimal COMFORT_RATIO = 2m;

        /// <summary>Marka, gereken paranın yarısı birikince gösterilir; daha erkeni ulaşılmaz bir sayıdan ibarettir.</summary>
        private const decimal BRAND_HINT_SHARE = 0.5m;

        public static bool IsNear(GameSnapshot now, ProductView product)
        {
            switch (product.Kind)
            {
                case ProductKind.Brand:
                    return true;
                case ProductKind.Collection:
                    return false;
                default:
                    return now.GetQuantity(product.Id) > 0
                        || now.TotalAssets >= product.CurrentPrice * COMFORT_RATIO
                        || now.Dreams.Any(dream => (dream.IsOpen || dream.IsCompleted) && (dream.Deeds.Any(deed => deed.ProductId == product.Id) || dream.Needs.Any(need => need.ProductId == product.Id)));
            }
        }

        /// <summary>İlk bina açıldı: oyuncu al, sat, aç döngüsünü gördü. Söylentiler ve tanıdık önerileri bundan sonra gelir.</summary>
        public static bool IsSettled(GameSnapshot now) => now.Dreams.Any(dream => dream.IsCompleted);

        /// <summary>Oyuncunun henüz işine yaramayan malın haberi onu böler; yalnızca pazarında karşılığı olan duyurulur.</summary>
        public static bool IsWorthTelling(GameSnapshot now, SessionNotice notice)
        {
            if (notice.Kind != SessionNoticeKind.RumorHeard && notice.Kind != SessionNoticeKind.NewsPublished)
            {
                return true;
            }

            ProductView? product = now.FindProduct(notice.ProductId);
            return IsSettled(now) && (product == null || IsNear(now, product));
        }

        /// <summary>Koleksiyon vitrini sezon sonunda dolar; bir kez parçası olan oyuncu onu hep görür.</summary>
        public static bool IsShowcaseShown(GameSnapshot now) => now.Season.IsShowcaseOpen
            || now.Products.Any(product => product.Kind == ProductKind.Collection && now.GetQuantity(product.Id) > 0);

        public static bool IsBrandShown(GameSnapshot now) => now.Balance >= now.BrandTerms.RequiredBalance * BRAND_HINT_SHARE;
    }
}
