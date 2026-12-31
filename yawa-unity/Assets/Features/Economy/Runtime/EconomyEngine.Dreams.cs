#nullable enable
using System;
using System.Linq;

namespace Yawa.Economy
{
    public sealed partial class EconomyEngine
    {
        public bool IsDreamCompleted(Trader trader, string dreamId) =>
            trader.Dreams.Exists(dream => dream.DreamId == dreamId && dream.IsCompleted);

        /// <summary>Sıradaki tamamlanmamış hayallerden ilk birkaçı açıktır.</summary>
        public bool IsDreamOpen(Trader trader, string dreamId) => Config.Dreams
            .Where(dream => !IsDreamCompleted(trader, dream.Id))
            .Take(Config.OpenDreamCount)
            .Any(dream => dream.Id == dreamId);

        public int GetDreamGiven(Trader trader, string dreamId, string productId)
        {
            DreamProgress? progress = trader.Dreams.Find(dream => dream.DreamId == dreamId);
            return progress != null && progress.Given.TryGetValue(productId, out int given) ? given : 0;
        }

        /// <summary>Depodaki malı bir kasabalının hayaline verir. Karşılığında para gelmez; mal pazardan çıkar.</summary>
        public CommandResult ContributeToDream(string traderId, string dreamId, string productId, int quantity)
        {
            Trader? trader = FindTrader(traderId);
            if (trader == null)
            {
                return CommandResult.Failure(EconomyError.TraderNotFound);
            }

            DreamDefinition? dream = Config.Dreams.FirstOrDefault(candidate => candidate.Id == dreamId);
            if (dream == null || !IsDreamOpen(trader, dreamId))
            {
                return CommandResult.Failure(EconomyError.DreamNotOpen);
            }

            int missing = dream.Needs.Where(need => need.ProductId == productId).Sum(need => need.Quantity) - GetDreamGiven(trader, dreamId, productId);
            if (missing <= 0)
            {
                return CommandResult.Failure(EconomyError.DreamDoesNotNeed);
            }

            if (quantity <= 0 || quantity > missing)
            {
                return CommandResult.Failure(EconomyError.InvalidQuantity);
            }

            if (GetStock(trader, productId) < quantity)
            {
                return CommandResult.Failure(EconomyError.NotEnoughStock);
            }

            RemoveStock(trader, productId, quantity);
            trader.DonatedThisSeason += quantity * GetProduct(productId).CurrentPrice;
            DreamProgress progress = FindOrAddDream(trader, dreamId);
            progress.Given[productId] = GetDreamGiven(trader, dreamId, productId) + quantity;
            if (dream.Needs.All(need => GetDreamGiven(trader, dreamId, need.ProductId) >= need.Quantity))
            {
                progress.IsCompleted = true;
                Emit(EconomyEventType.DreamCompleted, trader.Id, subjectId: dreamId);
            }

            return CommandResult.Success();
        }

        private static DreamProgress FindOrAddDream(Trader trader, string dreamId)
        {
            DreamProgress? progress = trader.Dreams.Find(dream => dream.DreamId == dreamId);
            if (progress == null)
            {
                progress = new DreamProgress { DreamId = dreamId };
                trader.Dreams.Add(progress);
            }

            return progress;
        }

        /// <summary>Hayal gerçekleşince ürünün günlük toptan hakkına eklenen adet.</summary>
        public int GetDreamQuotaBonus(ProductState product) => (int)Math.Ceiling(product.DailyQuota * Config.DreamQuotaBonus);

        /// <summary>Gerçekleşen hayal ticarete döner: fırın açılınca toptancıdan daha çok ekmek gelir.</summary>
        private int GetDreamQuotaBonus(Trader trader, ProductState product) =>
            Config.Dreams.Any(dream => dream.BoostedProductId == product.Id && IsDreamCompleted(trader, dream.Id))
                ? GetDreamQuotaBonus(product)
                : 0;
    }
}
