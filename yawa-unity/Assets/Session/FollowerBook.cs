using System.Linq;
using Yawa.Economy;

namespace Yawa.Session
{
    /// <summary>
    /// Oyuncuyu takip eden tüccarlar. Kârlı satış yaptıkça sıradaki tüccar takibe başlar: ilk takipçi
    /// ilk satışta, sonrakiler her seferinde bir satış daha geç gelir. Takipçi, oyuncunun
    /// tezgâhına daha sık teklif verir.
    /// </summary>
    internal sealed class FollowerBook
    {
        private readonly EconomyEngine engine;

        public FollowerBook(EconomyEngine engine, int salesSinceFollower)
        {
            this.engine = engine;
            SalesSinceFollower = salesSinceFollower;
        }

        public int SalesSinceFollower { get; private set; }

        /// <returns>Bu satışla takibe başlayan tüccar; yoksa null.</returns>
        public Trader? RecordProfitableSale()
        {
            Trader? candidate = engine.State.Traders.Find(trader =>
                trader.Id != SinglePlayerWorld.PLAYER_ID && !engine.IsFollowing(trader.Id, SinglePlayerWorld.PLAYER_ID));
            int followerCount = engine.State.Follows.Count(follow => follow.FollowedId == SinglePlayerWorld.PLAYER_ID);
            if (candidate == null || ++SalesSinceFollower <= followerCount)
            {
                return null;
            }

            SalesSinceFollower = 0;
            engine.Follow(candidate.Id, SinglePlayerWorld.PLAYER_ID);
            return candidate;
        }
    }
}
