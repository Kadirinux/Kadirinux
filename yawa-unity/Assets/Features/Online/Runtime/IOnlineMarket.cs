using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Yawa.Shared.Contracts;

namespace Yawa.Online
{
    /// <summary>
    /// Yalnızca gerçek oyuncularla anlam kazanan işlemler. Ekranlar IGameSession'a ek olarak bunu kullanır.
    /// </summary>
    public interface IOnlineMarket
    {
        /// <summary>Bağlantı koptuğunda ya da geri geldiğinde tetiklenir.</summary>
        event Action ConnectionChanged;

        /// <summary>Son denemedeki sorun; bağlantı iyiyse null.</summary>
        OnlineProblem? Problem { get; }

        /// <summary>IGameSession.Current ile birlikte yenilenir.</summary>
        OnlineSnapshot Online { get; }

        /// <summary>Kendi yorumunu ya da kendi ilanındaki bir yorumu siler.</summary>
        Task<ActionResult> DeleteCommentAsync(string commentId);

        Task<ActionResult> ReportCommentAsync(string commentId);

        Task<ActionResult> SetBlockedAsync(string traderId, bool isBlocked);

        /// <summary>Hesabı ve bütün verisini geri dönüşsüz siler.</summary>
        Task<ActionResult> DeleteAccountAsync();
    }

    /// <summary>Ortak görüntüde yeri olmayan çevrimiçi bilgiler.</summary>
    public sealed class OnlineSnapshot
    {
        public OnlineSnapshot(
            int rank,
            bool isNewTrader,
            IReadOnlyDictionary<string, string> sellerIds,
            IReadOnlyDictionary<string, string> authorIds,
            IReadOnlyCollection<string> blockedTraderIds)
        {
            Rank = rank;
            IsNewTrader = isNewTrader;
            SellerIds = sellerIds;
            AuthorIds = authorIds;
            BlockedTraderIds = blockedTraderIds;
        }

        /// <summary>Bütün oyuncular arasındaki sıra; ekrandaki listede ilk yirmi vardır.</summary>
        public int Rank { get; }

        /// <summary>İlk günlerde piyasadan uzak fiyatla ticaret kapalıdır.</summary>
        public bool IsNewTrader { get; }

        /// <summary>İlan kimliğinden satıcı kimliğine; takip ve engelleme bununla yapılır.</summary>
        public IReadOnlyDictionary<string, string> SellerIds { get; }

        /// <summary>Yorum kimliğinden yazar kimliğine.</summary>
        public IReadOnlyDictionary<string, string> AuthorIds { get; }

        public IReadOnlyCollection<string> BlockedTraderIds { get; }
    }
}
