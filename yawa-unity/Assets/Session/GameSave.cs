using System.Collections.Generic;
using Yawa.Economy;

namespace Yawa.Session
{
    /// <summary>Kayıt dosyasının içeriği.</summary>
    public sealed class GameSave
    {
        public const int CurrentVersion = 2;

        /// <summary>Biçim değişince artırılır; eskisini <see cref="GameSaveUpgrade"/> çevirir.</summary>
        public int Version { get; set; } = CurrentVersion;

        public EconomyState Economy { get; set; } = new EconomyState();

        // Takipler artık Economy.Follows içinde. İki liste eski kaydı açmak için okunur, yenisine boş yazılır.
        public List<string> FollowedTraderIds { get; set; } = new List<string>();

        public List<string> FollowerIds { get; set; } = new List<string>();

        public int SalesSinceFollower { get; set; }

        /// <summary>Kaydın gerçek zamanı, Unix saniyesi. Eski kayıtta 0'dır; o zaman yokluk hesaplanmaz.</summary>
        public long SavedAt { get; set; }
    }
}
