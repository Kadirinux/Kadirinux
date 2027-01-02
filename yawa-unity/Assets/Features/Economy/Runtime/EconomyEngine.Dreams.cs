#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Economy
{
    public sealed partial class EconomyEngine
    {
        public bool IsDreamCompleted(Trader trader, string dreamId) =>
            trader.Dreams.Exists(dream => dream.DreamId == dreamId && dream.IsCompleted);

        /// <summary>İlk sezondan beri kaçıncı gün; hiç geri gitmez.</summary>
        private int TotalDay => ((State.SeasonNumber - 1) * Config.SeasonDays) + Day;

        /// <summary>Sıradaki tamamlanmamış hayallerden ilk birkaçı ve günü gelen devam dilekleri açıktır.</summary>
        public bool IsDreamOpen(Trader trader, string dreamId)
        {
            DreamDefinition? chapter = Config.Chapters.FirstOrDefault(candidate => candidate.Id == dreamId);
            return chapter != null
                ? !IsDreamCompleted(trader, dreamId) && TotalDay >= GetChapterDay(trader, chapter)
                : Config.Dreams
                    .Where(dream => !IsDreamCompleted(trader, dream.Id))
                    .Take(Config.OpenDreamCount)
                    .Any(dream => dream.Id == dreamId);
        }

        /// <summary>Dileğin açılacağı gün: son şartın bittiği günün ertesi. Şart eksikse hiç açılmaz.</summary>
        private static int GetChapterDay(Trader trader, DreamDefinition chapter)
        {
            int day = 0;
            foreach (string id in chapter.AfterIds)
            {
                DreamProgress? progress = trader.Dreams.Find(dream => dream.DreamId == id && dream.IsCompleted);
                if (progress == null)
                {
                    return int.MaxValue;
                }

                day = Math.Max(day, progress.CompletedOnDay == 0 ? 0 : progress.CompletedOnDay + 1);
            }

            return day;
        }

        /// <summary>Bugün açılan dilekleri haber verir; yalnızca gün başında çağrılır.</summary>
        private void AnnounceChapters(Trader trader)
        {
            foreach (DreamDefinition chapter in Config.Chapters)
            {
                if (!IsDreamCompleted(trader, chapter.Id) && GetChapterDay(trader, chapter) == TotalDay)
                {
                    Emit(EconomyEventType.ChapterOpened, trader.Id, subjectId: chapter.Id);
                }
            }
        }

        /// <summary>Bütün mallar bugünkü fiyatla verilirse kazanılacak sevgi puanı.</summary>
        public decimal GetDreamPoints(DreamDefinition dream) => Money.Round(
            dream.Needs.Sum(need => need.Quantity * GetProduct(need.ProductId).CurrentPrice) * Config.DonationPointWeight / Config.YawaPerPoint);

        public int GetDreamGiven(Trader trader, string dreamId, string productId)
        {
            DreamProgress? progress = trader.Dreams.Find(dream => dream.DreamId == dreamId);
            return progress != null && progress.Given.TryGetValue(productId, out int given) ? given : 0;
        }

        /// <summary>Depodaki malı, açılmış bir yerin devam dileğine verir. Karşılığında para gelmez; mal pazardan çıkar.</summary>
        public CommandResult ContributeToDream(string traderId, string dreamId, string productId, int quantity)
        {
            Trader? trader = FindTrader(traderId);
            if (trader == null)
            {
                return CommandResult.Failure(EconomyError.TraderNotFound);
            }

            DreamDefinition? dream = Config.Chapters.FirstOrDefault(candidate => candidate.Id == dreamId);
            if (dream == null || !IsDreamOpen(trader, dreamId))
            {
                return CommandResult.Failure(EconomyError.DreamNotOpen);
            }

            int missing = dream.Needs.Where(need => need.ProductId == productId).Sum(need => need.Quantity) - GetDreamGiven(trader, dreamId, productId);
            if (missing <= 0)
            {
                return CommandResult.Failure(EconomyError.DreamDoesNotNeed);
            }

            if (quantity <= 0 || quantity > missing)
            {
                return CommandResult.Failure(EconomyError.InvalidQuantity);
            }

            if (GetStock(trader, productId) < quantity)
            {
                return CommandResult.Failure(EconomyError.NotEnoughStock);
            }

            RemoveStock(trader, productId, quantity);
            trader.DonatedThisSeason += quantity * GetProduct(productId).CurrentPrice;
            trader.GoodsGivenThisSeason += quantity;
            DreamProgress progress = FindOrAddDream(trader, dreamId);
            progress.Given[productId] = GetDreamGiven(trader, dreamId, productId) + quantity;
            CompleteIfFilled(trader, dream);
            return CommandResult.Success();
        }

        public decimal GetDeedDone(Trader trader, string dreamId, Deed deed)
        {
            DreamProgress? progress = trader.Dreams.Find(dream => dream.DreamId == dreamId);
            return progress != null && progress.Done.TryGetValue(deed.Key, out decimal done) ? Math.Min(done, deed.Target) : 0m;
        }

        private void RecordSale(Trader trader, string productId, int quantity, decimal profit)
        {
            RecordDeed(trader, DeedKind.SellGoods, productId, quantity);
            if (profit > 0m)
            {
                RecordDeed(trader, DeedKind.EarnProfit, productId, profit);
            }
        }

        /// <summary>
        /// Yapılan işi açık hayallere yazar. Kapalı hayallere yazılmaz: sırası gelen yer, oyuncu istemeden
        /// açılıvermesin.
        /// </summary>
        private void RecordDeed(Trader trader, DeedKind kind, string productId, decimal amount)
        {
            if (!trader.HasTown)
            {
                return;
            }

            foreach (DreamDefinition dream in Config.Dreams.Where(dream => IsDreamOpen(trader, dream.Id)).ToList())
            {
                foreach (Deed deed in dream.Deeds.Where(deed => deed.Kind == kind && (deed.ProductId.Length == 0 || deed.ProductId == productId)))
                {
                    FindOrAddDream(trader, dream.Id).Done[deed.Key] = Math.Min(deed.Target, GetDeedDone(trader, dream.Id, deed) + amount);
                }

                CompleteIfFilled(trader, dream);
            }
        }

        /// <summary>
        /// Yerler eskiden mal bağışıyla açılıyordu. Yarım kalmış bağışlar depoya geri döner; sığmasa da verilir,
        /// oyuncunun malı kaybolmaz.
        /// </summary>
        /// <returns>Geri verilen adet.</returns>
        public int ReturnOldDonations(string traderId)
        {
            Trader? trader = FindTrader(traderId);
            int returned = 0;
            if (trader == null)
            {
                return returned;
            }

            foreach (DreamProgress progress in trader.Dreams.Where(progress => !progress.IsCompleted && Config.Dreams.Any(dream => dream.Id == progress.DreamId)))
            {
                foreach (KeyValuePair<string, int> given in progress.Given.Where(given => given.Value > 0 && FindProduct(given.Key) != null))
                {
                    AddStock(trader, given.Key, given.Value, GetProduct(given.Key).CurrentPrice);
                    returned += given.Value;
                }

                progress.Given.Clear();
            }

            return returned;
        }

        private void CompleteIfFilled(Trader trader, DreamDefinition dream)
        {
            if (!dream.Needs.All(need => GetDreamGiven(trader, dream.Id, need.ProductId) >= need.Quantity)
                || !dream.Deeds.All(deed => GetDeedDone(trader, dream.Id, deed) >= deed.Target))
            {
                return;
            }

            DreamProgress progress = FindOrAddDream(trader, dream.Id);
            progress.IsCompleted = true;
            progress.CompletedOnDay = TotalDay;
            trader.DreamsThisSeason.Add(dream.Id);
            Emit(dream.PlaceDreamId == null ? EconomyEventType.DreamCompleted : EconomyEventType.ChapterCompleted, trader.Id, subjectId: dream.Id);
        }

        private static DreamProgress FindOrAddDream(Trader trader, string dreamId)
        {
            DreamProgress? progress = trader.Dreams.Find(dream => dream.DreamId == dreamId);
            if (progress == null)
            {
                progress = new DreamProgress { DreamId = dreamId };
                trader.Dreams.Add(progress);
            }

            return progress;
        }
    }
}
