#nullable enable
using System;
using System.Linq;

namespace Yawa.Economy
{
    /// <summary>
    /// Açılan binaların ticarete kattıkları. Bağış yalnızca para götürseydi oyunun amacı oyuncuyu
    /// cezalandırırdı; her bina verileni zamanla geri kazandırır.
    /// </summary>
    public sealed partial class EconomyEngine
    {
        /// <summary>Tüccarın açtığı binalardan bu türün toplamı; yoksa 0.</summary>
        public decimal GetPerkAmount(Trader trader, PerkKind kind) => trader.Dreams.Count == 0
            ? 0m
            : Config.Dreams.Where(dream => dream.Perk.Kind == kind && IsDreamCompleted(trader, dream.Id)).Sum(dream => dream.Perk.Amount);

        /// <summary>Toptancının bu tüccara bugünkü fiyatı.</summary>
        public decimal GetWholesalePrice(Trader trader, ProductState product) =>
            Math.Max(1m, Money.Round(product.WholesalePrice * (1m - GetPerkAmount(trader, PerkKind.CheaperWholesale))));

        /// <summary>Bu tüccarın ödeyeceği ilan ücreti.</summary>
        public decimal GetListingFee(Trader trader, int quantity, decimal unitPrice) =>
            GetPerkAmount(trader, PerkKind.FreeListings) > 0m ? 0m : GetListingFee(quantity, unitPrice);

        private void GiveMorningGoods(Trader trader)
        {
            foreach (DreamDefinition dream in Config.Dreams.Where(dream => IsDreamCompleted(trader, dream.Id)))
            {
                GiveMorningGoods(trader, dream);
            }
        }

        /// <summary>Depoya sığdığı kadarını verir.</summary>
        private void GiveMorningGoods(Trader trader, DreamDefinition dream)
        {
            if (dream.Perk.Kind != PerkKind.MorningGoods)
            {
                return;
            }

            ProductState product = GetProduct(dream.Perk.ProductId);
            int quantity = Math.Min((int)dream.Perk.Amount, GetRoomFor(trader, product.Id));
            if (quantity <= 0)
            {
                return;
            }

            // Maliyeti uygun bir toptan fiyattır: piyasadan yazılsa hediyeyi satmak zarar görünür, sıfır yazılsa ucuza satmak kâr.
            AddStock(trader, product.Id, quantity, Money.Round(product.CurrentPrice * Config.FirstDayWholesaleRatio));
            Emit(EconomyEventType.MorningGoodsReceived, trader.Id, product.Id, quantity, subjectId: dream.Id);
        }

        /// <summary>Söylenti bütün kasabaya yayılır; bir tüccarın açtığı santral herkese doğru haber getirir.</summary>
        private bool AreRumorsTrusted() => State.Traders.Any(trader => GetPerkAmount(trader, PerkKind.TrustedRumors) > 0m);

        /// <summary>Müşteri, kasabaya emeği geçen esnafın tezgâhına öncelik verir; fiyatı pahalıysa yine almayabilir.</summary>
        private Listing? PickLoyalOffer(System.Collections.Generic.IReadOnlyList<Listing> bestOffers)
        {
            foreach (Listing offer in bestOffers)
            {
                decimal share = GetPerkAmount(FindTrader(offer.SellerId)!, PerkKind.LoyalCustomers);
                if (share > 0m && random.Chance(share))
                {
                    return offer;
                }
            }

            return null;
        }
    }
}
