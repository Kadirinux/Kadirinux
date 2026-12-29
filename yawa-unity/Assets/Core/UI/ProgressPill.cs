using UnityEngine;
using UnityEngine.UIElements;

namespace Yawa.Core.UI
{
    /// <summary>Üst kenarında parlak şerit olan kalın ilerleme çubuğu.</summary>
    public sealed class ProgressPill : VisualElement
    {
        private readonly VisualElement fill;

        public ProgressPill()
        {
            AddToClassList("progress-pill");
            fill = new VisualElement().WithClass("progress-pill__fill");
            fill.Add(new VisualElement().WithClass("progress-pill__shine"));
            Add(fill);
        }

        public void SetProgress(float progress) =>
            fill.style.width = Length.Percent(Mathf.Clamp01(progress) * 100f);
    }
}
