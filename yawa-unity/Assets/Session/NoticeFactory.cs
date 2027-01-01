using System.Collections.Generic;
using System.Linq;
using Yawa.Economy;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Session
{
    /// <summary>Ekonomi olaylarından yalnızca oyuncuyu ilgilendirenleri seçip cümleye çevirir.</summary>
    internal static class NoticeFactory
    {
        public static IEnumerable<SessionNotice> Create(SinglePlayerWorld world, IReadOnlyList<EconomyEvent> events)
        {
            List<EconomyEvent> mine = events.Where(item => item.TraderId == SinglePlayerWorld.PLAYER_ID).ToList();

            // Müşteriler teker teker alır; aynı saatte satılan üç elma tek haber olur.
            foreach (IGrouping<string, EconomyEvent> sales in mine
                .Where(item => item.Type == EconomyEventType.ListingSold && item.ProductId != null)
                .GroupBy(item => item.ProductId!))
            {
                yield return DescribeSale(world, sales.Key, sales.Sum(item => item.Quantity), sales.Sum(item => item.Amount), sales.Sum(item => item.Profit));
            }

            decimal royalty = mine.Where(item => item.Type == EconomyEventType.RoyaltyReceived).Sum(item => item.Amount);
            if (royalty > 0m)
            {
                yield return new SessionNotice(SessionNoticeKind.RoyaltyReceived, $"Markandan {YawaFormat.Money(royalty)} telif geldi.", amount: royalty);
            }

            List<EconomyEvent> gifts = mine.Where(item => item.Type == EconomyEventType.MorningGoodsReceived).ToList();

            // Bina yeni açıldıysa hediyeyi kutlama ekranı anlatır.
            if (gifts.Count > 0 && !mine.Exists(item => item.Type == EconomyEventType.DreamCompleted))
            {
                yield return new SessionNotice(SessionNoticeKind.GiftReceived, $"Kasabadan sabah hediyesi: {DescribeGoods(world, gifts)}.", gifts[0].ProductId ?? string.Empty);
            }

            foreach (EconomyEvent item in events)
            {
                bool isMine = item.TraderId == SinglePlayerWorld.PLAYER_ID;
                if (item.Type == EconomyEventType.TaxPaid && isMine)
                {
                    yield return new SessionNotice(SessionNoticeKind.TaxPaid, $"Vergi memuru {YawaFormat.Money(item.Amount)} aldı.", amount: item.Amount);
                }
                else if (item.Type == EconomyEventType.AidReceived && isMine)
                {
                    yield return new SessionNotice(SessionNoticeKind.AidReceived, "Komşular sana elma ve ekmek getirdi.");
                }
                else if (item.Type == EconomyEventType.NewsPublished)
                {
                    string headline = world.Engine.State.News.Find(news => news.Id == item.SubjectId)?.Headline ?? "Pazarda yeni bir haber var.";
                    yield return new SessionNotice(SessionNoticeKind.NewsPublished, headline, item.ProductId ?? string.Empty);
                }
                else if (item.Type == EconomyEventType.RumorHeard)
                {
                    Rumor? rumor = world.Engine.State.Rumors.Find(candidate => candidate.Id == item.SubjectId);
                    if (rumor != null)
                    {
                        string source = rumor.SourceName.Length > 0 ? rumor.SourceName : "Çarşı dedikodusu";
                        string words = NewsCatalog.Find(rumor.ProductId, rumor.Kind).Rumor;
                        yield return new SessionNotice(SessionNoticeKind.RumorHeard, $"{source}: {words}", rumor.ProductId, personName: rumor.SourceName);
                    }
                }
                else if (item.Type == EconomyEventType.DreamCompleted && isMine)
                {
                    DreamDefinition dream = world.Engine.Config.Dreams.First(candidate => candidate.Id == item.SubjectId);
                    yield return new SessionNotice(SessionNoticeKind.DreamCompleted, $"{dream.PlaceName} açıldı! {dream.PersonName} sana minnettar.", personName: dream.PersonName);
                }
                else if (item.Type == EconomyEventType.ChapterOpened && isMine)
                {
                    DreamDefinition chapter = FindChapter(world, item.SubjectId);
                    yield return new SessionNotice(SessionNoticeKind.ChapterOpened, $"{chapter.PersonName} senden bir şey isteyecek, {chapter.PlaceName} önünde bekliyor.", personName: chapter.PersonName);
                }
                else if (item.Type == EconomyEventType.ChapterCompleted && isMine)
                {
                    DreamDefinition chapter = FindChapter(world, item.SubjectId);
                    yield return new SessionNotice(SessionNoticeKind.ChapterCompleted, $"{chapter.PersonName} çok sevindi!", personName: chapter.PersonName);
                }
                else if (item.Type == EconomyEventType.SeasonEnded)
                {
                    yield return DescribeSeasonEnd(world);
                }
            }
        }

        private static string DescribeGoods(SinglePlayerWorld world, IEnumerable<EconomyEvent> gifts) => string.Join(
            " ve ",
            gifts.Select(gift => $"{gift.Quantity} {TurkishText.ToLower(world.Engine.FindProduct(gift.ProductId!)?.Name ?? "mal")}"));

        private static DreamDefinition FindChapter(SinglePlayerWorld world, string? id) => world.Engine.Config.Chapters.First(chapter => chapter.Id == id);

        public static SessionNotice CreateFollower(string traderName) => new SessionNotice(
            SessionNoticeKind.FollowerGained,
            $"{traderName} seni takip etmeye başladı!",
            personName: traderName);

        private static SessionNotice DescribeSale(SinglePlayerWorld world, string productId, int quantity, decimal amount, decimal profit)
        {
            string productName = world.Engine.FindProduct(productId)?.Name ?? "ürün";
            return profit < 0m
                ? new SessionNotice(
                    SessionNoticeKind.SoldWithLoss,
                    $"{quantity} {productName} satıldı. Zarar: {YawaFormat.Money(-profit)}.",
                    productId,
                    amount,
                    profit)
                : new SessionNotice(
                    SessionNoticeKind.SoldWithProfit,
                    $"{quantity} {productName} satıldı. Kâr: {YawaFormat.Money(profit)}.",
                    productId,
                    amount,
                    profit);
        }

        private static SessionNotice DescribeSeasonEnd(SinglePlayerWorld world)
        {
            SeasonResult season = world.Engine.State.PastSeasons.Last();
            int rank = season.Standings.First(standing => standing.TraderId == SinglePlayerWorld.PLAYER_ID).Rank;
            return new SessionNotice(
                SessionNoticeKind.SeasonEnded,
                $"{season.SeasonNumber}. sezon bitti, kasabanın en sevilen {rank}. esnafı oldun! Yeni sezon başladı.");
        }
    }
}
