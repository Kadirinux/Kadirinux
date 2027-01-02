#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Yawa.Economy
{
    /// <summary>Botun diğer tüccarlarla konuşan yanı.</summary>
    public sealed partial class BotTrader
    {
        private const decimal FRESH_LISTING_FLOOR = 0.92m;
        private const decimal OLD_LISTING_FLOOR = 0.84m;
        private const decimal MIN_OFFER_MARKET_RATIO = 0.88m;
        private const decimal MAX_OFFER_MARKET_RATIO = 0.98m;
        private const decimal MAX_INTERESTING_PRICE_RATIO = 1.3m;
        private const decimal EXPENSIVE_RATIO = 1.12m;
        private const decimal CHEAP_RATIO = 0.98m;
        private const decimal OFFER_CHANCE = 0.3m;
        private const decimal FOLLOWER_OFFER_CHANCE = 0.6m;
        private const decimal COMMENT_CHANCE = 0.2m;
        private const int SHELVES_PER_VISIT = 3;

        // Beklemiş malı biraz zararına da verir; yoksa pahalıya aldığı mal hiç inmez, pazarlık anlamsız kalırdı.
        private const decimal OLD_LISTING_COST_SHARE = 0.95m;
        private const int SOFTENING_HOURS = 8;

        /// <summary>Her saat yapılır: soru ve teklif bekleyen oyuncu botun bir sonraki uğrayışını beklemez.</summary>
        public void Answer()
        {
            foreach (Offer offer in engine.State.Offers.ToList())
            {
                Listing? listing = engine.FindListing(offer.ListingId);
                if (listing?.SellerId != Personality.TraderId)
                {
                    continue;
                }

                if (offer.UnitPrice >= GetLowestPrice(listing))
                {
                    engine.AcceptOffer(Personality.TraderId, offer.Id);
                }
                else
                {
                    engine.RejectOffer(Personality.TraderId, offer.Id);
                }
            }

            ReplyToQuestions();
        }

        /// <summary>Botun razı olacağı en düşük fiyat. Beklemiş ilanda daha yumuşaktır; yeni malını zararına satmaz.</summary>
        public decimal GetLowestPrice(Listing listing)
        {
            bool isOld = engine.State.Hour - listing.CreatedAtHour >= SOFTENING_HOURS;
            decimal marketPrice = engine.FindProduct(listing.ProductId)!.CurrentPrice;
            decimal floor = Math.Max(
                marketPrice * (isOld ? OLD_LISTING_FLOOR : FRESH_LISTING_FLOOR),
                (listing.UnitCost + listing.UnitFee) * (isOld ? OLD_LISTING_COST_SHARE : 1m));

            // Yukarı yuvarlanır ki söylediği fiyat zarar ettirmesin.
            return Math.Min(listing.UnitPrice, Math.Ceiling(floor));
        }

        /// <summary>Soruya yanıt işe yarar bilgi taşır: botun gerçekten kabul edeceği fiyat.</summary>
        private void ReplyToQuestions()
        {
            List<Comment> comments = engine.State.Comments;
            foreach (Comment question in comments
                .Where(comment => comment.AuthorId != Personality.TraderId && !SocialPhrases.IsOpinion(comment.Text)).ToList())
            {
                Listing? listing = engine.FindListing(question.ListingId);
                if (listing?.SellerId != Personality.TraderId || comments.Exists(comment => comment.ReplyToId == question.Id))
                {
                    continue;
                }

                decimal lowestPrice = GetLowestPrice(listing);
                string reply = lowestPrice < listing.UnitPrice
                    ? SocialPhrases.DescribeLowestPrice(lowestPrice)
                    : SocialPhrases.FIRM_PRICE;
                engine.AddComment(Personality.TraderId, listing.Id, reply, question.Id);
            }
        }

        /// <summary>Uğrayışın sonunda birkaç tezgâha bakar; teklif verir ya da fikrini yazar.</summary>
        private void Mingle(Trader trader)
        {
            List<Listing> candidates = engine.State.Listings
                .Where(listing => listing.SellerId != trader.Id)
                .Where(listing => engine.FindProduct(listing.ProductId)!.Category != ProductCategory.Collectible)
                .ToList();
            // Önce tüccar, sonra ilanı seçilir; tek ilanı olan da çok ilanı olan kadar ziyaret alır.
            List<IGrouping<string, Listing>> shelves = candidates.GroupBy(listing => listing.SellerId).ToList();
            for (int look = 0; look < SHELVES_PER_VISIT && shelves.Count > 0; look++)
            {
                int index = random.NextInt(shelves.Count);
                List<Listing> shelf = shelves[index].ToList();
                LookAt(trader, shelf[random.NextInt(shelf.Count)]);
                shelves.RemoveAt(index);
            }
        }

        private void LookAt(Trader trader, Listing listing)
        {
            ProductState product = engine.FindProduct(listing.ProductId)!;
            decimal priceRatio = listing.UnitPrice / product.CurrentPrice;

            // Takip ettiği tüccarın tezgâhına daha sık bakar; takipçi kazanmanın karşılığı budur.
            bool isFollowing = engine.IsFollowing(trader.Id, listing.SellerId);
            if (random.Chance(isFollowing ? FOLLOWER_OFFER_CHANCE : OFFER_CHANCE) && priceRatio <= MAX_INTERESTING_PRICE_RATIO)
            {
                OfferFor(trader, listing, product);
            }

            bool hasCommented = engine.State.Comments.Exists(comment => comment.ListingId == listing.Id && comment.AuthorId == trader.Id);
            if (random.Chance(COMMENT_CHANCE) && !hasCommented)
            {
                engine.AddComment(trader.Id, listing.Id, SocialPhrases.DescribePrice(priceRatio, EXPENSIVE_RATIO, CHEAP_RATIO));
            }
        }

        private void OfferFor(Trader trader, Listing listing, ProductState product)
        {
            decimal unitPrice = Money.Round(
                product.CurrentPrice * random.NextBetween(MIN_OFFER_MARKET_RATIO, MAX_OFFER_MARKET_RATIO));
            int wanted = Math.Max(1, (int)Math.Ceiling(product.DailyCustomers / 2m));
            int affordable = unitPrice > 0m ? (int)(trader.Balance * Personality.SpendRatio / unitPrice) : 0;
            int quantity = Math.Min(Math.Min(wanted, affordable), listing.Quantity);
            quantity = Math.Min(quantity, engine.GetRoomFor(trader, product.Id));
            if (quantity > 0)
            {
                // Uygunsuz teklif (ilan zaten daha ucuz, teklif bekliyor) motorda reddedilir.
                engine.MakeOffer(trader.Id, listing.Id, quantity, unitPrice);
            }
        }
    }

    /// <summary>Botların yorum cümleleri. Oyuncuya fiyatının nasıl göründüğünü anlatır.</summary>
    public static class SocialPhrases
    {
        public const string FIRM_PRICE = "Bu fiyattan aşağı inemem.";
        public const string EXPENSIVE = "Biraz pahalı. Fiyatı indirirsen alırım.";
        public const string CHEAP = "Bu fiyata çok gitmez, kaçar.";
        public const string FAIR = "Fiyatı makul görünüyor.";

        /// <summary>Soru sormayan hazır yorum; yanıtlanırsa ilanın altı aynı sözle dolar.</summary>
        public static bool IsOpinion(string text) => text == EXPENSIVE || text == CHEAP || text == FAIR;

        public static string DescribeLowestPrice(decimal price) =>
            // Telefonda Türkçe kültür verisi bulunmayabilir; virgül elle konur.
            $"Son fiyatım {price.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',')} Yawa.";

        public static string DescribePrice(decimal priceRatio, decimal expensiveRatio, decimal cheapRatio) =>
            priceRatio >= expensiveRatio ? EXPENSIVE : priceRatio <= cheapRatio ? CHEAP : FAIR;
    }
}
