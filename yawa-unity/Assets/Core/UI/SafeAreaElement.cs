using UnityEngine;
using UnityEngine.UIElements;

namespace Yawa.Core.UI
{
    /// <summary>
    /// İçeriği çentik ve sistem çubuklarından uzak tutar.
    /// Android 15'ten beri uygulamalar ekranın tamamına çizildiği için gereklidir.
    /// </summary>
    public sealed class SafeAreaElement : VisualElement
    {
        private Rect appliedArea;
        private Vector2 appliedPanelSize;

        public SafeAreaElement()
        {
            AddToClassList("safe-area");
            RegisterCallback<GeometryChangedEvent>(_ => Apply());
        }

        public void Apply()
        {
            Rect area = Screen.safeArea;
            var panelSize = new Vector2(resolvedStyle.width, resolvedStyle.height);
            bool isReady = panelSize.x > 0f && panelSize.y > 0f && Screen.width > 0 && Screen.height > 0;
            if (!isReady || (area == appliedArea && panelSize == appliedPanelSize))
            {
                return;
            }

            appliedArea = area;
            appliedPanelSize = panelSize;

            // safeArea fiziksel pikseldir ve kökeni sol alttadır; panel birimine çevrilir.
            float horizontalScale = panelSize.x / Screen.width;
            float verticalScale = panelSize.y / Screen.height;
            style.paddingLeft = area.xMin * horizontalScale;
            style.paddingRight = (Screen.width - area.xMax) * horizontalScale;
            style.paddingTop = (Screen.height - area.yMax) * verticalScale;
            style.paddingBottom = area.yMin * verticalScale;
        }
    }
}
