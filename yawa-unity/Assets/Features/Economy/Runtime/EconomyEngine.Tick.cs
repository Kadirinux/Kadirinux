#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Economy
{
    public sealed partial class EconomyEngine
    {
        private const decimal FLOW_DECAY = 0.5m;

        /// <summary>
        /// Oyunu bir saat ilerletir: müşteriler gelir, fiyatlar oynar, gün ve hafta dönümlerinde
        /// kota, sipariş, destek ve vergi işlenir. Süre dolunca yeni sezon başlar.
        /// </summary>
        public void AdvanceHour()
        {
            State.Hour++;
            ServeCustomers();
            ReturnTrucks();
            UpdatePrices();
            ResolveRumors();
            SpreadRumorIfDue();
            ExpireOffers();

            if (State.Hour % Config.HoursPerDay == 0)
            {
                int finishedDays = State.Hour / Config.HoursPerDay;
                if (finishedDays % Config.TaxIntervalDays == 0)
                {
                    CollectTax();
                }

                if (State.Hour >= Config.SeasonHours)
                {
                    StartNewSeason();
                }
                else
                {
                    StartNewDay();
                }
            }

            State.RandomState = random.State;
        }

        private void ServeCustomers()
        {
            foreach (ProductState product in State.Products)
            {
                if (product.Category == ProductCategory.Collectible)
                {
                    continue;
                }

                int customerCount = DrawCustomerCount(GetHourlyCustomers(product));
                for (int index = 0; index < customerCount; index++)
                {
                    Listing? offer = PickOfferForCustomer(product.Id);
                    if (offer == null)
                    {
                        // Boş tezgâh da taleptir: fiyat yükselir ve biri mal getirmeye değer bulur.
                        product.RecentDemand += 1m;
                    }
                    else if (random.Chance(GetPurchaseChance(offer.UnitPrice / product.CurrentPrice)))
                    {
                        SettleSale(offer, 1, null, offer.UnitPrice);
                    }
                }
            }
        }

        private decimal GetHourlyCustomers(ProductState product)
        {
            decimal daily = product.DailyCustomers;
            if (product.Category == ProductCategory.Basic)
            {
                daily *= State.Traders.Count;
            }

            foreach (NewsItem news in State.News)
            {
                if (news.ProductId == product.Id && IsActive(news))
                {
                    if (news.Kind == NewsKind.DemandBoom)
                    {
                        daily *= 1m + news.Impact;
                    }
                    else if (news.Kind == NewsKind.DemandDrop)
                    {
                        daily *= 1m - news.Impact;
                    }
                }
            }

            return daily / Config.HoursPerDay;
        }

        /// <summary>2,3 müşteri beklentisi iki kesin müşteri ve %30 ihtimalle üçüncüsü demektir.</summary>
        private int DrawCustomerCount(decimal expectedCount)
        {
            int certainCount = (int)expectedCount;
            return certainCount + (random.Chance(expectedCount - certainCount) ? 1 : 0);
        }

        /// <summary>
        /// Müşteri rastgele iki satıcıya bakıp ucuzunu seçer. Yalnızca en ucuz ilan satsaydı tek
        /// tüccar bütün pazarı kapardı. Satıcı üzerinden seçmek, ilanı bölerek pay artırmayı önler.
        /// </summary>
        private Listing? PickOfferForCustomer(string productId)
        {
            List<Listing> bestOffers = State.Listings
                .Where(listing => listing.ProductId == productId)
                .GroupBy(listing => listing.SellerId)
                .Select(offers => offers.OrderBy(listing => listing.UnitPrice).First())
                .ToList();
            if (bestOffers.Count == 0)
            {
                return null;
            }

            int firstIndex = random.NextInt(bestOffers.Count);
            Listing firstOffer = bestOffers[firstIndex];
            if (bestOffers.Count == 1)
            {
                return firstOffer;
            }

            Listing? advertisedOffer = PickAdvertisedOffer(bestOffers);
            if (advertisedOffer != null)
            {
                return advertisedOffer;
            }

            bestOffers.RemoveAt(firstIndex);
            Listing secondOffer = bestOffers[random.NextInt(bestOffers.Count)];
            return secondOffer.UnitPrice < firstOffer.UnitPrice ? secondOffer : firstOffer;
        }

        /// <summary>Piyasa fiyatının %95'ine kadar kesin alır, %125'inde almaz, arada ihtimal doğrusal düşer.</summary>
        private decimal GetPurchaseChance(decimal priceRatio) => Clamp(
            (Config.NeverBuyPriceRatio - priceRatio) / (Config.NeverBuyPriceRatio - Config.AlwaysBuyPriceRatio),
            0m,
            1m);

        /// <summary>
        /// Taslaktaki arz-talep formülünü küçük bir etkiyle korur ve fiyatı haberlerle değişen gerçek
        /// değere çeker. Taslakta geri çekiş yoktu, fiyat alt ya da üst sınıra yapışıp kalıyordu.
        /// </summary>
        private void UpdatePrices()
        {
            foreach (ProductState product in State.Products)
            {
                if (product.Category == ProductCategory.Collectible)
                {
                    continue;
                }

                decimal supply = product.RecentSupply;
                decimal demand = product.RecentDemand;
                decimal pressure = Config.PressureStrength * ((demand - supply) / (demand + supply + 1m));
                decimal fairPrice = product.BasePrice * GetNewsFactor(product.Id);
                decimal pull = Config.FairValuePull * ((fairPrice / product.ExactPrice) - 1m);
                decimal noise = random.NextBetween(-Config.PriceNoise, Config.PriceNoise);
                decimal change = Clamp(pressure + pull + noise, -Config.MaxHourlyPriceChange, Config.MaxHourlyPriceChange);

                product.ExactPrice = Clamp(
                    product.ExactPrice * (1m + change),
                    product.BasePrice * Config.MinPriceRatio,
                    product.BasePrice * Config.MaxPriceRatio);
                product.CurrentPrice = Money.Round(product.ExactPrice);
                product.RecentSupply *= FLOW_DECAY;
                product.RecentDemand *= FLOW_DECAY;
                product.PriceHistory.Add(product.CurrentPrice);
                if (product.PriceHistory.Count > Config.PriceHistoryHours)
                {
                    product.PriceHistory.RemoveAt(0);
                }
            }
        }

        private void StartNewDay()
        {
            SetWholesalePrices();
            foreach (Trader trader in State.Traders)
            {
                trader.QuotaUsedToday.Clear();
                trader.SideGameEarnedToday = 0m;
                trader.AwayShareUsedToday = 0m;
                ClearDailyWorks(trader);
                AnnounceChapters(trader);
                GiveAidIfNeeded(trader);
                RefreshOrders(trader);
            }

            Emit(EconomyEventType.DayStarted);
        }

        private void SetWholesalePrices()
        {
            foreach (ProductState product in State.Products.Where(product => product.Category == ProductCategory.Basic))
            {
                SetWholesalePrice(product);
            }
        }

        private void SetWholesalePrice(ProductState product)
        {
            decimal ratio = State.Hour < Config.HoursPerDay
                ? Config.FirstDayWholesaleRatio
                : random.NextBetween(Config.MinWholesaleRatio, Config.MaxWholesaleRatio);
            product.WholesalePrice = Math.Max(1m, Money.Round(product.CurrentPrice * ratio));
        }

        /// <summary>Parası ve malı biten oyuncu oyundan düşmesin diye günlük küçük bir mal desteği.</summary>
        private void GiveAidIfNeeded(Trader trader)
        {
            if (GetSeasonScore(trader) >= Config.AidNetWorthThreshold)
            {
                return;
            }

            GiveStarterGoods(trader);
            Emit(EconomyEventType.AidReceived, trader.Id);
        }

        /// <summary>Oyuncunun varlığına göre altından kalkabileceği siparişler hazırlar.</summary>
        private void RefreshOrders(Trader trader)
        {
            trader.Orders.Clear();
            decimal targetValue = Clamp(
                GetSeasonScore(trader) * Config.OrderSizeOfNetWorth,
                Config.MinOrderValue,
                Config.MaxOrderValue);
            List<ProductState> candidates = State.Products
                .Where(product => product.Category == ProductCategory.Basic && product.CurrentPrice <= targetValue)
                .ToList();

            for (int index = 0; index < Config.DailyOrderCount && candidates.Count > 0; index++)
            {
                int pickedIndex = random.NextInt(candidates.Count);
                ProductState product = candidates[pickedIndex];
                candidates.RemoveAt(pickedIndex);

                // Kotanın yarısını aşmaz ki sipariş tek günde hazırlanabilsin.
                int maxQuantity = Math.Max(1, product.DailyQuota / 2);
                int quantity = Math.Min(maxQuantity, Math.Max(1, (int)(targetValue / product.CurrentPrice)));
                trader.Orders.Add(new DailyOrder
                {
                    Id = CreateId("order"),
                    ProductId = product.Id,
                    Quantity = quantity,
                    Reward = Money.Round(quantity * product.CurrentPrice * Config.OrderPriceRatio),
                });
            }

            Emit(EconomyEventType.OrdersRefreshed, trader.Id);
        }

        /// <summary>
        /// İlk 10 tüccardan, muafiyetin üstündeki varlığın %1'ini alır. Muafiyet olmasaydı altı
        /// tüccarlı tek oyunculu pazarda yeni başlayan da "en zengin 10" arasında vergi öderdi.
        /// </summary>
        private void CollectTax()
        {
            // Vergi sevgi puanından değil varlıktan alınır; bağış yapan cezalanmasın.
            List<Trader> richest = State.Traders
                .OrderByDescending(GetSeasonScore)
                .ThenBy(trader => trader.Id, StringComparer.Ordinal)
                .Take(Config.TaxedTraderCount)
                .ToList();
            foreach (Trader trader in richest)
            {
                decimal taxable = Math.Max(0m, GetSeasonScore(trader) - Config.TaxExemption);
                decimal tax = Math.Min(trader.Balance, Money.Round(taxable * Config.TaxRate));
                if (tax > 0m)
                {
                    MoveMoney(trader, MoneyFlow.Tax, -tax);
                    Emit(EconomyEventType.TaxPaid, trader.Id, null, 0, tax);
                }
            }
        }

        private void StartNewSeason()
        {
            State.PastSeasons.Add(new SeasonResult
            {
                SeasonNumber = State.SeasonNumber,
                Standings = GetLeaderboard(),
                Recaps = State.Traders.Select(CreateRecap).ToList(),
            });
            Emit(EconomyEventType.SeasonEnded);

            ReturnListedCollectibles();
            State.Listings.Clear();
            State.Offers.Clear();
            State.Comments.Clear();
            State.News.Clear();
            State.Rumors.Clear();
            State.SeasonNumber++;
            State.Hour = 0;

            foreach (ProductState product in State.Products)
            {
                product.CurrentPrice = product.BasePrice;
                product.ExactPrice = product.BasePrice;
                product.RecentSupply = 0m;
                product.RecentDemand = 0m;
                product.PriceHistory = new List<decimal> { product.BasePrice };
            }

            SetWholesalePrices();
            foreach (Trader trader in State.Traders)
            {
                ResetTrader(trader);
            }

            Emit(EconomyEventType.DayStarted);
        }

        private void ReturnListedCollectibles()
        {
            foreach (Listing listing in State.Listings)
            {
                if (GetProduct(listing.ProductId).Category == ProductCategory.Collectible)
                {
                    AddStock(FindTrader(listing.SellerId)!, listing.ProductId, listing.Quantity, listing.UnitCost);
                }
            }
        }

        /// <summary>Koleksiyon ve marka kalır; para ve diğer mallar yeni sezon paketine döner.</summary>
        private void ResetTrader(Trader trader)
        {
            List<string> resetProductIds = trader.Inventory.Keys
                .Where(productId => GetProduct(productId).Category != ProductCategory.Collectible)
                .ToList();
            foreach (string productId in resetProductIds)
            {
                trader.Inventory.Remove(productId);
            }

            trader.CollectiblesBoughtThisSeason.Clear();
            trader.QuotaUsedToday.Clear();
            trader.SideGameEarnedToday = 0m;
            trader.AwayShareUsedToday = 0m;
            ClearDailyWorks(trader);
            trader.FlyersUntilHour = -1;
            trader.Trips.Clear();
            ClearSeasonRecords(trader);
            AnnounceChapters(trader);
            MoveMoney(trader, MoneyFlow.SeasonReset, -trader.Balance);
            GiveStarterPack(trader);
            RefreshOrders(trader);
        }

        private void GiveStarterPack(Trader trader)
        {
            MoveMoney(trader, MoneyFlow.StartingGrant, Config.StartingBalance);
            GiveStarterGoods(trader);
        }

        private void GiveStarterGoods(Trader trader)
        {
            // Hediye malın maliyeti piyasa değeridir; sıfır olsaydı ucuza satış da "kâr" görünürdü.
            GiveGoods(trader, ProductIds.APPLE, Config.StarterApples);
            GiveGoods(trader, ProductIds.BREAD, Config.StarterBreads);
        }

        private void GiveGoods(Trader trader, string productId, int quantity)
        {
            if (quantity > 0)
            {
                AddStock(trader, productId, quantity, GetProduct(productId).CurrentPrice);
            }
        }
    }
}
