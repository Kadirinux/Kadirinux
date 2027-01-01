using System;
using System.Linq;
using Yawa.Shared.Contracts;

namespace Yawa.Feed.Core
{
    public enum StepKind
    {
        /// <summary>Açık hayal kalmadı, kasabanın bugünkü işleri de bitti.</summary>
        None,

        /// <summary>Devam dileğinin istediği mal depoda.</summary>
        Give,

        /// <summary>Gereken mal toptancıda uygun fiyata var.</summary>
        Buy,

        /// <summary>Depodaki mal satışa konabilir.</summary>
        Sell,

        /// <summary>Mal alacak para ya da uygun fiyat yok; pazara bakılır.</summary>
        Earn,

        /// <summary>Bir müşterinin siparişi depoda hazır.</summary>
        Order,

        /// <summary>Biriyle pazarlık edilmeli.</summary>
        Bargain,

        /// <summary>Açılmış bir yerin bugünkü işi duruyor.</summary>
        Visit,

        /// <summary>Tezgâhtaki malın fiyatı müşteri bulamayacak kadar yüksek kaldı; geri çekilip yeniden fiyatlanmalı.</summary>
        Reprice,

        /// <summary>Mal tezgâhta, müşteri bekleniyor.</summary>
        Wait,
    }

    /// <summary>
    /// "Şimdi ne yapayım?" sorusunun tek yanıtı: en yakın hayal ve ona götüren bir dokunuşluk iş.
    /// </summary>
    public sealed class NextStep
    {
        /// <summary>Kasanın en çok bu kadarı önerilir; hepsini harcatan öneri oyuncuyu sermayesiz bırakır.</summary>
        private const decimal MAX_SPENDING_SHARE = 0.5m;

        /// <summary>Kâr isteyen işte bir seferde önerilen en çok mal; çoğu bir günde satılmaz.</summary>
        private const int TRADE_BATCH = 6;

        /// <summary>Toptan fiyat piyasanın bu kadarını aşarsa ilan ücretinden sonra kâr kalmaz.</summary>
        private const decimal WORTHWHILE_COST = 0.95m;

        /// <summary>Müşteri piyasanın bu kadar üstündeki fiyata hiç bakmaz (EconomyConfig.NeverBuyPriceRatio).</summary>
        private const decimal HOPELESS_MARKUP = 1.25m;

        private NextStep(StepKind kind, string dreamId = "", string productId = "", int quantity = 0, decimal cost = 0m, string targetId = "")
        {
            Kind = kind;
            DreamId = dreamId;
            ProductId = productId;
            Quantity = quantity;
            Cost = cost;
            TargetId = targetId;
        }

        public StepKind Kind { get; }

        public string DreamId { get; }

        /// <summary>Verilecek, alınacak ya da satılacak mal; mal fark etmiyorsa boş.</summary>
        public string ProductId { get; }

        public int Quantity { get; }

        /// <summary>Alımda ödenecek tutar; ötekilerde 0.</summary>
        public decimal Cost { get; }

        /// <summary>Siparişin, pazarlık edilecek ilanın ya da uğranacak yerin kimliği.</summary>
        public string TargetId { get; }

        public static NextStep Choose(GameSnapshot now)
        {
            // Devam dilekleri ancak bütün yerler açıkken öne geçer; önce kasaba canlanır.
            DreamView? dream = now.Dreams
                .Where(candidate => candidate.IsOpen)
                .OrderBy(candidate => candidate.PlaceDreamId.Length > 0)
                .ThenByDescending(candidate => candidate.Progress)
                .FirstOrDefault();
            NextStep step = dream == null ? new NextStep(StepKind.None)
                : dream.Deeds.Count > 0 ? ChooseForDeed(now, dream)
                : ChooseForGift(now, dream);

            // Fiyatı kaçmış ilanın başında beklemek boşunadır.
            if (step.Kind == StepKind.Wait)
            {
                ListingView? stuck = now.Listings.FirstOrDefault(listing => listing.IsMine
                    && listing.UnitPrice >= (now.FindProduct(listing.ProductId)?.CurrentPrice ?? decimal.MaxValue) * HOPELESS_MARKUP);
                if (stuck != null)
                {
                    return new NextStep(StepKind.Reprice, step.DreamId, stuck.ProductId, stuck.Quantity, targetId: stuck.Id);
                }
            }

            // Beklerken boş durmasın: açtığı yerlerin işi varsa oraya gider.
            return step.Kind == StepKind.Wait || step.Kind == StepKind.Earn || step.Kind == StepKind.None ? FindVisit(now, step.DreamId) ?? step : step;
        }

