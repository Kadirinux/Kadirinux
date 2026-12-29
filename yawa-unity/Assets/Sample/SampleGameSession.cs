using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Sample
{
    /// <summary>
    /// GEÇİCİ: Ekranları gerçek ekonomi bağlanana kadar dolduran örnek oturum.
    /// Fiyatlar hareket etmez, vergi ve sezon sıfırlaması yoktur; bunlar Yawa.Economy'nin işidir.
    /// </summary>
    public sealed class SampleGameSession : IGameSession
    {
        private const decimal StartingBalance = 100m;
        private const decimal ListingFee = 2m;
        private const int ShowcaseDays = 3;

        private static readonly BrandTerms Terms = new BrandTerms(5000m, 2000m);

        private readonly List<ProductView> products = CreateProducts();
        private readonly List<ListingView> listings = CreateListings();
        private readonly Dictionary<string, InventoryView> inventory = new Dictionary<string, InventoryView>();
        private readonly HashSet<string> followedTraderIds = new HashSet<string>();
        private readonly string playerName;
        private decimal balance = StartingBalance;
        private DateTimeOffset currentTime;
        private int nextListingNumber = 1;

        public SampleGameSession(string playerName, DateTimeOffset now)
        {
            this.playerName = playerName;
            currentTime = now;
            inventory["elma"] = new InventoryView("elma", 5, 10m);
            inventory["ekmek"] = new InventoryView("ekmek", 5, 2m);
            Current = CreateSnapshot();
        }

        public event Action? Changed;

        public GameSnapshot Current { get; private set; }

        public Task<ActionResult> BuyAsync(string listingId)
        {
            ListingView? listing = listings.FirstOrDefault(item => item.Id == listingId);
            if (listing == null)
            {
                return Fail("Bu ilan az önce satıldı.");
            }

            if (listing.IsMine)
            {
                return Fail("Kendi ilanını satın alamazsın.");
            }

            if (balance < listing.Price)
            {
                return Fail($"{YawaFormat.Money(listing.Price - balance)} eksiğin var.");
            }

            balance -= listing.Price;
            listings.Remove(listing);
            AddToInventory(listing.ProductId, listing.Price);
            return Succeed("Ürün depona girdi.");
        }

        public Task<ActionResult> CreateListingAsync(string productId, decimal price)
        {
            if (price <= 0m)
            {
                return Fail("Fiyat sıfırdan büyük olmalı.");
            }

            if (!inventory.TryGetValue(productId, out InventoryView? owned))
            {
                return Fail("Deponda bu üründen yok.");
            }

            if (balance < ListingFee)
            {
                return Fail($"İlan açmak {YawaFormat.Money(ListingFee)} tutuyor.");
            }

            balance -= ListingFee;
            if (owned.Quantity == 1)
            {
                inventory.Remove(productId);
            }
            else
            {
                inventory[productId] = new InventoryView(productId, owned.Quantity - 1, owned.AverageCost);
            }

            listings.Insert(0, new ListingView($"mine-{nextListingNumber++}", productId, playerName, price, true));
            return Succeed("İlanın tezgâhta.");
        }

        public Task<ActionResult> CreateBrandAsync(BrandRequest request)
        {
            if (balance < Terms.RequiredBalance)
            {
                return Fail($"Marka kurmak için {YawaFormat.Money(Terms.RequiredBalance)} gerekiyor.");
            }

            balance -= Terms.Cost;
            string productId = $"brand-{products.Count}";
            products.Add(new ProductView(
                productId,
                $"{request.ProductName} ({request.BrandName})",
                ProductKind.Brand,
                request.BasePrice,
                new[] { request.BasePrice }));
            AddToInventory(productId, 0m);
            return Succeed($"{request.BrandName} artık senin markan!");
        }

        public Task<ActionResult> ToggleFollowAsync(string traderId)
        {
            TraderView? trader = Current.Traders.FirstOrDefault(item => item.Id == traderId);
            if (trader == null || trader.IsMe)
            {
                return Fail("Bu tüccar takip edilemez.");
            }

            bool isFollowing = followedTraderIds.Add(traderId);
            if (!isFollowing)
            {
                followedTraderIds.Remove(traderId);
            }

            return Succeed(isFollowing ? $"{trader.Name} takipte." : $"{trader.Name} takipten çıktı.");
        }

        public void Tick(DateTimeOffset now)
        {
            DateTimeOffset previousSeasonEnd = Current.Season.EndsAt;
            bool wasShowcaseOpen = Current.Season.IsShowcaseOpen;
            currentTime = now;
            Current = CreateSnapshot();
            if (Current.Season.EndsAt != previousSeasonEnd || Current.Season.IsShowcaseOpen != wasShowcaseOpen)
            {
                Changed?.Invoke();
            }
        }

        private static Task<ActionResult> Fail(string message) => Task.FromResult(ActionResult.Failure(message));

        private Task<ActionResult> Succeed(string message)
        {
            Publish();
            return Task.FromResult(ActionResult.Success(message));
        }

        private void AddToInventory(string productId, decimal unitCost)
        {
            inventory.TryGetValue(productId, out InventoryView? owned);
            int quantity = (owned?.Quantity ?? 0) + 1;
            decimal totalCost = ((owned?.Quantity ?? 0) * (owned?.AverageCost ?? 0m)) + unitCost;
            inventory[productId] = new InventoryView(productId, quantity, totalCost / quantity);
        }

        private void Publish()
        {
            Current = CreateSnapshot();
            Changed?.Invoke();
        }

        private GameSnapshot CreateSnapshot()
        {
            var seasonStart = new DateTimeOffset(currentTime.Year, currentTime.Month, 1, 0, 0, 0, currentTime.Offset);
            DateTimeOffset seasonEnd = seasonStart.AddMonths(1);
            var season = new SeasonView(seasonStart, seasonEnd, currentTime, seasonEnd - currentTime <= TimeSpan.FromDays(ShowcaseDays));
            var ownedItems = inventory.Values.ToList();
            decimal inventoryValue = ownedItems.Sum(item =>
                item.Quantity * products.First(product => product.Id == item.ProductId).CurrentPrice);

            return new GameSnapshot(
                playerName,
                balance,
                ListingFee,
                Terms,
                season,
                products.ToList(),
                listings.ToList(),
                ownedItems,
                CreateTraders(balance + inventoryValue),
                new[] { new NewsView("Don vurdu, elma bahçeleri zarar gördü", "elma", true) });
        }

        private List<TraderView> CreateTraders(decimal playerAssets)
        {
            // İsimler taslaktaki beş bot tüccardan gelir.
            var traders = new List<TraderView>
            {
                CreateTrader("kaya", "Kaya", 1840m),
                CreateTrader("yildiz", "Yıldız", 1215m),
                CreateTrader("demir", "Demir", 760m),
                CreateTrader("akarsu", "Akarsu", 430m),
                CreateTrader("ates", "Ateş", 95m),
                new TraderView("me", playerName, playerAssets, false, true),
            };
            return traders.OrderByDescending(trader => trader.TotalAssets).ToList();
        }

        private TraderView CreateTrader(string id, string name, decimal totalAssets) =>
            new TraderView(id, name, totalAssets, followedTraderIds.Contains(id), false);

        private static List<ProductView> CreateProducts() => new List<ProductView>
        {
            CreateProduct("ekmek", "Ekmek", ProductKind.Standard, 2m, 2.1m, 2.2m, 2m, 2.1m),
            CreateProduct("elma", "Elma", ProductKind.Standard, 10m, 9.4m, 9.8m, 10.6m, 11.9m),
            CreateProduct("telefon", "Telefon", ProductKind.Standard, 100m, 112m, 108m, 104m, 98m),
            CreateProduct("bilgisayar", "Bilgisayar", ProductKind.Standard, 200m, 196m, 205m, 211m, 214m),
            CreateProduct("altin", "Altın Külçe", ProductKind.Standard, 500m, 505m, 512m, 509m, 526m),
            CreateProduct("araba", "Araba", ProductKind.Standard, 1000m, 1040m, 1010m, 985m, 972m),
            CreateProduct("elmas_kilic", "Elmas Kılıç", ProductKind.Collection, 10000m),
            CreateProduct("altin_tac", "Altın Taç", ProductKind.Collection, 15000m),
            CreateProduct("ejderha_yumurtasi", "Ejderha Yumurtası", ProductKind.Collection, 25000m),
        };

        private static ProductView CreateProduct(string id, string name, ProductKind kind, decimal basePrice, params decimal[] history) =>
            new ProductView(id, name, kind, basePrice, history.Length == 0 ? new[] { basePrice } : history);

        private static List<ListingView> CreateListings() => new List<ListingView>
        {
            new ListingView("sample-1", "elma", "Kaya", 11.5m, false),
            new ListingView("sample-2", "elma", "Akarsu", 12.4m, false),
            new ListingView("sample-3", "ekmek", "Demir", 2m, false),
            new ListingView("sample-4", "telefon", "Yıldız", 96m, false),
            new ListingView("sample-5", "bilgisayar", "Kaya", 219m, false),
            new ListingView("sample-6", "altin", "Ateş", 530m, false),
        };
    }
}
