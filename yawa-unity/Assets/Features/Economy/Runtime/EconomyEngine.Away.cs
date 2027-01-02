#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Economy
{
    /// <summary>Oyuncu yokken pazar durur, yalnızca tezgâhtaki malına bakan birkaç müşteri gelir.</summary>
    public sealed partial class EconomyEngine
    {
        /// <summary>
        /// Tezgâhtaki malları, en çok bir oyun günlük müşteriye satar. Fiyat, haber, vergi ve sezon ilerlemez;
        /// yokluk hiçbir şey kaybettirmez.
        /// </summary>
        /// <param name="share">En uzun yokluğun ne kadarı geçti, 0 ile 1 arası.</param>
        public void SellWhileAway(string traderId, decimal share)
        {
            Trader? trader = FindTrader(traderId);
            if (trader == null)
            {
                return;
            }

            // Hak, oynanan oyun gününe bağlıdır: cihaz saatini ileri geri almak ikinci kez satış getirmez.
            decimal granted = Math.Min(Clamp(share, 0m, 1m), 1m - trader.AwayShareUsedToday);
            if (granted <= 0m)
            {
                return;
            }

            trader.AwayShareUsedToday += granted;
            List<string> productIds = State.Listings
                .Where(listing => listing.SellerId == traderId)
                .Select(listing => listing.ProductId)
                .Distinct()
                .ToList();
            foreach (string productId in productIds)
            {
                ServeAwayCustomers(traderId, GetProduct(productId), granted);
            }

            State.RandomState = random.State;
        }

        private void ServeAwayCustomers(string traderId, ProductState product, decimal share)
        {
            if (product.Category == ProductCategory.Collectible)
            {
                return;
            }

            // Satışlar tek ana sığdığı için talep sayılsaydı dönüşte fiyat yapay biçimde fırlardı.
            decimal demandBefore = product.RecentDemand;
            int customers = DrawCustomerCount(product.DailyCustomers * Config.AwayCustomerDays * share);
            for (int index = 0; index < customers; index++)
            {
                Listing? cheapest = State.Listings
                    .Where(listing => listing.SellerId == traderId && listing.ProductId == product.Id)
                    .OrderBy(listing => listing.UnitPrice)
                    .FirstOrDefault();
                if (cheapest == null)
                {
                    break;
                }

                if (random.Chance(GetPurchaseChance(cheapest.UnitPrice / product.CurrentPrice)))
                {
                    SettleSale(cheapest, 1, null, cheapest.UnitPrice);
                }
            }

            product.RecentDemand = demandBefore;
        }
    }
}
