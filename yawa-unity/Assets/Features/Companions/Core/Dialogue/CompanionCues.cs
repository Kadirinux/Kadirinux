using System;
using System.Linq;
using Yawa.Shared.Contracts;

namespace Yawa.Companions.Core
{
    /// <summary>Oyun durumundan eşlikçi olayı ve gerçek tutarlar üretir.</summary>
    public static class CompanionCues
    {
        /// <summary>Zarar, toplam varlığın bu payını aşarsa Hesna Hanım devreye girer.</summary>
        private const decimal BigLossShare = 0.05m;

        public static CompanionEvent FromNotice(SessionNotice notice, GameSnapshot snapshot, out EventDetails details)
        {
            details = ForProduct(snapshot, notice.ProductId).With(Slot.Amount, (double)notice.Amount).With(Slot.Price, (double)notice.Amount);
            switch (notice.Kind)
            {
                case SessionNoticeKind.SoldWithProfit: return CompanionEvent.Sold;
                case SessionNoticeKind.SoldWithLoss:
                    decimal loss = -notice.Profit;
                    details.With(Slot.Amount, (double)loss).With(Slot.BoughtFor, (double)(notice.Amount + loss));
                    return loss >= snapshot.TotalAssets * BigLossShare ? CompanionEvent.BigLoss : CompanionEvent.SmallLoss;
                case SessionNoticeKind.RoyaltyReceived: return CompanionEvent.RoyaltyReceived;
                case SessionNoticeKind.TaxPaid: return CompanionEvent.Tax;
                case SessionNoticeKind.AidReceived: return CompanionEvent.AidReceived;
                case SessionNoticeKind.TruckReturned:
                case SessionNoticeKind.DreamCompleted:
                case SessionNoticeKind.ChapterCompleted: return CompanionEvent.OrderCompleted;
                case SessionNoticeKind.SeasonEnded: return CompanionEvent.SeasonEnded;
                case SessionNoticeKind.NewsPublished: return FromNews(notice, snapshot);
                case SessionNoticeKind.ChapterOpened:
                case SessionNoticeKind.RumorHeard: return CompanionEvent.News;
                case SessionNoticeKind.FollowerGained:
                    details.With(Slot.Person, notice.PersonName);
                    return CompanionEvent.GotFollower;
                default: throw new ArgumentOutOfRangeException(nameof(notice), notice.Kind, "Bilinmeyen haber türü.");
            }
        }

        /// <summary>Yeni ilan pahalıysa oyuncu boşuna beklemesin diye uyarı olayı seçilir.</summary>
        public static CompanionEvent FromListing(IGameSession session, string productId, out EventDetails details)
        {
            GameSnapshot snapshot = session.Current;
            details = ForProduct(snapshot, productId);
            ProductView product = snapshot.FindProduct(productId);
            ListingView listing = snapshot.Listings.LastOrDefault(item => item.IsMine && item.ProductId == productId);
            if (product == null || listing == null) return CompanionEvent.Listed;
            if (session.GetListingQuote(productId, listing.Quantity, listing.UnitPrice).Outlook != SaleOutlook.Unlikely) return CompanionEvent.Listed;
            details.With(Slot.Price, (double)product.CurrentPrice);
            return CompanionEvent.Overpriced;
        }

        public static EventDetails ForOffer(SocialNotice notice, GameSnapshot snapshot) =>
            ForProduct(snapshot, notice.ProductId).With(Slot.Person, notice.PersonName).With(Slot.Price, (double)notice.Amount);

        public static EventDetails ForProduct(GameSnapshot snapshot, string productId)
        {
            var details = new EventDetails();
            string productName = string.IsNullOrEmpty(productId) ? null : snapshot.FindProduct(productId)?.Name;
            return productName == null ? details : details.With(Slot.Item, productName);
        }

        private static CompanionEvent FromNews(SessionNotice notice, GameSnapshot snapshot)
        {
            // Haber listesi yeniden eskiye sıralıdır; aynı ürünün ilk haberi bu bildirimdir.
            NewsView news = snapshot.News.FirstOrDefault(item => item.ProductId == notice.ProductId);
            switch (news?.Trend)
            {
                case PriceTrend.Rising: return CompanionEvent.NewsUp;
                case PriceTrend.Falling: return CompanionEvent.NewsDown;
                default: return CompanionEvent.News;
            }
        }
    }
}
