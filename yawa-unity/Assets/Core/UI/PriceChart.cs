using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Core.Theme;

namespace Yawa.Core.UI
{
    /// <summary>Gerçek fiyat geçmişini çizer; geçmişte tek değer varsa düz çizgi gösterir.</summary>
    public sealed class PriceChart : VisualElement
    {
        private const float LineWidth = 4f;
        private const float EndPointRadius = 6f;
        private const float Inset = 10f;

        private readonly float[] prices;

        public PriceChart(IReadOnlyList<decimal> priceHistory)
        {
            prices = priceHistory.Select(price => (float)price).ToArray();
            AddToClassList("price-chart");
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            if (prices.Length == 0 || contentRect.width <= Inset * 2f)
            {
                return;
            }

            bool isRising = prices[prices.Length - 1] >= prices[0];
            Color color = isRising ? YawaColors.GreenLip : YawaColors.RedLip;
            Painter2D painter = context.painter2D;
            painter.strokeColor = color;
            painter.lineWidth = LineWidth;
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
            painter.BeginPath();
            painter.MoveTo(GetPoint(0));
            for (int index = 1; index < prices.Length; index++)
            {
                painter.LineTo(GetPoint(index));
            }

            if (prices.Length == 1)
            {
                painter.LineTo(new Vector2(contentRect.width - Inset, GetPoint(0).y));
            }

            painter.Stroke();

            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(GetPoint(prices.Length - 1), EndPointRadius, 0f, 360f);
            painter.Fill();
        }

        private Vector2 GetPoint(int index)
        {
            float minPrice = prices.Min();
            float maxPrice = prices.Max();
            float horizontal = prices.Length == 1 ? 0f : index / (float)(prices.Length - 1);
            float vertical = Mathf.Approximately(minPrice, maxPrice) ? 0.5f : (prices[index] - minPrice) / (maxPrice - minPrice);
            return new Vector2(
                Mathf.Lerp(Inset, contentRect.width - Inset, horizontal),
                Mathf.Lerp(contentRect.height - Inset, Inset, vertical));
        }
    }
}
