using System.Collections.Generic;
using System.Linq;
using Yawa.Economy;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Session
{
    /// <summary>Teklif, yorum ve takip olaylarını oyuncuya söylenecek cümleye çevirir.</summary>
    internal static class SocialNoticeFactory
    {
        public static IEnumerable<SocialNotice> Create(EconomyEngine engine, IReadOnlyList<EconomyEvent> events)
        {
            foreach (EconomyEvent item in events)
            {
                SocialNotice? notice = item.TraderId == SinglePlayerWorld.PLAYER_ID ? DescribeMine(engine, item) : DescribeBargain(engine, item);
                if (notice != null)
                {
                    yield return notice;
                }
            }
        }

        private static SocialNotice? DescribeMine(EconomyEngine engine, EconomyEvent item)
        {
            string productId = item.ProductId ?? string.Empty;
            string goods = $"{item.Quantity} {engine.FindProduct(productId)?.Name ?? "ürün"}";
            string person = engine.FindTrader(item.CounterpartyId ?? string.Empty)?.Name ?? string.Empty;
            string price = YawaFormat.Money(item.Amount);
            return item.Type switch
            {
                EconomyEventType.OfferReceived => new SocialNotice(
                    SocialNoticeKind.OfferReceived, $"{person}, {goods} için {price} teklif etti.", productId, person, item.Amount),
                EconomyEventType.OfferAccepted => new SocialNotice(
                    SocialNoticeKind.OfferAccepted, $"{person} teklifini kabul etti! {goods} depona girdi.", productId, person, item.Amount),
                EconomyEventType.OfferRejected => new SocialNotice(
                    SocialNoticeKind.OfferRejected, $"{person} teklifini az buldu. Son fiyatını yorumdan sorabilirsin.", productId, person, item.Amount),
                EconomyEventType.OfferClosed => new SocialNotice(
                    SocialNoticeKind.OfferClosed, $"{goods} teklifin düştü.", productId, person, item.Amount),
                EconomyEventType.CommentReceived => DescribeComment(engine, item, productId, person),
                _ => null,
            };
        }

        /// <summary>Yorum aynı saatte ilanla birlikte kalkmış olabilir; o zaman haber verilmez.</summary>
        private static SocialNotice? DescribeComment(EconomyEngine engine, EconomyEvent item, string productId, string person)
        {
            Comment? comment = engine.State.Comments.Find(candidate => candidate.Id == item.SubjectId);
            return comment == null
                ? null
                : new SocialNotice(SocialNoticeKind.CommentReceived, $"{person}: {comment.Text}", productId, person);
        }

        private static SocialNotice? DescribeBargain(EconomyEngine engine, EconomyEvent item)
        {
            if (item.Type != EconomyEventType.ListingCreated
                || item.TraderId == null
                || !engine.IsFollowing(SinglePlayerWorld.PLAYER_ID, item.TraderId))
            {
                return null;
            }

            ProductState product = engine.FindProduct(item.ProductId!)!;
            Listing? listing = engine.State.Listings.LastOrDefault(
                candidate => candidate.SellerId == item.TraderId && candidate.ProductId == item.ProductId);
            if (listing == null || listing.UnitPrice >= product.CurrentPrice)
            {
                return null;
            }

            string person = engine.FindTrader(item.TraderId)!.Name;
            return new SocialNotice(
                SocialNoticeKind.BargainListed,
                $"{person} piyasanın altında {product.Name} satıyor: {YawaFormat.Money(listing.UnitPrice)}.",
                product.Id,
                person,
                listing.UnitPrice);
        }
    }
}
