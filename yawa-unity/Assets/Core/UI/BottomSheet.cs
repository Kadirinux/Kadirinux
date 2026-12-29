using System;
using UnityEngine.UIElements;

namespace Yawa.Core.UI
{
    /// <summary>Alttan açılan pencere. Dışına dokununca veya geri tuşuyla kapanır.</summary>
    public sealed class BottomSheet : VisualElement
    {
        private const string OpenClass = "sheet--open";

        private readonly VisualElement body;
        private readonly VisualElement sheetPanel;

        public BottomSheet()
        {
            AddToClassList("sheet");
            pickingMode = PickingMode.Ignore;

            var backdrop = new VisualElement().WithClass("sheet__backdrop");
            backdrop.RegisterCallback<ClickEvent>(_ => Close());
            sheetPanel = new VisualElement().WithClass("sheet__panel");
            sheetPanel.Add(new VisualElement().WithClass("sheet__handle"));

            var scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
            };
            body = scroll.contentContainer;
            sheetPanel.Add(scroll);
            Add(backdrop);
            Add(sheetPanel);
        }

        public event Action? Closed;

        public bool IsOpen { get; private set; }

        /// <summary>Pencerenin görünen gövdesi; üstünde durması gerekenler yerini buradan okur.</summary>
        public VisualElement Panel => sheetPanel;

        public void Open(VisualElement content)
        {
            body.Clear();
            body.Add(content);
            IsOpen = true;
            AddToClassList(OpenClass);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            RemoveFromClassList(OpenClass);
            Closed?.Invoke();
        }
    }
}
