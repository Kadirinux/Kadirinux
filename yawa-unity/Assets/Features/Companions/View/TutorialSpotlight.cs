using System;
using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Companions.Core;

namespace Yawa.Companions
{
    /// <summary>
    /// Öğreticide dokunulacak öğenin çevresini karartır. Dört düz parçadan oluşur; ortadaki boşluk
    /// dokunuşu olduğu gibi alttaki ekrana bırakır. Hedef ekranda değilse hiçbir yer kararmaz.
    /// </summary>
    internal sealed class TutorialSpotlight : VisualElement
    {
        private const float HolePadding = 8f;
        private const long FollowMs = 33;

        private readonly VisualElement[] shades = new VisualElement[4];
        private readonly VisualElement ring = new VisualElement();
        private readonly Button skipButton;
        private string targetName;

        public TutorialSpotlight(Action onSkip)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("companion-spotlight");
            for (int i = 0; i < shades.Length; i++)
            {
                shades[i] = new VisualElement();
                shades[i].AddToClassList("companion-spotlight__shade");
                Add(shades[i]);
            }

            ring.pickingMode = PickingMode.Ignore;
            ring.AddToClassList("companion-spotlight__ring");
            Add(ring);
            skipButton = new Button(onSkip) { text = "Öğreticiyi geç" };
            skipButton.RemoveFromClassList(Button.ussClassName);
            skipButton.AddToClassList("companion-spotlight__skip");
            Add(skipButton);
            style.display = DisplayStyle.None;
            schedule.Execute(Follow).Every(FollowMs);
        }

        public void Show(TutorialStep step)
        {
            targetName = step?.TargetName;
            style.display = step == null ? DisplayStyle.None : DisplayStyle.Flex;
            Follow();
        }

        private void Follow()
        {
            if (panel == null || resolvedStyle.display == DisplayStyle.None) return;
            // Hedef kayabilir ya da ekranı sonradan açılabilir; bu yüzden her seferinde yeniden bulunur.
            VisualElement target = string.IsNullOrEmpty(targetName) ? null : panel.visualTree.Q(targetName);
            bool hasTarget = target != null && target.worldBound.width > 1f && target.worldBound.height > 1f;
            foreach (VisualElement shade in shades) shade.style.display = hasTarget ? DisplayStyle.Flex : DisplayStyle.None;
            ring.style.display = hasTarget ? DisplayStyle.Flex : DisplayStyle.None;
            if (!hasTarget) return;

            Rect hole = this.WorldToLocal(target.worldBound);
            float beat = 3f * Mathf.Abs(Mathf.Sin(Time.realtimeSinceStartup * 3.2f));
            hole = Rect.MinMaxRect(hole.xMin - HolePadding, hole.yMin - HolePadding, hole.xMax + HolePadding, hole.yMax + HolePadding);
            float width = layout.width, height = layout.height;
            SetRect(shades[0], 0f, 0f, width, hole.yMin);
            SetRect(shades[1], 0f, hole.yMax, width, height - hole.yMax);
            SetRect(shades[2], 0f, hole.yMin, hole.xMin, hole.height);
            SetRect(shades[3], hole.xMax, hole.yMin, width - hole.xMax, hole.height);
            SetRect(ring, hole.xMin - beat, hole.yMin - beat, hole.width + beat * 2f, hole.height + beat * 2f);
        }

        private static void SetRect(VisualElement element, float left, float top, float width, float height)
        {
            element.style.left = left;
            element.style.top = top;
            element.style.width = Mathf.Max(0f, width);
            element.style.height = Mathf.Max(0f, height);
        }
    }
}
