using System;
using System.Linq;
using Yawa.Shared.Contracts;

namespace Yawa.Feed.Core
{
    public enum StepKind
    {
        /// <summary>Açık hayal kalmadı.</summary>
        None,

        /// <summary>Gereken mal depoda, verilebilir.</summary>
        Give,

        /// <summary>Eksik mal toptancıda uygun fiyata var.</summary>
        Buy,

        /// <summary>Para gerekiyor ve satılacak mal var.</summary>
        Sell,

        /// <summary>Para gerekiyor, satılacak mal da yok.</summary>
        Earn,
    }

    /// <summary>
    /// "Şimdi ne yapayım?" sorusunun tek yanıtı: en yakın hayal ve ona götüren bir dokunuşluk iş.
    /// </summary>
    public sealed class NextStep
    {
        /// <summary>Kasanın en çok bu kadarı önerilir; hepsini harcatan öneri oyuncuyu sermayesiz bırakır.</summary>
        private const decimal MAX_SPENDING_SHARE = 0.5m;

        private NextStep(StepKind kind, string dreamId = "", string productId = "", int quantity = 0, decimal cost = 0m)
        {
            Kind = kind;
            DreamId = dreamId;
            ProductId = productId;
            Quantity = quantity;
            Cost = cost;
        }

        public StepKind Kind { get; }

        public string DreamId { get; }

        /// <summary>Verilecek ya da alınacak mal; satışta ve kazançta eksik olan ilk mal.</summary>
        public string ProductId { get; }

        public int Quantity { get; }

        /// <summary>Alımda ödenecek tutar; ötekilerde 0.</summary>
        public decimal Cost { get; }

        public static NextStep Choose(GameSnapshot now)
        {
            // Devam dilekleri ancak bütün yerler açıkken öne geçer; önce kasaba canlanır.
            DreamView? dream = now.Dreams
                .Where(candidate => candidate.IsOpen)
                .OrderBy(candidate => candidate.PlaceDreamId.Length > 0)
                .ThenByDescending(candidate => candidate.Progress)
                .FirstOrDefault();
            if (dream == null)
            {
                return new NextStep(StepKind.None);
            }

            foreach (DreamNeedView need in dream.Needs.Where(need => need.Missing > 0))
            {
                int owned = now.GetQuantity(need.ProductId);
                if (owned > 0)
                {
                    return new NextStep(StepKind.Give, dream.Id, need.ProductId, Math.Min(owned, need.Missing));
                }
            }

            foreach (DreamNeedView need in dream.Needs.Where(need => need.Missing > 0))
            {
                int quantity = CountBuyable(now, need);
                if (quantity > 0)
                {
                    return new NextStep(StepKind.Buy, dream.Id, need.ProductId, quantity, quantity * (now.FindProduct(need.ProductId)?.Supply?.UnitPrice ?? 0m));
                }
            }

            bool hasGoods = now.Inventory.Any(item => now.FindProduct(item.ProductId)?.Kind != ProductKind.Collection);
            string wanted = dream.Needs.First(need => need.Missing > 0).ProductId;
            return new NextStep(hasGoods ? StepKind.Sell : StepKind.Earn, dream.Id, wanted);
        }

        private static int CountBuyable(GameSnapshot now, DreamNeedView need)
        {
            ProductView? product = now.FindProduct(need.ProductId);
            SupplyOffer? supply = product?.Supply;

            // Toptancı o gün piyasadan pahalıysa önerilmez; oyuncu yine de kendi alabilir.
            if (product == null || supply == null || supply.UnitPrice <= 0m || supply.UnitPrice > product.CurrentPrice)
            {
                return 0;
            }

            int affordable = (int)(now.Balance * MAX_SPENDING_SHARE / supply.UnitPrice);
            int room = product.Space > 0 ? Math.Max(0, now.Storage.Capacity - now.Storage.Used) / product.Space : int.MaxValue;
            return Math.Min(Math.Min(need.Missing, supply.RemainingQuantity), Math.Min(affordable, room));
        }
    }
}
