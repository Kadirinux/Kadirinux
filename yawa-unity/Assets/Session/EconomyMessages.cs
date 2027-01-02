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
            EconomyError.TooManyListings => "Çok ilanın var. Önce birini geri çek.",
            EconomyError.BrandLimitReached => "Daha fazla marka kuramazsın.",
            EconomyError.CollectiblesClosed => "Vitrin sezonun son günlerinde açılır.",
            EconomyError.OrderAlreadyCompleted => "Bu siparişi zaten teslim ettin.",
            EconomyError.OfferNotFound => "Bu teklif artık geçerli değil.",
            EconomyError.OfferAlreadyMade => "Bu ilana zaten teklif verdin, yanıtını bekle.",
            EconomyError.TooManyOffers => "Bekleyen çok teklifin var. Birini geri çek.",
            EconomyError.BuyerCannotPay => "Alıcının parası yetmedi, mal sende kaldı.",
            EconomyError.InvalidComment => "Yorum boş, çok uzun ya da geçersiz.",
            EconomyError.CommentNotFound => "Bu yorum silinmiş.",
            EconomyError.TooManyComments => "Bu ilana yeterince yazdın.",
            EconomyError.DreamNotOpen => "Sıra henüz bu hayalde değil.",
            EconomyError.StorageFull => "Deponda yer kalmadı. Mal sat ya da kasabada bina aç, depon büyüsün.",
            EconomyError.PlaceClosed => "Burası henüz açılmadı.",
            EconomyError.PlaceUsedToday => "Bugünlük bu kadar. Yarın yine gel.",
            EconomyError.WorkNotPossible => "Bu mal bugün olmaz, başkasını seç.",
            EconomyError.DreamDoesNotNeed => "Buna artık gerek kalmadı.",
            _ => "Bu işlem şu an yapılamıyor.",
        };
    }
}
