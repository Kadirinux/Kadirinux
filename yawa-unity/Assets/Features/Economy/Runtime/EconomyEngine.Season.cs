#nullable enable
using System;
using System.Linq;

namespace Yawa.Economy
{
    /// <summary>Sezonun oyuncuya anlatılacak yanları: en iyi satış, verilenler ve sıfırlananlar.</summary>
    public sealed partial class EconomyEngine
    {
        /// <summary>
        /// Müşteriler malı teker teker aldığı için en iyi satış tek alışveriş değil, bir ilanın bütün kazancıdır.
        /// </summary>
        private static void RememberBestSale(Trader seller, Listing listing, int quantity, decimal profit)
        {
            listing.SoldQuantity += quantity;
            listing.EarnedProfit += profit;
            if (listing.EarnedProfit > (seller.BestSaleThisSeason?.Profit ?? 0m))
            {
                seller.BestSaleThisSeason = new BestSale
                {
                    ProductId = listing.ProductId,
                    Quantity = listing.SoldQuantity,
                    Profit = Money.Round(listing.EarnedProfit),
                };
            }
        }

        private SeasonRecap CreateRecap(Trader trader) => new SeasonRecap
        {
            TraderId = trader.Id,
            BestSale = trader.BestSaleThisSeason,
            GoodsGiven = trader.GoodsGivenThisSeason,
            OrdersDelivered = trader.OrderCountThisSeason,
            CompletedDreamIds = trader.DreamsThisSeason.ToList(),
            ResetBalance = trader.Balance,
            ResetGoods = trader.Inventory.Where(entry => GetProduct(entry.Key).Category != ProductCategory.Collectible).Sum(entry => entry.Value.Quantity)
                + State.Listings.Where(listing => listing.SellerId == trader.Id && GetProduct(listing.ProductId).Category != ProductCategory.Collectible).Sum(listing => listing.Quantity),
        };

        private static void ClearSeasonRecords(Trader trader)
        {
            trader.DonatedThisSeason = 0m;
            trader.OrdersThisSeason = 0m;
            trader.GoodsGivenThisSeason = 0;
            trader.OrderCountThisSeason = 0;
            trader.DreamsThisSeason.Clear();
            trader.BestSaleThisSeason = null;
        }
    }
}
