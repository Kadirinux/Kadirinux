using System.Collections.Generic;
using System.Linq;
using Yawa.Economy;

namespace Yawa.Session
{
    /// <summary>
    /// Oyuncuyu takip eden tüccarlar. Kârlı satış yaptıkça sıradaki tüccar takibe başlar: ilk takipçi
    /// ilk satışta, sonrakiler her seferinde bir satış daha geç gelir. Ekonomiye etkisi yoktur.
    /// </summary>
    internal sealed class FollowerBook
    {
        private readonly List<string> followerIds;

        public FollowerBook(IEnumerable<string> followerIds, int salesSinceFollower)
        {
            this.followerIds = followerIds.Distinct().ToList();
            SalesSinceFollower = salesSinceFollower;
        }

        public IReadOnlyList<string> FollowerIds => followerIds;

        public int SalesSinceFollower { get; private set; }

        /// <returns>Bu satışla takibe başlayan tüccar; yoksa null.</returns>
        public Trader? RecordProfitableSale(IEnumerable<Trader> traders)
        {
            Trader? candidate = traders.FirstOrDefault(trader =>
                trader.Id != SinglePlayerWorld.PLAYER_ID && !followerIds.Contains(trader.Id));
            if (candidate == null || ++SalesSinceFollower <= followerIds.Count)
            {
                return null;
            }

            SalesSinceFollower = 0;
            followerIds.Add(candidate.Id);
            return candidate;
        }
    }
}
