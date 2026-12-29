using System.Linq;
using UnityEngine.UIElements;
using Yawa.Core.Events;
using Yawa.Core.UI;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Features.Season
{
    /// <summary>Sezon yolu, koleksiyon vitrini ve sıralama.</summary>
    public sealed class SeasonScreen : GameScreen
    {
        private const int LeaderboardSize = 10;

        private readonly IScreenHost host;
        private readonly Label dayLabel = Ui.Text(string.Empty, "muted");
        private readonly Label countdown = Ui.Text(string.Empty, "amount");
        private readonly ProgressPill progress = new ProgressPill();
        private readonly VisualElement showcase = new VisualElement();
        private readonly VisualElement leaderboard = new VisualElement();

        public SeasonScreen(IScreenHost host)
            : base(ScreenIds.Season)
        {
            this.host = host;
            Content.WithChildren(
                Ui.Title("Sezon"),
                Ui.Card(dayLabel, countdown, progress),
                Ui.SectionTitle("Koleksiyon vitrini"),
                showcase,
                Ui.SectionTitle("En zengin tüccarlar"),
                leaderboard);
        }

        public override void Refresh(GameSnapshot snapshot)
        {
            SeasonView season = snapshot.Season;
            dayLabel.text = $"{season.Number}. sezon, {season.Day}. gün / {season.DayCount}. Kalan süre:";
            countdown.text = YawaFormat.Countdown(season.Remaining);
            progress.SetProgress(season.Progress);

            showcase.Clear();
            foreach (ProductView product in snapshot.Products.Where(item => item.Kind == ProductKind.Collection))
            {
                showcase.Add(Ui.Card(Ui.Row(
                    new ProductIcon(product.IconKey),
                    Ui.Column(Ui.Text(product.Name, "strong"), Ui.Text(YawaFormat.Money(product.CurrentPrice), "muted")),
                    product.Supply != null ? CreateBuyButton(product) : Ui.Badge("Son günlerde", "neutral"))));
            }

            leaderboard.Clear();
            int place = 1;
            foreach (TraderView trader in snapshot.Traders.Take(LeaderboardSize))
            {
                leaderboard.Add(CreateTraderCard(trader, place++));
            }
        }

        private VisualElement CreateBuyButton(ProductView product) =>
            new LipButton("Al", LipTone.Purple, () => host.RunAction(
                () => host.Session.RestockAsync(product.Id, 1),
                new GameEventData(GameEventKind.ItemPurchased, product.Id))).WithClass("lip-button--compact");

        private VisualElement CreateTraderCard(TraderView trader, int place)
        {
            VisualElement row = Ui.Row(Ui.Column(
                Ui.Text($"{place}. {trader.Name}", "strong"),
                Ui.Text(trader.IsFollower ? $"{YawaFormat.Money(trader.TotalAssets)}, seni takip ediyor" : YawaFormat.Money(trader.TotalAssets), "muted")));
            if (trader.IsMe)
            {
                row.Add(Ui.Badge("Sen", "gold"));
                return Ui.Card(row).WithClass("card--mine");
            }

            GameEventKind eventKind = trader.IsFollowed ? GameEventKind.PlayerUnfollowed : GameEventKind.PlayerFollowed;
            row.Add(new LipButton(
                trader.IsFollowed ? "Takipte" : "Takip et",
                trader.IsFollowed ? LipTone.Neutral : LipTone.Gold,
                () => host.RunAction(
                    () => host.Session.ToggleFollowAsync(trader.Id),
                    new GameEventData(eventKind, trader.Id))).WithClass("lip-button--compact"));
            return Ui.Card(row);
        }
    }
}
