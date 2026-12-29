using Yawa.Economy;

namespace Yawa.Session
{
    /// <summary>Kural ihlallerini oyuncunun ne yapacağını anlatan cümlelere çevirir.</summary>
    internal static class EconomyMessages
    {
        public static string Describe(EconomyError error) => error switch
        {
            EconomyError.ListingNotFound => "Bu ilan az önce satıldı.",
            EconomyError.OrderNotFound => "Bu siparişin süresi doldu.",
            EconomyError.InvalidQuantity => "Bu kadar adet alınamaz ya da satılamaz.",
            EconomyError.InvalidPrice => "Bu fiyat kabul edilmiyor.",
            EconomyError.InvalidName => "Bu ad kullanılamaz.",
            EconomyError.NameAlreadyUsed => "Bu ad alınmış, başka bir ad dene.",
            EconomyError.NotEnoughBalance => "Paran yetmiyor. Önce depondan bir şey sat.",
            EconomyError.NotEnoughStock => "Deponda yeterince yok.",
            EconomyError.QuotaExceeded => "Bugünkü hakkın bu kadar. Yarın yine gel.",
            EconomyError.NotSoldByWholesaler => "Toptancı bu ürünü satmıyor.",
            EconomyError.OwnListing => "Kendi ilanını satın alamazsın.",
            EconomyError.NotOwner => "Bu sana ait değil.",
            EconomyError.TooManyListings => "Tezgâhın dolu. Önce bir ilanı geri çek.",
            EconomyError.BrandLimitReached => "Daha fazla marka kuramazsın.",
            EconomyError.CollectiblesClosed => "Vitrin sezonun son günlerinde açılır.",
            EconomyError.OrderAlreadyCompleted => "Bu siparişi zaten teslim ettin.",
            _ => "Bu işlem şu an yapılamıyor.",
        };
    }
}
