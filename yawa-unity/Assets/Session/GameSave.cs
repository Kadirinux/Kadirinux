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

        public List<string> FollowedTraderIds { get; set; } = new List<string>();

        /// <summary>Oyuncuyu takip edenler. Eski kayıtta yoktur, boş başlar.</summary>
        public List<string> FollowerIds { get; set; } = new List<string>();

        public int SalesSinceFollower { get; set; }
    }
}
