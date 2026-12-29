using System.Collections.Generic;
using System.Linq;
using Yawa.Online.Wire;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Online
{
    /// <summary>Sunucudaki olayları oyuncuya gösterilecek cümlelere çevirir.</summary>
    internal static class OnlineNoticeFactory
    {
        public static IEnumerable<SessionNotice> CreateGameNotices(IReadOnlyList<EventRow> events, GameSnapshot snapshot)
        {
            // Oyuncu yokken biriken satışlar açılışta ürün başına tek haber olur.
            foreach (IGrouping<string, EventRow> sales in events.Where(item => item.Type == "ListingSold").GroupBy(item => item.ProductId))
            {
                yield return CreateSale(sales.ToList(), GetProductName(snapshot, sales.Key));
            }

            decimal royalty = events.Where(item => item.Type == "RoyaltyReceived").Sum(item => item.Amount);
            if (royalty > 0m)
            {
                yield return new SessionNotice(SessionNoticeKind.RoyaltyReceived, $"Markandan {YawaFormat.Money(royalty)} telif geldi.", amount: royalty);
            }

            // Uzun aradan sonra eski haberler üst üste açılmasın, yalnızca sonuncusu gösterilir.
            EventRow? latestNews = events.LastOrDefault(item => item.Type == "NewsPublished");
            foreach (EventRow item in events)
            {
                switch (item.Type)
                {
                    case "TaxPaid":
                        yield return new SessionNotice(SessionNoticeKind.TaxPaid, $"Vergi memuru {YawaFormat.Money(item.Amount)} aldı.", amount: item.Amount);
                        break;
                    case "AidReceived":
                        yield return new SessionNotice(SessionNoticeKind.AidReceived, "Komşular sana elma ve ekmek getirdi.");
                        break;
                    case "NewsPublished" when item == latestNews:
                        yield return new SessionNotice(SessionNoticeKind.NewsPublished, item.Note, item.ProductId);
                        break;
                    case "FollowerGained":
                        yield return new SessionNotice(
                            SessionNoticeKind.FollowerGained,
                            $"{GetPersonName(item)} seni takip etmeye başladı!",
                            personName: GetPersonName(item));
                        break;
                    case "SeasonEnded":
                        yield return new SessionNotice(
                            SessionNoticeKind.SeasonEnded,
                            $"{item.Note}. sezon bitti, {item.Quantity}. oldun! Yeni sezon başladı.",
                            amount: item.Amount);
                        break;
                }
            }
        }

        public static IEnumerable<SocialNotice> CreateSocialNotices(IReadOnlyList<EventRow> events, GameSnapshot snapshot)
        {
            foreach (EventRow item in events)
            {
                string person = GetPersonName(item);
                string goods = $"{item.Quantity} {GetProductName(snapshot, item.ProductId)}";
                string price = YawaFormat.Money(item.Amount);
                (SocialNoticeKind Kind, string Message)? notice = item.Type switch
                {
                    "OfferReceived" => (SocialNoticeKind.OfferReceived, $"{person}, {goods} için {price} teklif etti."),
                    "OfferAccepted" => (SocialNoticeKind.OfferAccepted, $"{person} teklifini kabul etti! {goods} depona girdi."),
                    "OfferRejected" => (SocialNoticeKind.OfferRejected, $"{person} teklifini az buldu. Son fiyatını yorumdan sorabilirsin."),
                    "OfferClosed" => (SocialNoticeKind.OfferClosed, $"{goods} teklifin düştü."),
                    "CommentReceived" => (SocialNoticeKind.CommentReceived, $"{person}: {item.Note}"),
                    "BargainListed" => (SocialNoticeKind.BargainListed,
                        $"{person} piyasanın altında {GetProductName(snapshot, item.ProductId)} satıyor: {price}."),
                    _ => null,
                };
                if (notice.HasValue)
                {
                    yield return new SocialNotice(notice.Value.Kind, notice.Value.Message, item.ProductId, person, item.Amount);
                }
            }
        }

        private static SessionNotice CreateSale(IReadOnlyList<EventRow> sales, string productName)
        {
            int quantity = sales.Sum(sale => sale.Quantity);
            decimal amount = sales.Sum(sale => sale.Amount);
            decimal profit = sales.Sum(sale => sale.Profit);
            string buyer = sales.Count == 1 ? sales[0].TraderName : string.Empty;
            string sentence = buyer.Length == 0 ? $"{quantity} {productName} satıldı." : $"{buyer} senden {quantity} {productName} aldı.";
            return profit < 0m
                ? new SessionNotice(SessionNoticeKind.SoldWithLoss, $"{sentence} Zarar: {YawaFormat.Money(-profit)}.", sales[0].ProductId, amount, profit, buyer)
                : new SessionNotice(SessionNoticeKind.SoldWithProfit, $"{sentence} Kâr: {YawaFormat.Money(profit)}.", sales[0].ProductId, amount, profit, buyer);
        }

        private static string GetPersonName(EventRow item) => item.TraderName.Length == 0 ? "Bir tüccar" : item.TraderName;

        // Marka ürünü satıştan kalktıysa görüntüde bulunmaz.
        private static string GetProductName(GameSnapshot snapshot, string productId) => snapshot.FindProduct(productId)?.Name ?? "ürün";
    }
}
