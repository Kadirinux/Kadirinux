using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Yawa.Shared.Contracts
{
    /// <summary>
    /// Ekranların oyunla konuştuğu tek kapı. Bugün yerel ekonomi, ileride çevrimiçi pazar
    /// aynı arayüzün arkasına geçer; bu yüzden işlemler Task döner.
    /// </summary>
    public interface IGameSession
    {
        GameSnapshot Current { get; }

        /// <summary>Current yenilendiğinde tetiklenir.</summary>
        event Action Changed;

        /// <summary>Oyuncu bir şey yapmadan olanlar: satış, vergi, haber, sezon sonu.</summary>
        event Action<SessionNotice> NoticeRaised;

        /// <summary>Diğer tüccarların oyuncuyu ilgilendiren hareketleri: teklif, yorum, takip edilenin ilanı.</summary>
        event Action<SocialNotice> SocialRaised;

        Task<ActionResult> BuyAsync(string listingId, int quantity);

        /// <summary>Ürünü kaynağından alır: toptancı, kendi atölyen veya sezon vitrini.</summary>
        Task<ActionResult> RestockAsync(string productId, int quantity);

        Task<ActionResult> CreateListingAsync(string productId, int quantity, decimal unitPrice);

        Task<ActionResult> CancelListingAsync(string listingId);

        Task<ActionResult> CompleteOrderAsync(string orderId);

        Task<ActionResult> CreateBrandAsync(BrandRequest request);

        Task<ActionResult> ToggleFollowAsync(string traderId);

        /// <summary>İlana, ilan fiyatının altında teklif verir.</summary>
        Task<ActionResult> MakeOfferAsync(string listingId, int quantity, decimal unitPrice);

        /// <summary>Oyuncunun ilanına gelen teklifi kabul ya da reddeder.</summary>
        Task<ActionResult> AnswerOfferAsync(string offerId, bool isAccepted);

        Task<ActionResult> WithdrawOfferAsync(string offerId);

        /// <summary>İlana yorum yazar; <paramref name="replyToId"/> verilirse o yorumu yanıtlar.</summary>
        Task<ActionResult> CommentAsync(string listingId, string text, string? replyToId = null);

        /// <summary>Depodaki malı, açılmış bir yerin devam dileğine verir.</summary>
        Task<ActionResult> ContributeAsync(string dreamId, string productId, int quantity);

        /// <summary>Açılmış bir yerin günlük işini yaptırır. Mal seçtiren işlerde <paramref name="productId"/> gerekir.</summary>
        Task<ActionResult> UsePlaceAsync(string placeId, string productId = "");

        /// <summary>Biten yan oyunun hamlelerini gönderir; ödül hamlelerden yeniden hesaplanır.</summary>
        Task<ActionResult> FinishSideGameAsync(IReadOnlyList<IReadOnlyList<int>> moves);

        /// <summary>İlan açmadan önce ücreti, olası kârı ve satılma ihtimalini hesaplar.</summary>
        ListingQuote GetListingQuote(string productId, int quantity, decimal unitPrice);

        /// <summary>Oyunun açık kaldığı gerçek süreyi işler.</summary>
        void Tick(TimeSpan elapsed);
    }
}
