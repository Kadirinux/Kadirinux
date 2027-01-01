#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Economy
{
    /// <summary>Tüccarların birbiriyle ilişkisi: teklif, yorum, takip; ayrıca yan oyunun ödülü.</summary>
    public sealed partial class EconomyEngine
    {
        // FNV-1a sabitleri
        private const ulong SIDE_GAME_SALT = 14695981039346656037UL;
        private const ulong HASH_PRIME = 1099511628211UL;

        public Offer? FindOffer(string offerId) => State.Offers.Find(offer => offer.Id == offerId);

        /// <summary>Arz: ürünün şu an tezgâhlarda duran toplam adedi.</summary>
        public int GetMarketSupply(string productId) =>
            State.Listings.Where(listing => listing.ProductId == productId).Sum(listing => listing.Quantity);

        /// <summary>Talep: haberler dahil, bir günde gelmesi beklenen müşteri.</summary>
        public int GetDailyDemand(ProductState product) =>
            product.Category == ProductCategory.Collectible
                ? 0
                : (int)Math.Round(GetHourlyCustomers(product) * Config.HoursPerDay, MidpointRounding.AwayFromZero);

        /// <summary>
        /// İlana daha düşük fiyat önerir. Para kabul anında çekilir; o zamana kadar alıcı parasını
        /// kullanabilsin diye bakiye kilitlenmez.
        /// </summary>
        public CommandResult MakeOffer(string buyerId, string listingId, int quantity, decimal unitPrice)
        {
            Trader? buyer = FindTrader(buyerId);
            Listing? listing = FindListing(listingId);
            if (buyer == null)
            {
                return CommandResult.Failure(EconomyError.TraderNotFound);
            }

            if (listing == null)
            {
                return CommandResult.Failure(EconomyError.ListingNotFound);
            }

            if (listing.SellerId == buyerId)
            {
                return CommandResult.Failure(EconomyError.OwnListing);
            }

            if (quantity < 1 || quantity > listing.Quantity)
            {
                return CommandResult.Failure(EconomyError.InvalidQuantity);
            }

            if (unitPrice != Money.Round(unitPrice) || unitPrice < GetMinOfferPrice(listing) || unitPrice >= listing.UnitPrice)
            {
                return CommandResult.Failure(EconomyError.InvalidPrice);
            }

            if (!HasRoomFor(buyer, listing.ProductId, quantity))
            {
                return CommandResult.Failure(EconomyError.StorageFull);
            }

            if (buyer.Balance < unitPrice * quantity)
            {
                return CommandResult.Failure(EconomyError.NotEnoughBalance);
            }

            List<Offer> openOffers = State.Offers.Where(offer => offer.BuyerId == buyerId).ToList();
            if (openOffers.Exists(offer => offer.ListingId == listingId))
            {
                return CommandResult.Failure(EconomyError.OfferAlreadyMade);
            }

            if (openOffers.Count >= Config.MaxOpenOffersPerTrader)
            {
                return CommandResult.Failure(EconomyError.TooManyOffers);
            }

            var created = new Offer
            {
                Id = CreateId("offer"),
                ListingId = listingId,
                BuyerId = buyerId,
                Quantity = quantity,
                UnitPrice = unitPrice,
                CreatedAtHour = State.Hour,
            };
            State.Offers.Add(created);
            EmitOffer(EconomyEventType.OfferReceived, listing.SellerId, listing, created, buyerId);
            return CommandResult.Success(unitPrice * quantity, created.Id);
        }

        public decimal GetMinOfferPrice(Listing listing) => Money.Round(listing.UnitPrice * Config.MinOfferRatio);

        public CommandResult AcceptOffer(string sellerId, string offerId)
        {
            EconomyError error = FindOfferForSeller(sellerId, offerId, out Offer offer, out Listing listing);
            if (error != EconomyError.None)
            {
                return CommandResult.Failure(error);
            }

            if (GetProduct(listing.ProductId).Category == ProductCategory.Collectible && !IsCollectibleWindowOpen)
            {
                return CommandResult.Failure(EconomyError.CollectiblesClosed);
            }

            Trader buyer = FindTrader(offer.BuyerId)!;
            decimal total = offer.UnitPrice * offer.Quantity;
            State.Offers.Remove(offer);
            if (buyer.Balance < total || !HasRoomFor(buyer, listing.ProductId, offer.Quantity))
            {
                // Alıcı arada parasını harcamış ya da deposunu doldurmuş: teklif düşer, mal satıcıda kalır.
                EmitOffer(EconomyEventType.OfferClosed, buyer.Id, listing, offer, sellerId);
                return CommandResult.Failure(EconomyError.BuyerCannotPay);
            }

            buyer.Balance -= total;
            AddStock(buyer, listing.ProductId, offer.Quantity, offer.UnitPrice);
            EmitOffer(EconomyEventType.OfferAccepted, buyer.Id, listing, offer, sellerId);
            SettleSale(listing, offer.Quantity, buyer.Id, offer.UnitPrice);
            RecordDeed(buyer, DeedKind.StrikeDeals, listing.ProductId, 1m);
            RecordDeed(FindTrader(sellerId)!, DeedKind.StrikeDeals, listing.ProductId, 1m);
            return CommandResult.Success(total);
        }

        public CommandResult RejectOffer(string sellerId, string offerId)
        {
            EconomyError error = FindOfferForSeller(sellerId, offerId, out Offer offer, out Listing listing);
            if (error != EconomyError.None)
            {
                return CommandResult.Failure(error);
            }

            State.Offers.Remove(offer);
            EmitOffer(EconomyEventType.OfferRejected, offer.BuyerId, listing, offer, sellerId);
            return CommandResult.Success();
        }

        public CommandResult WithdrawOffer(string buyerId, string offerId)
        {
            Offer? offer = FindOffer(offerId);
            if (offer == null)
            {
                return CommandResult.Failure(EconomyError.OfferNotFound);
            }

            if (offer.BuyerId != buyerId)
            {
                return CommandResult.Failure(EconomyError.NotOwner);
            }

            State.Offers.Remove(offer);
            return CommandResult.Success();
        }

        /// <summary>İlanın altına yazar; <paramref name="replyToId"/> verilirse o yoruma yanıttır.</summary>
        public CommandResult AddComment(string authorId, string listingId, string? text, string? replyToId = null)
        {
            Listing? listing = FindListing(listingId);
            if (FindTrader(authorId) == null)
            {
                return CommandResult.Failure(EconomyError.TraderNotFound);
            }

            if (listing == null)
            {
                return CommandResult.Failure(EconomyError.ListingNotFound);
            }

            // '<' engellenir: arayüz etiketleri zengin metin olarak yorumlar.
            string validText = (text ?? "").Trim();
            if (validText.Length == 0
                || validText.Length > Config.MaxCommentLength
                || validText.Any(letter => char.IsControl(letter) || letter == '<'))
            {
                return CommandResult.Failure(EconomyError.InvalidComment);
            }

            List<Comment> thread = State.Comments.Where(comment => comment.ListingId == listingId).ToList();
            Comment? parent = replyToId == null ? null : thread.Find(comment => comment.Id == replyToId);
            if (replyToId != null && parent == null)
            {
                return CommandResult.Failure(EconomyError.CommentNotFound);
            }

            // Satıcı her soruya yanıt verebilsin diye sınır yalnızca ziyaretçileredir.
            if (authorId != listing.SellerId
                && thread.Count(comment => comment.AuthorId == authorId) >= Config.MaxCommentsPerListing)
            {
                return CommandResult.Failure(EconomyError.TooManyComments);
            }

            var created = new Comment
            {
                Id = CreateId("comment"),
                ListingId = listingId,
                AuthorId = authorId,
                Text = validText,
                ReplyToId = replyToId,
                CreatedAtHour = State.Hour,
            };
            State.Comments.Add(created);
            string readerId = parent?.AuthorId ?? listing.SellerId;
            if (readerId != authorId)
            {
                Emit(EconomyEventType.CommentReceived, readerId, listing.ProductId, counterpartyId: authorId, subjectId: created.Id);
            }

            return CommandResult.Success(createdId: created.Id);
        }

        public bool IsFollowing(string followerId, string followedId) =>
            State.Follows.Exists(follow => follow.FollowerId == followerId && follow.FollowedId == followedId);

        public CommandResult Follow(string followerId, string followedId)
        {
            if (FindTrader(followerId) == null || FindTrader(followedId) == null || followerId == followedId)
            {
                return CommandResult.Failure(EconomyError.TraderNotFound);
            }

            if (!IsFollowing(followerId, followedId))
            {
                State.Follows.Add(new FollowLink { FollowerId = followerId, FollowedId = followedId });
            }

            return CommandResult.Success();
        }

        public CommandResult Unfollow(string followerId, string followedId)
        {
            State.Follows.RemoveAll(follow => follow.FollowerId == followerId && follow.FollowedId == followedId);
            return CommandResult.Success();
        }

        /// <summary>
        /// Yan oyundan bir günde kazanılabilecek en çok para. Varlığa bağlıdır, böylece sezon
        /// boyunca anlamlı kalır ama ticaretin yerini tutmaz.
        /// </summary>
        public decimal GetSideGameDailyLimit(Trader trader) => Money.Round(Clamp(
            GetSeasonScore(trader) * Config.SideGameDailyShare, Config.MinSideGameDaily, Config.MaxSideGameDaily));

        /// <summary>Bugün yan oyundan daha ne kadar kazanılabilir.</summary>
        public decimal GetSideGameRemaining(Trader trader) =>
            Math.Max(0m, GetSideGameDailyLimit(trader) - trader.SideGameEarnedToday);

        /// <summary>
        /// Sıradaki elin tohumu. Yalnızca el bitince değişir; oyuncu çıkıp girerek iyi tahta arayamaz.
        /// </summary>
        public ulong GetSideGameSeed(Trader trader)
        {
            // string.GetHashCode her çalışmada değişebildiği için kimlik elle karılır.
            ulong seed = SIDE_GAME_SALT;
            unchecked
            {
                foreach (char letter in trader.Id)
                {
                    seed = (seed ^ letter) * HASH_PRIME;
                }

                return (seed ^ (ulong)trader.SideGamesPlayed) * HASH_PRIME;
            }
        }

        /// <param name="performance">0 ile 1 arasında başarı. Çevrimiçi oyunda sunucu kendi hesaplamalıdır.</param>
        public CommandResult RewardSideGame(string traderId, decimal performance)
        {
            Trader? trader = FindTrader(traderId);
            if (trader == null)
            {
                return CommandResult.Failure(EconomyError.TraderNotFound);
            }

            trader.SideGamesPlayed++;
            decimal fullReward = GetSideGameDailyLimit(trader) / Config.SideGamePlaysPerDay;
            decimal reward = Math.Min(
                GetSideGameRemaining(trader),
                Money.Round(fullReward * Clamp(performance, 0m, 1m)));
            if (reward > 0m)
            {
                trader.SideGameEarnedToday += reward;
                MoveMoney(trader, MoneyFlow.SideGame, reward);
                Emit(EconomyEventType.SideGameRewarded, traderId, amount: reward);
            }

            return CommandResult.Success(reward);
        }

        private void ExpireOffers()
        {
            foreach (Offer offer in State.Offers.Where(offer => State.Hour - offer.CreatedAtHour >= Config.OfferLifetimeHours).ToList())
            {
                State.Offers.Remove(offer);
                EmitOffer(EconomyEventType.OfferClosed, offer.BuyerId, FindListing(offer.ListingId)!, offer, null);
            }
        }

        /// <summary>İlan tezgâhtan kalkınca bekleyen teklifleri ve yorumları da kalkar.</summary>
        private void RemoveListing(Listing listing)
        {
            State.Listings.Remove(listing);
            State.Comments.RemoveAll(comment => comment.ListingId == listing.Id);
            foreach (Offer offer in State.Offers.Where(offer => offer.ListingId == listing.Id).ToList())
            {
                State.Offers.Remove(offer);
                EmitOffer(EconomyEventType.OfferClosed, offer.BuyerId, listing, offer, listing.SellerId);
            }
        }

        /// <summary>İlanın bir kısmı satılınca teklifler kalan adedi aşmasın.</summary>
        private void ShrinkOffers(Listing listing)
        {
            foreach (Offer offer in State.Offers.Where(offer => offer.ListingId == listing.Id))
            {
                offer.Quantity = Math.Min(offer.Quantity, listing.Quantity);
            }
        }

        private EconomyError FindOfferForSeller(string sellerId, string offerId, out Offer offer, out Listing listing)
        {
            // Hata durumunda çağıran bu değerleri kullanmadan döner.
            offer = FindOffer(offerId)!;
            listing = offer == null ? null! : FindListing(offer.ListingId)!;
            if (offer == null || listing == null)
            {
                return EconomyError.OfferNotFound;
            }

            return listing.SellerId == sellerId ? EconomyError.None : EconomyError.NotOwner;
        }

        private void EmitOffer(EconomyEventType type, string readerId, Listing listing, Offer offer, string? counterpartyId) => Emit(
            type,
            readerId,
            listing.ProductId,
            offer.Quantity,
            offer.UnitPrice * offer.Quantity,
            counterpartyId: counterpartyId,
            subjectId: offer.Id);
    }
}
