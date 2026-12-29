using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Core.Theme;
using Yawa.Shared.Art;

namespace Yawa.Core.UI
{
    /// <summary>ProductArt çizimlerini UI Toolkit üzerinde gösterir.</summary>
    public sealed class ProductIcon : VisualElement
    {
        private const float ArtSize = 100f;

        private readonly string productId;

        public ProductIcon(string productId)
        {
            this.productId = productId;
            pickingMode = PickingMode.Ignore;
            AddToClassList("product-icon");
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            float size = Mathf.Min(contentRect.width, contentRect.height);
            if (size > 0f)
            {
                ProductArt.Draw(productId, new PainterCanvas(context.painter2D, size / ArtSize));
            }
        }

        private sealed class PainterCanvas : IIconCanvas
        {
            private readonly Painter2D painter;
            private readonly float scale;

            public PainterCanvas(Painter2D painter, float scale)
            {
                this.painter = painter;
                this.scale = scale;
            }

            public void Circle(string hexColor, float centerX, float centerY, float radius)
            {
                painter.fillColor = YawaColors.Parse(hexColor);
                painter.BeginPath();
                painter.Arc(new Vector2(centerX, centerY) * scale, radius * scale, 0f, 360f);
                painter.Fill();
            }

            public void RoundRect(string hexColor, float x, float y, float width, float height, float radius)
            {
                float corner = Mathf.Min(radius, Mathf.Min(width, height) / 2f) * scale;
                float left = x * scale;
                float top = y * scale;
                float right = (x + width) * scale;
                float bottom = (y + height) * scale;

                painter.fillColor = YawaColors.Parse(hexColor);
                painter.BeginPath();
                painter.MoveTo(new Vector2(left + corner, top));
                painter.LineTo(new Vector2(right - corner, top));
                painter.ArcTo(new Vector2(right, top), new Vector2(right, top + corner), corner);
                painter.LineTo(new Vector2(right, bottom - corner));
                painter.ArcTo(new Vector2(right, bottom), new Vector2(right - corner, bottom), corner);
                painter.LineTo(new Vector2(left + corner, bottom));
                painter.ArcTo(new Vector2(left, bottom), new Vector2(left, bottom - corner), corner);
                painter.LineTo(new Vector2(left, top + corner));
                painter.ArcTo(new Vector2(left, top), new Vector2(left + corner, top), corner);
                painter.ClosePath();
                painter.Fill();
            }

            public void Polygon(string hexColor, params float[] points)
            {
                painter.fillColor = YawaColors.Parse(hexColor);
                painter.BeginPath();
                painter.MoveTo(new Vector2(points[0], points[1]) * scale);
                for (int index = 2; index + 1 < points.Length; index += 2)
                {
                    painter.LineTo(new Vector2(points[index], points[index + 1]) * scale);
                }

                painter.ClosePath();
                painter.Fill();
            }
        }
    }
}
