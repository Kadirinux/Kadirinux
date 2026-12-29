using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Yawa.Core.UI
{
    // Gerçekleri Unity 2022'de gelen Painter2D'yi kullanır; ekranlar derlensin diye yalnızca imzaları verilir.
    public sealed class ProductIcon : VisualElement
    {
        public ProductIcon(string productId) => name = productId;
    }

    public sealed class PriceChart : VisualElement
    {
        public PriceChart(IReadOnlyList<decimal> prices) => name = prices.Count.ToString();
    }
}
