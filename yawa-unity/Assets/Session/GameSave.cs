using System.Collections.Generic;
using Yawa.Economy;

namespace Yawa.Session
{
    /// <summary>Kayıt dosyasının içeriği.</summary>
    public sealed class GameSave
    {
        public const int CurrentVersion = 1;

        /// <summary>Biçim uyumsuz değişirse artırılır; eski kayıt yanlış okunmaz.</summary>
        public int Version { get; set; } = CurrentVersion;

        public EconomyState Economy { get; set; } = new EconomyState();

        // Takipler artık Economy.Follows içinde. İki liste eski kaydı açmak için okunur, yenisine boş yazılır.
        public List<string> FollowedTraderIds { get; set; } = new List<string>();

        public List<string> FollowerIds { get; set; } = new List<string>();

        public int SalesSinceFollower { get; set; }
    }
}
