using System;
using UnityEngine.UIElements;

namespace Yawa.Core.UI
{
    /// <summary>Alttan açılan pencere. Dışına dokununca veya geri tuşuyla kapanır.</summary>
    public sealed class BottomSheet : VisualElement
    {
        private const string OpenClass = "sheet--open";

        private readonly VisualElement body;

        public BottomSheet()
        {
            AddToClassList("sheet");
            pickingMode = PickingMode.Ignore;

            var backdrop = new VisualElement().WithClass("sheet__backdrop");
            backdrop.RegisterCallback<ClickEvent>(_ => Close());
            var panel = new VisualElement().WithClass("sheet__panel");
            panel.Add(new VisualElement().WithClass("sheet__handle"));

            var scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
            };
            body = scroll.contentContainer;
            panel.Add(scroll);
            Add(backdrop);
            Add(panel);
        }

        public event Action? Closed;

        public bool IsOpen { get; private set; }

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
