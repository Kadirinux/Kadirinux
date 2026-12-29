using UnityEngine.UIElements;
using Yawa.Core.Events;
using Yawa.Core.UI;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Features.Storage
{
    public sealed class BrandSheet : VisualElement
    {
        private const int MaxPriceLength = 14;

        private readonly IScreenHost host;
        private readonly TextField brandField = Ui.Input("Marka adı", BrandRequest.MaxNameLength);
        private readonly TextField productField = Ui.Input("Ürün adı", BrandRequest.MaxNameLength);
        private readonly TextField priceField = Ui.Input("Taban fiyat (Yawa)", MaxPriceLength);
        private readonly Label errorLabel = Ui.Text(string.Empty, "form-error");

        public BrandSheet(IScreenHost host)
        {
            this.host = host;
            priceField.keyboardType = UnityEngine.TouchScreenKeyboardType.DecimalPad;
            this.WithChildren(
                Ui.Title("Markanı kur"),
                Ui.Text(
                    $"Taban fiyat {YawaFormat.Amount(host.Session.Current.BrandTerms.MinPrice)} ile {YawaFormat.Amount(host.Session.Current.BrandTerms.MaxPrice)} arasında olmalı. Marka sezonlar boyu senindir.",
                    "muted"),
                brandField,
                productField,
                priceField,
                errorLabel,
                new LipButton($"Mührü bas ({YawaFormat.Money(host.Session.Current.BrandTerms.Cost)})", LipTone.Purple, Submit));
        }

        private void Submit()
        {
            // Okunamayan fiyat 0 kalır ve BrandRequest tarafından reddedilir.
            YawaFormat.TryParsePrice(priceField.value, out decimal basePrice);
            if (!BrandRequest.TryCreate(brandField.value, productField.value, basePrice, out BrandRequest? request, out string error)
                || request == null)
            {
                errorLabel.text = error;
                return;
            }

            errorLabel.text = string.Empty;
            host.RunAction(
                () => host.Session.CreateBrandAsync(request),
                new GameEventData(GameEventKind.BrandCreated, request.BrandName),
                host.CloseSheet);
        }
    }
}
