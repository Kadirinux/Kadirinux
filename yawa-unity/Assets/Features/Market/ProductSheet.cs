using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;
using Yawa.Core.Events;
using Yawa.Core.UI;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Features.Market
{
    /// <summary>Ürün ayrıntısı: gerçek fiyat geçmişi, kaynağından alım ve tezgâhtaki ilanlar.</summary>
    public sealed class ProductSheet : VisualElement
    {
        private readonly IScreenHost host;
        private readonly string productId;

        // Pencere her oyun saatinde yenilenir; seçilen adet kaybolmasın diye seçici yeniden kurulmaz.
        private readonly QuantityStepper stepper = new QuantityStepper();
        private LipButton? restockButton;

        public ProductSheet(IScreenHost host, string productId)
        {
            this.host = host;
            this.productId = productId;
            stepper.ValueChanged += RefreshRestockCaption;

            // Pencere kapanınca oturuma bağlı kalıp bellekte tutulmasın.
            RegisterCallback<AttachToPanelEvent>(_ => host.Refreshed += Rebuild);
            RegisterCallback<DetachFromPanelEvent>(_ => host.Refreshed -= Rebuild);
            Rebuild();
        }

        private void Rebuild()
        {
            Clear();
            restockButton = null;
            GameSnapshot snapshot = host.Session.Current;
            ProductView? product = snapshot.FindProduct(productId);
            if (product == null)
            {
                Add(Ui.EmptyState("Bu ürün artık pazarda yok."));
                return;
            }

            Add(Ui.Row(
                new ProductIcon(product.IconKey).WithClass("product-icon--large"),
                Ui.Column(
                    Ui.Title(product.Name),
                    Ui.Text(YawaFormat.Money(product.CurrentPrice), "strong"),
                    Ui.Change(product.ChangeRatio))));
            Add(new PriceChart(product.PriceHistory));
            Add(Ui.Text($"Deponda {snapshot.GetQuantity(product.Id)} tane var.", "muted"));
            if (product.Supply != null)
            {
                AddSupplySection(product, product.Supply);
            }

            Add(Ui.SectionTitle("Tezgâhtaki ilanlar"));
            List<ListingView> listings = snapshot.Listings
                .Where(listing => listing.ProductId == product.Id)
                .OrderBy(listing => listing.UnitPrice)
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

        private void AddSupplySection(ProductView product, SupplyOffer supply)
        {
            string title = product.Kind switch
            {
                ProductKind.Brand => "Atölyende üret",
                ProductKind.Collection => "Vitrinden al",
                _ => "Toptancıdan al",
            };
            Add(Ui.SectionTitle(title));
            // Vitrinde günlük sınır yok, mallar teker teker alınır.
            string limit = product.Kind == ProductKind.Collection
                ? "Teker teker satılır."
                : $"Bugün {supply.RemainingQuantity} tane alabilirsin.";
            Add(Ui.Text(
                supply.RemainingQuantity > 0
                    ? $"Tanesi {YawaFormat.Money(supply.UnitPrice)}. {limit}"
                    : "Bugünkü hakkın bitti. Yarın yine gel.",
                "muted"));

            stepper.SetMaximum(supply.RemainingQuantity);
            Add(stepper);
            restockButton = new LipButton(string.Empty, LipTone.Green, () => host.RunAction(
                () => host.Session.RestockAsync(productId, stepper.Value),
                new GameEventData(GameEventKind.ItemPurchased, productId),
                host.CloseSheet))
            {
                name = TutorialTargets.BuyButton,
            };
            restockButton.SetEnabled(supply.RemainingQuantity > 0);
            Add(restockButton);
            RefreshRestockCaption();
        }

        private void RefreshRestockCaption()
        {
            SupplyOffer? supply = host.Session.Current.FindProduct(productId)?.Supply;
            if (restockButton != null && supply != null)
            {
                restockButton.Caption = $"{stepper.Value} tane al: {YawaFormat.Money(stepper.Value * supply.UnitPrice)}";
            }
        }

        private VisualElement CreateListingCard(ListingView listing)
        {
            LipButton action = listing.IsMine
                ? new LipButton("Geri çek", LipTone.Neutral, () => host.RunAction(
                    () => host.Session.CancelListingAsync(listing.Id),
                    new GameEventData(GameEventKind.ListingCancelled, listing.ProductId)))
                : new LipButton("1 tane al", LipTone.Green, () => host.RunAction(
                    () => host.Session.BuyAsync(listing.Id, 1),
                    new GameEventData(GameEventKind.ItemPurchased, listing.ProductId)));
            VisualElement card = Ui.Card(Ui.Row(
                Ui.Column(
                    Ui.Text(YawaFormat.Money(listing.UnitPrice), "strong"),
                    Ui.Text($"{(listing.IsMine ? "Senin ilanın" : listing.SellerName)}, {listing.Quantity} tane", "muted")),
                action.WithClass("lip-button--compact")));
            return listing.IsMine ? card.WithClass("card--mine") : card;
        }
    }
}
