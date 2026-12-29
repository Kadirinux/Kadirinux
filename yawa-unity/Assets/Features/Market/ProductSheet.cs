using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;
using Yawa.Core.Events;
using Yawa.Core.UI;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Features.Market
{
    /// <summary>Ürün ayrıntısı: gerçek fiyat geçmişi ve satın alınabilir ilanlar.</summary>
    public sealed class ProductSheet : VisualElement
    {
        private readonly IScreenHost host;
        private readonly string productId;

        public ProductSheet(IScreenHost host, string productId)
        {
            this.host = host;
            this.productId = productId;

            // Pencere kapanınca oturuma bağlı kalıp bellekte tutulmasın.
            RegisterCallback<AttachToPanelEvent>(_ => host.Session.Changed += Rebuild);
            RegisterCallback<DetachFromPanelEvent>(_ => host.Session.Changed -= Rebuild);
            Rebuild();
        }

        private void Rebuild()
        {
            Clear();
            GameSnapshot snapshot = host.Session.Current;
            ProductView? product = snapshot.FindProduct(productId);
            if (product == null)
            {
                Add(Ui.EmptyState("Bu ürün artık pazarda yok."));
                return;
            }

            Add(Ui.Row(
                new ProductIcon(product.Id).WithClass("product-icon--large"),
                Ui.Column(
                    Ui.Title(product.Name),
                    Ui.Text(YawaFormat.Money(product.CurrentPrice), "strong"),
                    Ui.Change(product.ChangeRatio))));
            Add(new PriceChart(product.PriceHistory));
            Add(Ui.Text($"Deponda {snapshot.GetQuantity(product.Id)} tane var.", "muted"));
            Add(Ui.SectionTitle("Tezgâhtaki ilanlar"));

            List<ListingView> listings = snapshot.Listings
                .Where(listing => listing.ProductId == product.Id)
                .OrderBy(listing => listing.Price)
                .ToList();
            if (listings.Count == 0)
            {
                Add(Ui.EmptyState("Şu an satan yok."));
            }

            foreach (ListingView listing in listings)
            {
                Add(CreateListingCard(listing));
            }
        }

        private VisualElement CreateListingCard(ListingView listing)
        {
            VisualElement action = listing.IsMine
                ? Ui.Badge("Senin", "gold")
                : new LipButton("Satın al", LipTone.Green, CreateBuyAction(listing)).WithClass("lip-button--compact");
            return Ui.Card(Ui.Row(
                Ui.Column(Ui.Text(YawaFormat.Money(listing.Price), "strong"), Ui.Text(listing.SellerName, "muted")),
                action));
        }

        private Action CreateBuyAction(ListingView listing) => () => host.RunAction(
            () => host.Session.BuyAsync(listing.Id),
            new GameEventData(GameEventKind.ItemPurchased, listing.ProductId));
    }
}
