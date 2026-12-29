using System;
using System.Threading.Tasks;

namespace Yawa.Shared.Contracts
{
    /// <summary>
    /// Ekranların oyunla konuştuğu tek kapı. Bugün örnek veri, sonra yerel ekonomi,
    /// en sonunda çevrimiçi pazar aynı arayüzün arkasına geçer; bu yüzden işlemler Task döner.
    /// </summary>
    public interface IGameSession
    {
        GameSnapshot Current { get; }

        /// <summary>
        /// Saat dışında bir şey değişince tetiklenir. Yalnızca saat ilerlediğinde tetiklenmez;
        /// yoksa ekran her saniye yeniden kurulur, basılan düğme ve kaydırma konumu kaybolur.
        /// </summary>
        event Action Changed;

        Task<ActionResult> BuyAsync(string listingId);

        Task<ActionResult> CreateListingAsync(string productId, decimal price);

        Task<ActionResult> CreateBrandAsync(BrandRequest request);

        Task<ActionResult> ToggleFollowAsync(string traderId);

        /// <summary>Zamanı ilerletir ve Current içindeki sezon bilgisini günceller.</summary>
        void Tick(DateTimeOffset now);
    }
}
