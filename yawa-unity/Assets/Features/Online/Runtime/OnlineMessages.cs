namespace Yawa.Online
{
    /// <summary>Sunucunun hata adlarını oyuncunun ne yapacağını anlatan cümlelere çevirir.</summary>
    internal static class OnlineMessages
    {
        public const string Offline = "Bağlantı yok. İnternetini kontrol edip yeniden dene.";
        public const string UnknownOutcome = "Bağlantı koptu. İşlem tamamlandıysa birazdan ekranda görürsün.";
        public const string SessionLost = "Oturumun kapandı. Yeniden giriş yapman gerekiyor.";
        public const string ServerError = "Pazar şu an yanıt vermiyor. Biraz sonra yeniden dene.";

        public static string Describe(OnlineProblem problem) => problem switch
        {
            OnlineProblem.Offline => Offline,
            OnlineProblem.SessionLost => SessionLost,
            _ => ServerError,
        };

        public static string Describe(string error) => error switch
        {
            "NotSignedIn" => SessionLost,
            "TraderNotFound" => "Bu tüccar artık pazarda değil.",
            "ProductNotFound" => "Bu ürün artık pazarda değil.",
            "ListingNotFound" => "Bu ilan az önce satıldı.",
            "OrderNotFound" => "Bu siparişin süresi doldu.",
            "OfferNotFound" => "Bu teklif artık geçerli değil.",
            "CommentNotFound" => "Bu yorum silinmiş.",
            "InvalidQuantity" => "Bu kadar adet alınamaz ya da satılamaz.",
            "InvalidPrice" => "Bu fiyat kabul edilmiyor.",
            "InvalidName" => "Bu ad kullanılamaz. 2 ile 20 karakter arasında bir ad dene.",
            "InvalidComment" => "Yorum boş, çok uzun ya da geçersiz.",
            "NameAlreadyUsed" => "Bu ad alınmış, başka bir ad dene.",
            "NotEnoughBalance" => "Paran yetmiyor. Önce depondan bir şey sat.",
            "NotEnoughStock" => "Deponda yeterince yok.",
            "QuotaExceeded" => "Bugünkü hakkın bu kadar. Yarın yine gel.",
            "OwnListing" => "Kendi ilanını satın alamazsın.",
            "NotOwner" => "Bu sana ait değil.",
            "TooManyListings" => "Tezgâhın dolu. Önce bir ilanı geri çek.",
            "BrandLimitReached" => "Daha fazla marka kuramazsın.",
            "CollectiblesClosed" => "Vitrin sezonun son günlerinde açılır.",
            "OrderAlreadyCompleted" => "Bu siparişi zaten teslim ettin.",
            "OfferAlreadyMade" => "Bu ilana zaten teklif verdin, yanıtını bekle.",
            "BuyerCannotPay" => "Alıcının parası yetmedi, mal sende kaldı.",
            "TooManyComments" => "Bu ilana yeterince yazdın.",
            "SideGameUnfinished" => "Oyun yarım kalmış, ödül verilemedi.",
            "TooManyOffers" => "Bekleyen çok teklifin var. Birini geri çek.",
            "TooManyFollows" => "Takip listen dolu.",
            "NewTraderLimit" => "Yeni tüccarlar ilk günlerde yalnızca piyasaya yakın fiyatla ticaret yapabilir.",
            "Blocked" => "Bu tüccar seninle ticaret yapmak istemiyor.",
            "TooFast" => "Biraz yavaş! Birkaç saniye sonra yeniden dene.",
            "SeasonClosing" => "Sezon kapanıyor, yeni sezon birazdan başlıyor.",
            _ => "Bu işlem şu an yapılamıyor.",
        };
    }
}