        private static NextStep? FindVisit(GameSnapshot now, string dreamId)
        {
            DreamView? place = now.Dreams.FirstOrDefault(candidate => candidate.Work.UsesLeft > 0 && CanWork(now, candidate.Work));
            return place == null ? null : new NextStep(StepKind.Visit, dreamId.Length > 0 ? dreamId : place.Id, targetId: place.Id);
        }

        /// <summary>İşin gerektirdiği mal elde var mı? Yapılamayacak iş önerilmez.</summary>
        public static bool CanWork(GameSnapshot now, WorkView work)
        {
            switch (work.Kind)
            {
                case PlaceWorkKind.Swap:
                    return now.GetQuantity("ekmek") >= work.Cost;
                case PlaceWorkKind.CallWholesaler:
                case PlaceWorkKind.DeclareDay:
                case PlaceWorkKind.SendTruck:
                    return work.Choices.Count > 0;
                case PlaceWorkKind.HandOutFlyers:
                    return now.Listings.Any(listing => listing.IsMine);
                default:
                    return true;
            }
        }

        private static NextStep ChooseForDeed(GameSnapshot now, DreamView dream)
        {
            DeedView? deed = dream.Deeds.FirstOrDefault(candidate => candidate.Left > 0);
            switch (deed?.Kind)
            {
                case DeedViewKind.SellGoods:
                case DeedViewKind.EarnProfit:
                    return ChooseTrade(now, dream.Id, deed);
                case DeedViewKind.DeliverOrders:
                    return ChooseOrder(now, dream.Id);
                case DeedViewKind.StrikeDeals:
                    return ChooseBargain(now, dream.Id);
                default:
                    return new NextStep(StepKind.Wait, dream.Id);
            }
        }

        /// <summary>
        /// İstenen mala şimdi ulaşılamıyorsa oyuncu sermayesini büyütür: elindekini satar, tezgâhı boşsa toptancının
        /// bugün en çok kâr bırakan malını alır.
        /// </summary>
        private static NextStep GrowCapital(GameSnapshot now, string dreamId)
        {
            string goods = FindBestGoods(now);
            if (goods.Length > 0)
            {
                return new NextStep(StepKind.Sell, dreamId, goods, Math.Min(now.GetQuantity(goods), TRADE_BATCH));
            }

            if (now.Listings.Any(listing => listing.IsMine))
            {
                return new NextStep(StepKind.Wait, dreamId);
            }

            return now.Products
                .Where(product => product.Supply != null && product.Supply.UnitPrice <= product.CurrentPrice * WORTHWHILE_COST)
                .Select(product => (Step: Buy(now, dreamId, product.Id, TRADE_BATCH), Gain: product.CurrentPrice - product.Supply!.UnitPrice))
                .Where(choice => choice.Step != null)
                .OrderByDescending(choice => choice.Gain * choice.Step!.Quantity)
                .FirstOrDefault().Step ?? new NextStep(StepKind.Earn, dreamId);
        }

        /// <summary>Depodaki en değerli yığın; satılacak mal yoksa boş.</summary>
        private static string FindBestGoods(GameSnapshot now) => now.Inventory
            .Where(item => now.FindProduct(item.ProductId)?.Kind != ProductKind.Collection)
            .OrderByDescending(item => item.Quantity * (now.FindProduct(item.ProductId)?.CurrentPrice ?? 0m))
            .FirstOrDefault()?.ProductId ?? string.Empty;

