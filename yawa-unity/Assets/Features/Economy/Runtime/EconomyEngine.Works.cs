#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Economy
{
    /// <summary>
    /// Açılan yerlerin işleri. Hepsi oyuncunun seçtiği anda çalışır ve günde bir hakkı vardır; kullanılmayan
    /// hak birikmez ama bir şey de kaybettirmez.
    /// </summary>
    public sealed partial class EconomyEngine
    {
        /// <summary>Yerin bugün kalan hakkı; kapalı yerde ve kendi düğmesi olmayanda 0.</summary>
        public int GetWorkUsesLeft(Trader trader, DreamDefinition place)
        {
            if (place.Work == PlaceWork.None || place.Work == PlaceWork.WorkTwice || !IsDreamCompleted(trader, place.Id))
            {
                return 0;
            }

            bool worksTwice = Config.Dreams.Any(dream => dream.Work == PlaceWork.WorkTwice && IsDreamCompleted(trader, dream.Id));
            trader.WorkUsedToday.TryGetValue(place.Id, out int used);
            return Math.Max(0, (worksTwice ? 2 : 1) - used);
        }

        /// <summary>Toptancının bu tüccara bugünkü fiyatı.</summary>
        public decimal GetWholesalePrice(Trader trader, ProductState product) => trader.WholesaleDeals.Contains(product.Id)
            ? Math.Min(product.WholesalePrice, GetCallPrice(product))
            : product.WholesalePrice;

        /// <summary>Santralden aranınca toptancının vereceği fiyat.</summary>
        public decimal GetCallPrice(ProductState product) => Math.Max(1m, Money.Round(product.CurrentPrice * Config.CallPriceRatio));

        /// <summary>Komşu köyde tanesinin fiyatı.</summary>
        public decimal GetVillagePrice(ProductState product) => Money.Round(product.CurrentPrice * Config.VillagePriceRatio);

        /// <summary>Kamyona bu maldan kaç tane yüklenebilir: depodaki kadar, kasaya sığdığı kadar.</summary>
        public int GetTruckLoad(Trader trader, string productId) =>
            Math.Min(GetStock(trader, productId), Config.TruckSpace / Math.Max(1, GetSpace(productId)));

        /// <summary>Bu iş için seçilebilecek mallar; mal seçtirmeyen işte boştur.</summary>
        public IReadOnlyList<ProductState> GetWorkChoices(Trader trader, PlaceWork work)
        {
            switch (work)
            {
                case PlaceWork.CallWholesaler:
                    return BasicProducts
                        .Where(product => GetCallPrice(product) < GetWholesalePrice(trader, product) && GetRemainingQuota(trader, product) > 0)
                        .ToList();
                case PlaceWork.DeclareDay:
                    return BasicProducts.Where(product => !HasPriceNews(product.Id)).ToList();
                case PlaceWork.SendTruck:
                    return State.Products
                        .Where(product => product.Category != ProductCategory.Collectible && GetTruckLoad(trader, product.Id) > 0)
                        .ToList();
                default:
                    return Array.Empty<ProductState>();
            }
        }

        private IEnumerable<ProductState> BasicProducts => State.Products.Where(product => product.Category == ProductCategory.Basic);

        /// <summary>
        /// Açılmış yerin işini yaptırır. Mal seçtiren işlerde <paramref name="productId"/> gerekir. Sonuçtaki
        /// Amount: gelen mal adedi, inen toptan fiyat ya da kamyonla gelecek para.
        /// </summary>
        public CommandResult UsePlace(string traderId, string placeId, string productId = "")
        {
            Trader? trader = FindTrader(traderId);
            if (trader == null)
            {
                return CommandResult.Failure(EconomyError.TraderNotFound);
            }

            DreamDefinition? place = Config.Dreams.FirstOrDefault(dream => dream.Id == placeId);
            if (place == null || !IsDreamCompleted(trader, placeId))
            {
                return CommandResult.Failure(EconomyError.PlaceClosed);
            }

            if (GetWorkUsesLeft(trader, place) == 0)
            {
                return CommandResult.Failure(EconomyError.PlaceUsedToday);
            }

            CommandResult result = DoWork(trader, place.Work, productId);
            if (result.IsSuccess)
            {
                trader.WorkUsedToday.TryGetValue(placeId, out int used);
                trader.WorkUsedToday[placeId] = used + 1;
            }

            return result;
        }

        private CommandResult DoWork(Trader trader, PlaceWork work, string productId)
        {
            ProductState? product = null;
            if (work == PlaceWork.CallWholesaler || work == PlaceWork.DeclareDay || work == PlaceWork.SendTruck)
            {
                product = GetWorkChoices(trader, work).FirstOrDefault(choice => choice.Id == productId);
                if (product == null)
                {
                    return CommandResult.Failure(EconomyError.WorkNotPossible);
                }
            }

            switch (work)
            {
                case PlaceWork.Bake:
                    return Bake(trader);
                case PlaceWork.Swap:
                    return Swap(trader);
                case PlaceWork.CallWholesaler:
                    trader.WholesaleDeals.Add(product!.Id);
                    return CommandResult.Success(GetWholesalePrice(trader, product));
                case PlaceWork.HandOutFlyers:
                    // Gün içinde ikinci kez dağıtılırsa süre uzar, boşa gitmez.
                    trader.FlyersUntilHour = Math.Max(State.Hour, trader.FlyersUntilHour) + Config.HoursPerDay;
                    return CommandResult.Success();
                case PlaceWork.DeclareDay:
                    Publish($"Muhtar duyurdu: Bugün {product!.Name} Günü! Herkes peşinde.", product.Id, NewsKind.DemandBoom, Config.DeclaredDayImpact, Config.HoursPerDay);
                    return CommandResult.Success();
                case PlaceWork.SendTruck:
                    return SendTruck(trader, product!);
                default:
                    return CommandResult.Failure(EconomyError.WorkNotPossible);
            }
        }

        private CommandResult Bake(Trader trader)
        {
            int quantity = Math.Min(Config.BakedBreads, GetRoomFor(trader, ProductIds.BREAD));
            if (quantity == 0)
            {
                return CommandResult.Failure(EconomyError.StorageFull);
            }

            // Maliyeti uygun bir toptan fiyattır: piyasadan yazılsa satmak zarar görünür, sıfır yazılsa ucuza satmak kâr.
            AddStock(trader, ProductIds.BREAD, quantity, Money.Round(GetProduct(ProductIds.BREAD).CurrentPrice * Config.FirstDayWholesaleRatio));
            return CommandResult.Success(quantity);
        }

        private CommandResult Swap(Trader trader)
        {
            if (GetStock(trader, ProductIds.BREAD) < Config.SwapBreads)
            {
                return CommandResult.Failure(EconomyError.NotEnoughStock);
            }

            decimal cost = RemoveStock(trader, ProductIds.BREAD, Config.SwapBreads) * Config.SwapBreads;
            AddStock(trader, ProductIds.APPLE, Config.SwapApples, cost / Config.SwapApples);
            return CommandResult.Success(Config.SwapApples);
        }

        private CommandResult SendTruck(Trader trader, ProductState product)
        {
            int quantity = GetTruckLoad(trader, product.Id);
            decimal unitCost = RemoveStock(trader, product.Id, quantity), amount = GetVillagePrice(product) * quantity;
            trader.Trips.Add(new TruckTrip
            {
                ProductId = product.Id,
                Quantity = quantity,
                Amount = amount,
                Cost = unitCost * quantity,
                DueHour = State.Hour + Config.TruckHours,
            });
            return CommandResult.Success(amount);
        }

        private void ReturnTrucks()
        {
            foreach (Trader trader in State.Traders.Where(trader => trader.Trips.Count > 0))
            {
                foreach (TruckTrip trip in trader.Trips.Where(trip => trip.DueHour <= State.Hour).ToList())
                {
                    trader.Trips.Remove(trip);
                    MoveMoney(trader, MoneyFlow.VillageSale, trip.Amount);
                    decimal profit = Money.Round(trip.Amount - trip.Cost);
                    Emit(EconomyEventType.TruckReturned, trader.Id, trip.ProductId, trip.Quantity, trip.Amount, profit);
                    RecordSale(trader, trip.ProductId, trip.Quantity, profit);
                }
            }
        }

        private static void ClearDailyWorks(Trader trader)
        {
            trader.WorkUsedToday.Clear();
            trader.WholesaleDeals.Clear();
        }

        private bool HasPriceNews(string productId) =>
            State.News.Exists(news => news.ProductId == productId && news.Kind != NewsKind.Neutral && IsActive(news));

        /// <summary>El ilanını gören müşteri önce o tezgâha bakar; fiyatı pahalıysa yine almayabilir.</summary>
        private Listing? PickAdvertisedOffer(IReadOnlyList<Listing> bestOffers)
        {
            foreach (Listing offer in bestOffers)
            {
                if (State.Hour <= FindTrader(offer.SellerId)!.FlyersUntilHour && random.Chance(Config.FlyerCustomerShare))
                {
                    return offer;
                }
            }

            return null;
        }
    }
}
