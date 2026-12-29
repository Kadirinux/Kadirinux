using System;
using UnityEngine.UIElements;
using Yawa.Core.Events;
using Yawa.Core.UI;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Features.Shop
{
    /// <summary>Ana ekran: toplam varlık, günün haberi ve oyuncunun şimdi yapacağı tek iş.</summary>
    public sealed class ShopScreen : GameScreen
    {
        private readonly IScreenHost host;
        private readonly Action openSettings;

        // Ekran her yenilemede baştan kurulur; sayaç saklanır ki eski tutardan yenisine akabilsin.
        private readonly CountingLabel totalAssets;

        public ShopScreen(IScreenHost host, Action openSettings)
            : base(ScreenIds.Shop)
        {
            this.host = host;
            this.openSettings = openSettings;
            totalAssets = new CountingLabel(YawaFormat.Money, host.Session.Current.TotalAssets).WithClass("amount");
        }

        public override void Refresh(GameSnapshot snapshot)
        {
            Content.Clear();
            totalAssets.SetValue(snapshot.TotalAssets);
            Content.Add(Ui.Row(
                Ui.Column(Ui.Title($"Merhaba, {snapshot.PlayerName}")),
                new LipButton("Ayarlar", LipTone.Neutral, openSettings).WithClass("lip-button--compact")));

            Content.Add(Ui.Card(
                Ui.Text("Toplam varlığın", "muted"),
                totalAssets,
                Ui.Text("Kesen, depon ve tezgâhındaki mallar", "muted")).WithClass("shop-sign"));

            Content.Add(Ui.SectionTitle("Şimdi ne yapmalı?"));
            Content.Add(CreateNextStep(snapshot));

            Content.Add(Ui.SectionTitle("Bugünün siparişleri"));
            foreach (OrderView order in snapshot.Orders)
            {
                Content.Add(CreateOrderCard(snapshot, order));
            }

            Content.Add(Ui.SectionTitle("Günün haberi"));
            VisualElement news = snapshot.News.Count > 0
                ? CreateNewsCard(snapshot, snapshot.News[0])
                : Ui.EmptyState("Pazar bugün sakin.");
            news.name = TutorialTargets.News;
            Content.Add(news);
        }

        private VisualElement CreateNextStep(GameSnapshot snapshot) => snapshot.Inventory.Count > 0
            ? Ui.Card(
                Ui.Text("Depondaki bir ürünü tezgâha koy.", "strong", "wrap"),
                new LipButton("Depoya git", LipTone.Green, () => host.ShowScreen(ScreenIds.Storage)))
            : Ui.Card(
                Ui.Text("Depon boş. Pazardan ucuz bir ürün kap.", "strong", "wrap"),
                new LipButton("Pazara git", LipTone.Green, () => host.ShowScreen(ScreenIds.Market)));

        private VisualElement CreateOrderCard(GameSnapshot snapshot, OrderView order)
        {
            ProductView? product = snapshot.FindProduct(order.ProductId);
            int owned = snapshot.GetQuantity(order.ProductId);
            VisualElement action;
            if (order.IsCompleted)
            {
                action = Ui.Badge("Teslim", "gold");
            }
            else
            {
                var button = new LipButton("Teslim et", LipTone.Green, () => host.RunAction(
                    () => host.Session.CompleteOrderAsync(order.Id),
                    new GameEventData(GameEventKind.OrderCompleted, order.ProductId)));
                button.SetEnabled(owned >= order.Quantity);
                action = button.WithClass("lip-button--compact");
            }

            return Ui.Card(Ui.Row(
                new ProductIcon(product?.IconKey ?? string.Empty),
                Ui.Column(
                    Ui.Text($"{order.Quantity} {product?.Name}", "strong"),
                    Ui.Text($"Ödül {YawaFormat.Money(order.Reward)}. Deponda {owned} var.", "muted")),
                action));
        }

        private static VisualElement CreateNewsCard(GameSnapshot snapshot, NewsView news)
        {
            ProductView? product = snapshot.FindProduct(news.ProductId);
            string effect = news.Trend switch
            {
                PriceTrend.Rising => $"{product?.Name} fiyatı artabilir",
                PriceTrend.Falling => $"{product?.Name} fiyatı düşebilir",
                _ => "Fiyatları etkilemez",
            };
            VisualElement text = Ui.Column(Ui.Text(news.Headline, "strong", "wrap"), Ui.Text(effect, "muted"));
            return product == null ? Ui.Card(text) : Ui.Card(Ui.Row(new ProductIcon(product.IconKey), text));
        }
    }
}
