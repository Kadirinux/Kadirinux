using System.Linq;
using Yawa.Economy;
using Yawa.Shared.Contracts;

namespace Yawa.Session
{
    /// <summary>Biten sezonu, kalan ve sıfırlananlarla birlikte oyuncuya anlatılacak biçime çevirir.</summary>
    internal static class SeasonRecapFactory
    {
        public static SeasonRecapView? Create(SinglePlayerWorld world)
        {
            SeasonResult? season = world.Engine.State.PastSeasons.LastOrDefault();
            SeasonRecap? recap = season?.Recaps.Find(item => item.TraderId == SinglePlayerWorld.PLAYER_ID);
            if (season == null || recap == null)
            {
                return null;
            }

            EconomyEngine engine = world.Engine;
            SeasonStanding mine = season.Standings.First(standing => standing.TraderId == SinglePlayerWorld.PLAYER_ID);
            int brandCount = engine.State.Products.Count(product => product.CreatorId == SinglePlayerWorld.PLAYER_ID);
            int collectibleCount = world.Player.Inventory
                .Where(entry => engine.FindProduct(entry.Key)?.Category == ProductCategory.Collectible)
                .Sum(entry => entry.Value.Quantity);
            return new SeasonRecapView(
                season.SeasonNumber,
                mine.Rank,
                season.Standings.Count,
                mine.Score,
                recap.BestSale?.ProductId ?? string.Empty,
                recap.BestSale?.Quantity ?? 0,
                recap.BestSale?.Profit ?? 0m,
                recap.GoodsGiven,
                recap.OrdersDelivered,
                recap.CompletedDreamIds,
                recap.ResetBalance,
                recap.ResetGoods,
                engine.Config.Dreams.Count(dream => engine.IsDreamCompleted(world.Player, dream.Id)),
                engine.State.Follows.Count(link => link.FollowedId == SinglePlayerWorld.PLAYER_ID),
                brandCount + collectibleCount);
        }
    }
}
