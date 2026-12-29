using UnityEngine.UIElements;
using Yawa.Core.Events;
using Yawa.Core.UI;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Features.Storage
{
    public sealed class SellSheet : VisualElement
    {
        private const int MaxPriceLength = 14;

        private readonly IScreenHost host;
        private readonly InventoryView item;
        private readonly TextField priceField;
        private readonly Label hint;

        public SellSheet(IScreenHost host, InventoryView item, ProductView product)
        {
            this.host = host;
            this.item = item;
            priceField = Ui.Input("Satış fiyatı (Yawa)", MaxPriceLength);
            priceField.keyboardType = UnityEngine.TouchScreenKeyboardType.DecimalPad;
            priceField.value = YawaFormat.Amount(product.CurrentPrice);
            priceField.RegisterValueChangedCallback(_ => RefreshHint());
            hint = Ui.Text(string.Empty, "muted");

            Add(Ui.Row(new ProductIcon(product.Id), Ui.Column(Ui.Title($"{product.Name} sat"))));
            Add(Ui.Text($"Piyasa fiyatı {YawaFormat.Money(product.CurrentPrice)}", "muted"));
            Add(priceField);
            Add(hint);
            Add(new LipButton(
                $"Tezgâha koy ({YawaFormat.Money(host.Session.Current.ListingFee)})",
                LipTone.Green,
                Submit));
            RefreshHint();
        }

        private void RefreshHint()
        {
            bool isLoss = false;
            if (!YawaFormat.TryParsePrice(priceField.value, out decimal price))
            {
                hint.text = "Fiyatı 12,50 gibi yaz.";
            }
            else
            {
                decimal profit = price - item.AverageCost - host.Session.Current.ListingFee;
                isLoss = profit < 0m;
                hint.text = isLoss
                    ? $"Bu fiyata {YawaFormat.Money(-profit)} zarar edersin."
                    : $"Satılırsa {YawaFormat.Money(profit)} kazanırsın.";
            }

            hint.EnableInClassList("change--down", isLoss);
        }

        private void Submit()
        {
            if (!YawaFormat.TryParsePrice(priceField.value, out decimal price))
            {
                host.ShowMessage("Geçerli bir fiyat yaz, örneğin 12,50.", true);
                return;
            }

            host.RunAction(
                () => host.Session.CreateListingAsync(item.ProductId, price),
                new GameEventData(GameEventKind.ListingCreated, item.ProductId),
                host.CloseSheet);
        }
    }
}
