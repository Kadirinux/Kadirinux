#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Economy
{
    public sealed partial class EconomyEngine
    {
        /// <summary>Tüccarı başlangıç parası ve paketiyle pazara ekler.</summary>
        public CommandResult AddTrader(string traderId, string name)
        {
            if (string.IsNullOrWhiteSpace(traderId) || !TryNormalizeName(name, out string validName))
            {
                return CommandResult.Failure(EconomyError.InvalidName);
            }

            if (FindTrader(traderId) != null)
            {
                return CommandResult.Failure(EconomyError.NameAlreadyUsed);
            }

            var trader = new Trader { Id = traderId, Name = validName };
            State.Traders.Add(trader);
            GiveStarterPack(trader);
            RefreshOrders(trader);
            State.RandomState = random.State;
            return CommandResult.Success(createdId: traderId);
        }

        /// <summary>Oyuncu oynamaya adsız başlar, adını sonra yazar. Kimlik değişmediği için ilanlar ve takipler korunur.</summary>
        public CommandResult RenameTrader(string traderId, string name)
        {
            Trader? trader = FindTrader(traderId);
            if (trader == null)
            {
                return CommandResult.Failure(EconomyError.TraderNotFound);
            }

            if (!TryNormalizeName(name, out string validName))
            {
                return CommandResult.Failure(EconomyError.InvalidName);
            }

            trader.Name = validName;
            return CommandResult.Success();
        }

        public CommandResult BuyFromWholesaler(string traderId, string productId, int quantity)
        {
            EconomyError error = FindParties(traderId, productId, quantity, out Trader trader, out ProductState product);
            if (error != EconomyError.None)
            {
                return CommandResult.Failure(error);
            }

            if (product.Category != ProductCategory.Basic)
            {
                return CommandResult.Failure(EconomyError.NotSoldByWholesaler);
            }

            return Restock(
                trader,
                product,
                quantity,
                GetWholesalePrice(trader, product),
                MoneyFlow.WholesalePurchase,
                EconomyEventType.WholesaleBought);
        }

        /// <summary>Marka sahibi kendi ürününden üretir. Taslakta kurucu tek ürün alıyor, yenisini üretemiyordu.</summary>
        public CommandResult ProduceBrandProduct(string traderId, string productId, int quantity)
        {
            EconomyError error = FindParties(traderId, productId, quantity, out Trader trader, out ProductState product);
            if (error != EconomyError.None)
            {
                return CommandResult.Failure(error);
            }

            if (product.CreatorId != traderId)
            {
                return CommandResult.Failure(EconomyError.NotOwner);
            }

            return Restock(
                trader,
                product,
                quantity,
                GetProductionCost(product),
                MoneyFlow.Production,
                EconomyEventType.Produced);
        }

        /// <summary>Ürünü ilana koyar. İlan ücreti yakılır ve iptalde geri verilmez.</summary>
        public CommandResult CreateListing(string traderId, string productId, int quantity, decimal unitPrice)
        {
            EconomyError error = FindParties(traderId, productId, quantity, out Trader trader, out ProductState product);
            if (error != EconomyError.None)
            {
                return CommandResult.Failure(error);
            }

            if (product.Category == ProductCategory.Collectible && !IsCollectibleWindowOpen)
            {
                return CommandResult.Failure(EconomyError.CollectiblesClosed);
            }

            // Taslak eksi fiyatlı ilana izin veriyordu; alt sınır bunu ve hesaplar arası bedava mal aktarmayı önler.
            if (unitPrice != Money.Round(unitPrice)
                || unitPrice < Money.Round(product.CurrentPrice * Config.MinListingPriceRatio)
                || unitPrice > Money.Round(product.CurrentPrice * Config.MaxListingPriceRatio))
            {
                return CommandResult.Failure(EconomyError.InvalidPrice);
            }

            if (GetStock(trader, productId) < quantity)
            {
                return CommandResult.Failure(EconomyError.NotEnoughStock);
            }

            if (State.Listings.Count(listing => listing.SellerId == traderId) >= Config.MaxListingsPerTrader)
            {
                return CommandResult.Failure(EconomyError.TooManyListings);
            }

            // Bütün parasını mala yatıran oyuncu ücret yüzünden kilitlenmesin diye bakiyeden fazlası istenmez.
            decimal fee = Math.Min(trader.Balance, GetListingFee(quantity, unitPrice));
            MoveMoney(trader, MoneyFlow.ListingFee, -fee);
            var created = new Listing
            {
                Id = CreateId("listing"),
                SellerId = traderId,
                ProductId = productId,
                Quantity = quantity,
                UnitPrice = unitPrice,
                UnitCost = RemoveStock(trader, productId, quantity),
                UnitFee = fee / quantity,
                CreatedAtHour = State.Hour,
            };
            State.Listings.Add(created);
            product.RecentSupply += quantity;
            Emit(EconomyEventType.ListingCreated, traderId, productId, quantity, fee);
            return CommandResult.Success(fee, created.Id);
        }

        public CommandResult CancelListing(string traderId, string listingId)
        {
            Trader? trader = FindTrader(traderId);
            Listing? listing = FindListing(listingId);
            if (trader == null)
            {
                return CommandResult.Failure(EconomyError.TraderNotFound);
            }

            if (listing == null)
            {
                return CommandResult.Failure(EconomyError.ListingNotFound);
            }

            if (listing.SellerId != traderId)
            {
                return CommandResult.Failure(EconomyError.NotOwner);
            }

            ProductState product = GetProduct(listing.ProductId);
            product.RecentSupply = Math.Max(0m, product.RecentSupply - listing.Quantity);
            AddStock(trader, listing.ProductId, listing.Quantity, listing.UnitCost);
            RemoveListing(listing);
            Emit(EconomyEventType.ListingCancelled, traderId, listing.ProductId, listing.Quantity);
            return CommandResult.Success();
        }

        public CommandResult BuyListing(string traderId, string listingId, int quantity)
        {
            Trader? buyer = FindTrader(traderId);
            Listing? listing = FindListing(listingId);
            if (buyer == null)
            {
                return CommandResult.Failure(EconomyError.TraderNotFound);
            }

            if (listing == null)
            {
                return CommandResult.Failure(EconomyError.ListingNotFound);
            }

            if (listing.SellerId == traderId)
            {
                return CommandResult.Failure(EconomyError.OwnListing);
            }

            if (quantity < 1 || quantity > listing.Quantity)
            {
                return CommandResult.Failure(EconomyError.InvalidQuantity);
            }

            if (GetProduct(listing.ProductId).Category == ProductCategory.Collectible && !IsCollectibleWindowOpen)
            {
                return CommandResult.Failure(EconomyError.CollectiblesClosed);
            }

            if (!HasRoomFor(buyer, listing.ProductId, quantity))
            {
                return CommandResult.Failure(EconomyError.StorageFull);
            }

            decimal total = listing.UnitPrice * quantity;
            if (buyer.Balance < total)
            {
                return CommandResult.Failure(EconomyError.NotEnoughBalance);
            }

            buyer.Balance -= total;
            AddStock(buyer, listing.ProductId, quantity, listing.UnitPrice);
            Emit(EconomyEventType.ListingBought, traderId, listing.ProductId, quantity, total, 0m, listing.SellerId);
            SettleSale(listing, quantity, traderId, listing.UnitPrice);
            return CommandResult.Success(total);
        }

        /// <summary>Günlük siparişi depodaki maldan teslim eder; ödül yeni paradır.</summary>
        public CommandResult CompleteOrder(string traderId, string orderId)
        {
            Trader? trader = FindTrader(traderId);
            if (trader == null)
            {
                return CommandResult.Failure(EconomyError.TraderNotFound);
            }

            DailyOrder? order = trader.Orders.Find(candidate => candidate.Id == orderId);
            if (order == null)
            {
                return CommandResult.Failure(EconomyError.OrderNotFound);
            }

            if (order.IsCompleted)
            {
                return CommandResult.Failure(EconomyError.OrderAlreadyCompleted);
            }

            if (GetStock(trader, order.ProductId) < order.Quantity)
            {
                return CommandResult.Failure(EconomyError.NotEnoughStock);
            }

            decimal cost = RemoveStock(trader, order.ProductId, order.Quantity) * order.Quantity;
            order.IsCompleted = true;
            trader.OrdersThisSeason += order.Reward;
            trader.OrderCountThisSeason++;
            MoveMoney(trader, MoneyFlow.OrderReward, order.Reward);
            Emit(
                EconomyEventType.OrderCompleted,
                traderId,
                order.ProductId,
                order.Quantity,
                order.Reward,
                Money.Round(order.Reward - cost));
            RecordDeed(trader, DeedKind.DeliverOrders, order.ProductId, 1m);
            return CommandResult.Success(order.Reward);
        }

        /// <summary>Marka kurar ve ürününü pazara tanıtır. CreatedId yeni ürünün kimliğidir.</summary>
        public CommandResult CreateBrand(
            string traderId,
            string brandName,
            string productName,
            decimal basePrice,
            string iconKey)
        {
            Trader? trader = FindTrader(traderId);
            if (trader == null)
            {
                return CommandResult.Failure(EconomyError.TraderNotFound);
            }

            if (!TryNormalizeName(brandName, out string validBrandName)
                || !TryNormalizeName(productName, out string validProductName))
            {
                return CommandResult.Failure(EconomyError.InvalidName);
            }

            if (basePrice != Money.Round(basePrice)
                || basePrice < Config.MinBrandPrice
                || basePrice > Config.MaxBrandPrice)
            {
                return CommandResult.Failure(EconomyError.InvalidPrice);
            }

            string fullName = $"{validProductName} ({validBrandName})";
            if (State.Products.Exists(product =>
                string.Equals(product.Name, fullName, StringComparison.OrdinalIgnoreCase)))
            {
                return CommandResult.Failure(EconomyError.NameAlreadyUsed);
            }

            if (State.Products.Count(product => product.CreatorId == traderId) >= Config.MaxBrandsPerTrader)
            {
                return CommandResult.Failure(EconomyError.BrandLimitReached);
            }

            if (trader.Balance < Config.BrandRequiredBalance)
            {
                return CommandResult.Failure(EconomyError.NotEnoughBalance);
            }

            MoveMoney(trader, MoneyFlow.BrandFee, -Config.BrandFee);
            decimal dailyCustomers = Config.BrandDailyCustomerBudget / basePrice;
            var created = new ProductState
            {
                Id = CreateId("brand"),
                Name = fullName,
                Category = ProductCategory.Brand,
                BasePrice = basePrice,
                CurrentPrice = basePrice,
                ExactPrice = basePrice,
                DailyCustomers = dailyCustomers,
                DailyQuota = (int)Math.Ceiling(dailyCustomers),
                CreatorId = traderId,
                IconKey = iconKey ?? "",
                PriceHistory = new List<decimal> { basePrice },
            };
            State.Products.Add(created);
            AddStock(trader, created.Id, 1, 0m);
            Emit(EconomyEventType.BrandCreated, traderId, created.Id, 1, Config.BrandFee);
            return CommandResult.Success(Config.BrandFee, created.Id);
        }

        public CommandResult BuyCollectible(string traderId, string productId)
        {
            EconomyError error = FindParties(traderId, productId, 1, out Trader trader, out ProductState product);
            if (error != EconomyError.None)
            {
                return CommandResult.Failure(error);
            }

            if (product.Category != ProductCategory.Collectible)
            {
                return CommandResult.Failure(EconomyError.ProductNotFound);
            }

            if (!IsCollectibleWindowOpen)
            {
                return CommandResult.Failure(EconomyError.CollectiblesClosed);
            }

            if (trader.Balance < product.CurrentPrice)
            {
                return CommandResult.Failure(EconomyError.NotEnoughBalance);
            }

            MoveMoney(trader, MoneyFlow.CollectiblePurchase, -product.CurrentPrice);
            AddStock(trader, productId, 1, product.CurrentPrice);
            CountCollectible(trader, productId, 1);
            Emit(EconomyEventType.CollectibleBought, traderId, productId, 1, product.CurrentPrice);
            return CommandResult.Success(product.CurrentPrice);
        }

        private EconomyError FindParties(
            string traderId,
            string productId,
            int quantity,
            out Trader trader,
            out ProductState product)
        {
            // Hata durumunda çağıran bu değerleri kullanmadan döner.
            trader = FindTrader(traderId)!;
            product = FindProduct(productId)!;
            if (trader == null)
            {
                return EconomyError.TraderNotFound;
            }

            if (product == null)
            {
                return EconomyError.ProductNotFound;
            }

            return quantity < 1 || quantity > Config.MaxQuantityPerCommand
                ? EconomyError.InvalidQuantity
                : EconomyError.None;
        }

        private CommandResult Restock(
            Trader trader,
            ProductState product,
            int quantity,
            decimal unitCost,
            MoneyFlow flow,
            EconomyEventType eventType)
        {
            if (quantity > GetRemainingQuota(trader, product))
            {
                return CommandResult.Failure(EconomyError.QuotaExceeded);
            }

            if (!HasRoomFor(trader, product.Id, quantity))
            {
                return CommandResult.Failure(EconomyError.StorageFull);
            }

            decimal total = unitCost * quantity;
            if (trader.Balance < total)
            {
                return CommandResult.Failure(EconomyError.NotEnoughBalance);
            }

            MoveMoney(trader, flow, -total);
            AddStock(trader, product.Id, quantity, unitCost);
            trader.QuotaUsedToday.TryGetValue(product.Id, out int usedQuantity);
            trader.QuotaUsedToday[product.Id] = usedQuantity + quantity;
            Emit(eventType, trader.Id, product.Id, quantity, total);
            return CommandResult.Success(total);
        }

        /// <summary>
        /// Satılan malın parasını satıcıya, telifini marka sahibine verir. Alıcı ödemesini çağıran
        /// yapar; <paramref name="buyerId"/> null ise alıcı halktan bir müşteridir ve para yeni doğar.
        /// </summary>
        private void SettleSale(Listing listing, int quantity, string? buyerId, decimal unitPrice)
        {
            Trader seller = FindTrader(listing.SellerId)!;
            ProductState product = GetProduct(listing.ProductId);
            decimal total = unitPrice * quantity;
            if (buyerId == null)
            {
                MoveMoney(seller, MoneyFlow.CustomerSale, total);
            }
            else
            {
                seller.Balance += total;
            }

            decimal royalty = 0m;
            if (product.CreatorId != null && product.CreatorId != seller.Id)
            {
                Trader? creator = FindTrader(product.CreatorId);
                if (creator != null)
                {
                    royalty = Money.Round(total * Config.RoyaltyRate);
                    seller.Balance -= royalty;
                    creator.Balance += royalty;
                    Emit(EconomyEventType.RoyaltyReceived, creator.Id, product.Id, quantity, royalty, royalty, seller.Id);
                }
            }

            if (product.Category == ProductCategory.Collectible)
            {
                CountCollectible(seller, product.Id, -quantity);
                CountCollectible(FindTrader(buyerId!)!, product.Id, quantity);
            }

            listing.Quantity -= quantity;
            if (listing.Quantity == 0)
            {
                RemoveListing(listing);
            }
            else
            {
                ShrinkOffers(listing);
            }

            product.RecentDemand += quantity;
            decimal profit = total - royalty - ((listing.UnitCost + listing.UnitFee) * quantity);
            RememberBestSale(seller, listing, quantity, profit);
            Emit(
                EconomyEventType.ListingSold,
                seller.Id,
                product.Id,
                quantity,
                total - royalty,
                Money.Round(profit),
                buyerId);
            RecordSale(seller, product.Id, quantity, Money.Round(profit));
        }

        private static void CountCollectible(Trader trader, string productId, int change)
        {
            trader.CollectiblesBoughtThisSeason.TryGetValue(productId, out int count);
            trader.CollectiblesBoughtThisSeason[productId] = Math.Max(0, count + change);
        }

        private bool TryNormalizeName(string? name, out string normalizedName)
        {
            normalizedName = (name ?? "").Trim();
            return normalizedName.Length >= Config.MinNameLength
                && normalizedName.Length <= Config.MaxNameLength
                && !normalizedName.Any(char.IsControl);
        }
    }
}
