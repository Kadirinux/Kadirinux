using UnityEngine.UIElements;
using Yawa.Core.UI;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Features.Shop
{
    /// <summary>Ana ekran: bakiye, günün haberi ve oyuncunun şimdi yapacağı tek iş.</summary>
    public sealed class ShopScreen : GameScreen
    {
        private readonly IScreenHost host;
        private readonly System.Action openSettings;

        public ShopScreen(IScreenHost host, System.Action openSettings)
            : base(ScreenIds.Shop)
        {
            this.host = host;
            this.openSettings = openSettings;
        }

        public override void Refresh(GameSnapshot snapshot)
        {
            Content.Clear();
            Content.Add(Ui.Row(
                Ui.Column(Ui.Title($"Merhaba, {snapshot.PlayerName}")),
                new LipButton("Ayarlar", LipTone.Neutral, openSettings).WithClass("lip-button--compact")));

            Content.Add(Ui.Card(
                Ui.Text("Kesendeki para", "muted"),
                Ui.Text(YawaFormat.Money(snapshot.Balance), "amount"),
                Ui.Text($"Depoyla birlikte {YawaFormat.Money(snapshot.TotalAssets)}", "muted")).WithClass("shop-sign"));

            Content.Add(Ui.SectionTitle("Şimdi ne yapmalı?"));
            Content.Add(CreateNextStep(snapshot));

            Content.Add(Ui.SectionTitle("Günün haberi"));
            Content.Add(snapshot.News.Count > 0
                ? CreateNewsCard(snapshot, snapshot.News[0])
                : Ui.EmptyState("Pazar bugün sakin."));
        }

        private VisualElement CreateNextStep(GameSnapshot snapshot) => snapshot.Inventory.Count > 0
            ? Ui.Card(
                Ui.Text("Depondaki bir ürünü tezgâha koy.", "strong", "wrap"),
                new LipButton("Depoya git", LipTone.Green, () => host.ShowScreen(ScreenIds.Storage)))
            : Ui.Card(
                Ui.Text("Depon boş. Pazardan ucuz bir ürün kap.", "strong", "wrap"),
                new LipButton("Pazara git", LipTone.Green, () => host.ShowScreen(ScreenIds.Market)));

        private static VisualElement CreateNewsCard(GameSnapshot snapshot, NewsView news)
        {
            string productName = snapshot.FindProduct(news.ProductId)?.Name ?? "Piyasa";
            string effect = news.IsPriceRising ? "fiyatı artabilir" : "fiyatı düşebilir";
            return Ui.Card(Ui.Row(
                new ProductIcon(news.ProductId),
                Ui.Column(Ui.Text(news.Headline, "strong", "wrap"), Ui.Text($"{productName} {effect}", "muted"))));
        }
    }
}
