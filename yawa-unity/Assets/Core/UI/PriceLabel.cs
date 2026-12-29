using UnityEngine.UIElements;
using Yawa.Shared.Text;

namespace Yawa.Core.UI
{
    /// <summary>Son görülen fiyattan yenisine akan ve değişim yönünde kısa süre renklenen fiyat.</summary>
    public sealed class PriceLabel : VisualElement
    {
        private const string RisingClass = "price--rising";
        private const string FallingClass = "price--falling";
        private const long FlashStartMs = 60;

        public PriceLabel(decimal previousPrice, decimal price)
        {
            AddToClassList("price");
            var label = new CountingLabel(YawaFormat.Money, previousPrice);
            Add(label.WithClass("strong"));
            if (previousPrice == price)
            {
                return;
            }

            // Renk hemen verilip sonraki karelerde kaldırılır; sönmeyi USS geçişi yapar.
            string flashClass = price > previousPrice ? RisingClass : FallingClass;
            AddToClassList(flashClass);
            label.SetValue(price);
            schedule.Execute(() => RemoveFromClassList(flashClass)).StartingIn(FlashStartMs);
        }
    }
}
