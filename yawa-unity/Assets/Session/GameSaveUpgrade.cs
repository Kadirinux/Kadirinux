using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Yawa.Economy;
using Yawa.Shared.Text;

namespace Yawa.Session
{
    /// <summary>
    /// Eski kaydı bugünkü kurallara çevirir. Sürüm 2'de kuruş kalktı ve bütün tutarlar on katına çıktı:
    /// 2,13 Yawa'lık ekmek 21 Yawa oldu. Oyuncunun zenginliği ve sırası değişmez.
    /// </summary>
    public static class GameSaveUpgrade
    {
        private const int WHOLE_MONEY_VERSION = 2;
        private const decimal MONEY_SCALE = 10m;

        private static readonly Regex MoneyInText = new Regex(@"(\d+(?:\.\d{3})*(?:,\d+)?) Yawa", RegexOptions.CultureInvariant);

        public static bool CanOpen(GameSave save) => save.Version >= 1 && save.Version <= GameSave.CurrentVersion;

        /// <summary>Kaydı yerinde günceller; güncel kayda dokunmaz.</summary>
        public static void Apply(GameSave save)
        {
            if (save.Version < WHOLE_MONEY_VERSION)
            {
                ScaleMoney(save.Economy);
            }

            save.Version = GameSave.CurrentVersion;
        }

        public static decimal ScaleAmount(decimal amount) => Math.Round(amount * MONEY_SCALE, MidpointRounding.AwayFromZero);

        /// <summary>Eski sohbetteki "Son fiyatım 8,5 Yawa" sözünü de çevirir; yoksa oyuncu yanlış teklif verirdi.</summary>
        public static string ScaleText(string text) => MoneyInText.Replace(text, match =>
        {
            string number = match.Groups[1].Value.Replace(".", string.Empty).Replace(',', '.');
            return decimal.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal amount)
                ? YawaFormat.Money(ScaleAmount(amount))
                : match.Value;
        });

        private static void ScaleMoney(EconomyState state)
        {
            foreach (ProductState product in state.Products)
            {
                product.BasePrice = ScaleAmount(product.BasePrice);
                product.CurrentPrice = ScaleAmount(product.CurrentPrice);
                product.PriceHistory = product.PriceHistory.Select(ScaleAmount).ToList();
            }

            foreach (Trader trader in state.Traders)
            {
                trader.Balance = ScaleAmount(trader.Balance);
                trader.SideGameEarnedToday = ScaleAmount(trader.SideGameEarnedToday);
                foreach (InventoryItem item in trader.Inventory.Values)
                {
                    item.AverageCost *= MONEY_SCALE;
                }

                foreach (DailyOrder order in trader.Orders)
                {
                    order.Reward = ScaleAmount(order.Reward);
                }
            }

            foreach (Listing listing in state.Listings)
            {
                listing.UnitPrice = ScaleAmount(listing.UnitPrice);
                listing.UnitCost *= MONEY_SCALE;
                listing.UnitFee *= MONEY_SCALE;
            }

            foreach (Offer offer in state.Offers)
            {
                offer.UnitPrice = ScaleAmount(offer.UnitPrice);
            }

            foreach (Comment comment in state.Comments)
            {
                comment.Text = ScaleText(comment.Text);
            }

            ScaleLedger(state);
        }

        /// <summary>Defter her zaman bakiyelerin toplamını verir; yuvarlama farkı başlangıç parasına yazılır.</summary>
        private static void ScaleLedger(EconomyState state)
        {
            foreach (MoneyFlow flow in state.MoneyFlows.Keys.ToList())
            {
                state.MoneyFlows[flow] = ScaleAmount(state.MoneyFlows[flow]);
            }

            decimal difference = state.Traders.Sum(trader => trader.Balance) - state.MoneyFlows.Values.Sum();
            state.MoneyFlows.TryGetValue(MoneyFlow.StartingGrant, out decimal granted);
            state.MoneyFlows[MoneyFlow.StartingGrant] = granted + difference;
        }
    }
}
