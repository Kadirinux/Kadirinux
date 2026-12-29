using UnityEngine.UIElements;
using Yawa.Core.Events;
using Yawa.Core.UI;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Features.Storage
{
    /// <summary>Oyuncu ilanı açmadan önce ücreti, kârı ve satılma ihtimalini görür.</summary>
    public sealed class SellSheet : VisualElement
    {
        private const int MaxPriceLength = 14;

        // Tam piyasa fiyatı ilan ücreti yüzünden zarar yazar; biraz üstü hem kâr bırakır hem çabuk satılır.
        private const decimal SuggestedMarkup = 1.05m;

        private readonly IScreenHost host;
        private readonly string productId;
        private readonly QuantityStepper stepper = new QuantityStepper();
        private readonly TextField priceField;
        private readonly Label profitHint = Ui.Text(string.Empty, "strong", "wrap");
        private readonly Label outlookHint = Ui.Text(string.Empty, "muted");

        public SellSheet(IScreenHost host, InventoryView item, ProductView product)
        {
            this.host = host;
            productId = product.Id;
            stepper.SetMaximum(item.Quantity);
            stepper.ValueChanged += RefreshHints;
            priceField = Ui.Input("Tane fiyatı (Yawa)", MaxPriceLength);
            priceField.keyboardType = UnityEngine.TouchScreenKeyboardType.DecimalPad;
            priceField.value = YawaFormat.Amount(product.CurrentPrice * SuggestedMarkup);
            priceField.RegisterValueChangedCallback(_ => RefreshHints());

            this.WithChildren(
                Ui.Row(new ProductIcon(product.IconKey), Ui.Column(Ui.Title($"{product.Name} sat"))),
                Ui.Text(
                    $"Piyasa {YawaFormat.Money(product.CurrentPrice)}, alışın {YawaFormat.Money(item.AverageCost)}",
                    "muted"),
                stepper,
                priceField,
                profitHint,
                outlookHint,
                new LipButton("Tezgâha koy", LipTone.Green, Submit) { name = TutorialTargets.ListButton });
            RefreshHints();
        }

        private void RefreshHints()
        {
            if (!YawaFormat.TryParsePrice(priceField.value, out decimal price))
            {
                profitHint.text = "Fiyatı 12,50 gibi yaz.";
                profitHint.EnableInClassList("change--down", false);
                outlookHint.text = string.Empty;
                return;
            }

            ListingQuote quote = host.Session.GetListingQuote(productId, stepper.Value, price);
            bool isLoss = quote.Profit < 0m;
            profitHint.text = isLoss
                ? $"Satılırsa {YawaFormat.Money(-quote.Profit)} zarar edersin."
                : $"Satılırsa {YawaFormat.Money(quote.Profit)} kazanırsın.";
            profitHint.EnableInClassList("change--down", isLoss);
            string outlook = quote.Outlook switch
            {
                SaleOutlook.Quick => "Bu fiyata çabuk satılır.",
                SaleOutlook.Slow => "Satılması zaman alabilir.",
                _ => "Müşteriler bu fiyatı pahalı bulur.",
            };
            outlookHint.text = $"{outlook} İlan ücreti {YawaFormat.Money(quote.Fee)}.";
        }

        private void Submit()
        {
            if (!YawaFormat.TryParsePrice(priceField.value, out decimal price))
            {
                host.ShowMessage("Geçerli bir fiyat yaz, örneğin 12,50.", true);
                return;
            }

            host.RunAction(
                () => host.Session.CreateListingAsync(productId, stepper.Value, price),
                new GameEventData(GameEventKind.ListingCreated, productId),
                host.CloseSheet);
        }
    }
}