        private static NextStep ChooseTrade(GameSnapshot now, string dreamId, DeedView deed)
        {
            string product = deed.ProductId.Length > 0
                ? deed.ProductId
                : FindBestGoods(now);
            int owned = product.Length > 0 ? now.GetQuantity(product) : 0;
            if (owned > 0)
            {
                return new NextStep(StepKind.Sell, dreamId, product, Math.Min(owned, TRADE_BATCH));
            }

            if (now.Listings.Any(listing => listing.IsMine && (deed.ProductId.Length == 0 || listing.ProductId == deed.ProductId)))
            {
                return new NextStep(StepKind.Wait, dreamId, product);
            }

            int wanted = deed.Kind == DeedViewKind.SellGoods ? deed.Left : TRADE_BATCH;
            return (product.Length > 0 ? Buy(now, dreamId, product, wanted) : null) ?? GrowCapital(now, dreamId);
        }

        private static NextStep ChooseOrder(GameSnapshot now, string dreamId)
        {
            OrderView[] waiting = now.Orders.Where(order => !order.IsCompleted).ToArray();
            OrderView? ready = waiting.FirstOrDefault(order => now.GetQuantity(order.ProductId) >= order.Quantity);
            if (ready != null)
            {
                return new NextStep(StepKind.Order, dreamId, ready.ProductId, ready.Quantity, targetId: ready.Id);
            }

            foreach (OrderView order in waiting)
            {
                // Yarım sipariş işe yaramaz; eksiğin hepsi alınabiliyorsa önerilir.
                int missing = order.Quantity - now.GetQuantity(order.ProductId);
                NextStep? buy = Buy(now, dreamId, order.ProductId, missing);
                if (buy?.Quantity == missing)
                {
                    return buy;
                }
            }

            return GrowCapital(now, dreamId);
        }

        private static NextStep ChooseBargain(GameSnapshot now, string dreamId)
        {
            OfferView? offer = now.Offers.FirstOrDefault(candidate => !candidate.IsMine);
            string listingId = offer?.ListingId ?? now.Listings
                .Where(listing => !listing.IsMine && listing.UnitPrice <= now.Balance && !now.Offers.Any(mine => mine.IsMine && mine.ListingId == listing.Id))
                .OrderBy(listing => listing.UnitPrice / Math.Max(1m, now.FindProduct(listing.ProductId)?.CurrentPrice ?? 1m))
                .FirstOrDefault()?.Id ?? string.Empty;
            return listingId.Length > 0 ? new NextStep(StepKind.Bargain, dreamId, targetId: listingId) : new NextStep(StepKind.Wait, dreamId);
        }

        private static NextStep ChooseForGift(GameSnapshot now, DreamView dream)
        {
            DreamNeedView[] needs = dream.Needs.Where(need => need.Missing > 0).ToArray();
            DreamNeedView? owned = needs.FirstOrDefault(need => now.GetQuantity(need.ProductId) > 0);
            if (owned != null)
            {
                return new NextStep(StepKind.Give, dream.Id, owned.ProductId, Math.Min(now.GetQuantity(owned.ProductId), owned.Missing));
            }

            return needs.Select(need => Buy(now, dream.Id, need.ProductId, need.Missing)).FirstOrDefault(step => step != null)
                ?? GrowCapital(now, dream.Id);
        }

        private static NextStep? Buy(GameSnapshot now, string dreamId, string productId, int wanted)
        {
            ProductView? product = now.FindProduct(productId);
            SupplyOffer? supply = product?.Supply;

            // Toptancı o gün piyasadan pahalıysa önerilmez; oyuncu yine de kendi alabilir.
            if (product == null || supply == null || supply.UnitPrice <= 0m || supply.UnitPrice > product.CurrentPrice)
            {
                return null;
            }

            int affordable = (int)(now.Balance * MAX_SPENDING_SHARE / supply.UnitPrice);
            int room = product.Space > 0 ? Math.Max(0, now.Storage.Capacity - now.Storage.Used) / product.Space : int.MaxValue;
            int quantity = Math.Min(Math.Min(wanted, supply.RemainingQuantity), Math.Min(affordable, room));
            return quantity > 0 ? new NextStep(StepKind.Buy, dreamId, productId, quantity, quantity * supply.UnitPrice) : null;
        }
    }
}
