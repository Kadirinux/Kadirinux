using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;
using Yawa.Core.UI;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Features.Market
{
    public sealed class MarketScreen : GameScreen
    {
        private const int MaxSearchLength = 30;

        private readonly IScreenHost host;
        private readonly TextField searchField;
        private readonly VisualElement productList = new VisualElement();

        /// <summary>Oyuncunun son gördüğü fiyatlar; değişen fiyat eskisinden akarak gelir.</summary>
        private readonly Dictionary<string, decimal> seenPrices = new Dictionary<string, decimal>();

        public MarketScreen(IScreenHost host)
            : base(ScreenIds.Market)
        {
            this.host = host;
            searchField = Ui.Input("Ürün ara", MaxSearchLength);
            searchField.RegisterValueChangedCallback(_ => RefreshProducts(host.Session.Current));
            Content.WithChildren(Ui.Title("Pazar"), searchField, productList);
        }

        public override void Refresh(GameSnapshot snapshot) => RefreshProducts(snapshot);

        private void RefreshProducts(GameSnapshot snapshot)
        {
            productList.Clear();
            List<ProductView> matches = snapshot.Products
                .Where(product => TurkishText.ContainsIgnoreCase(product.Name, searchField.value ?? string.Empty))
                .ToList();
            if (matches.Count == 0)
            {
                productList.Add(Ui.EmptyState("Bu adla bir ürün yok."));
                return;
            }

            // Öğretici, oyuncunun parasının yettiği ilk toptan ürünü gösterir.
            ProductView? tutorialProduct = matches.FirstOrDefault(product =>
                product.Supply != null && product.Supply.RemainingQuantity > 0 && product.Supply.UnitPrice <= snapshot.Balance);
            foreach (ProductView product in matches)
            {
                VisualElement card = CreateProductCard(snapshot, product);
                if (product == tutorialProduct)
                {
                    card.name = TutorialTargets.ProductCard;
                }

                productList.Add(card);
            }
        }

        private PriceLabel CreatePrice(ProductView product)
        {
            decimal previous = seenPrices.TryGetValue(product.Id, out decimal seen) ? seen : product.CurrentPrice;
            seenPrices[product.Id] = product.CurrentPrice;
            return new PriceLabel(previous, product.CurrentPrice);
        }

        private VisualElement CreateProductCard(GameSnapshot snapshot, ProductView product)
        {
            int listingCount = snapshot.Listings.Count(listing => listing.ProductId == product.Id);
            VisualElement card = Ui.Card(Ui.Row(
                new ProductIcon(product.IconKey),
                Ui.Column(Ui.Text(product.Name, "strong"), Ui.Text($"{listingCount} ilan", "muted")),
                new VisualElement().WithChildren(
                    CreatePrice(product),
                    Ui.Change(product.ChangeRatio)))).WithClass("card--action");
            card.RegisterCallback<ClickEvent>(_ => host.OpenSheet(new ProductSheet(host, product.Id)));
            return card;
        }
    }
}
