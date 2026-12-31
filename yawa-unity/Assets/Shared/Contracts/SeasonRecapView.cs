using System.Collections.Generic;

namespace Yawa.Shared.Contracts
{
    /// <summary>Biten sezonun kutlamasında gösterilenler.</summary>
    public sealed class SeasonRecapView
    {
        public SeasonRecapView(
            int number,
            int rank,
            int traderCount,
            decimal points,
            string bestProductId,
            int bestQuantity,
            decimal bestProfit,
            int goodsGiven,
            int ordersDelivered,
            IReadOnlyList<string> completedDreamIds,
            decimal resetBalance,
            int resetGoods,
            int keptPlaces,
            int keptFollowers,
            int keptTreasures)
        {
            Number = number;
            Rank = rank;
            TraderCount = traderCount;
            Points = points;
            BestProductId = bestProductId;
            BestQuantity = bestQuantity;
            BestProfit = bestProfit;
            GoodsGiven = goodsGiven;
            OrdersDelivered = ordersDelivered;
            CompletedDreamIds = completedDreamIds;
            ResetBalance = resetBalance;
            ResetGoods = resetGoods;
            KeptPlaces = keptPlaces;
            KeptFollowers = keptFollowers;
            KeptTreasures = keptTreasures;
        }

        public int Number { get; }

        public int Rank { get; }

        public int TraderCount { get; }

        public decimal Points { get; }

        /// <summary>En kârlı ilanın malı; sezonda kârlı satış yoksa boş.</summary>
        public string BestProductId { get; }

        public int BestQuantity { get; }

        public decimal BestProfit { get; }

        public int GoodsGiven { get; }

        public int OrdersDelivered { get; }

        public IReadOnlyList<string> CompletedDreamIds { get; }

        public decimal ResetBalance { get; }

        public int ResetGoods { get; }

        public int KeptPlaces { get; }

        public int KeptFollowers { get; }

        /// <summary>Koleksiyon parçaları ve markalar.</summary>
        public int KeptTreasures { get; }
    }
}
