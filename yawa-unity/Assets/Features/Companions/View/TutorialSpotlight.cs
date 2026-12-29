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
        private TutorialStep step;
        private string scrolledTo;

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

        public void Show(TutorialStep newStep)
        {
            step = newStep;
            scrolledTo = null;
            style.display = step == null ? DisplayStyle.None : DisplayStyle.Flex;
            Follow();
        }

        /// <summary>Aydınlatılan alan, bu öğenin koordinatlarında; hedef yoksa null.</summary>
        public Rect? Hole { get; private set; }

        private void Follow()
        {
            Hole = null;
            if (panel == null || step == null) return;
            // Hedef kayabilir ya da ekranı sonradan açılabilir; bu yüzden her seferinde yeniden bulunur.
            VisualElement target = FindTarget();
            bool hasTarget = target != null;
            foreach (VisualElement shade in shades) shade.style.display = hasTarget ? DisplayStyle.Flex : DisplayStyle.None;
            ring.style.display = hasTarget ? DisplayStyle.Flex : DisplayStyle.None;
            if (!hasTarget) return;

            Rect hole = this.WorldToLocal(target.worldBound);
            Hole = hole;
            float beat = 3f * Mathf.Abs(Mathf.Sin(Time.realtimeSinceStartup * 3.2f));
            hole = Rect.MinMaxRect(hole.xMin - HolePadding, hole.yMin - HolePadding, hole.xMax + HolePadding, hole.yMax + HolePadding);
            float width = layout.width, height = layout.height;
            SetRect(shades[0], 0f, 0f, width, hole.yMin);
            SetRect(shades[1], 0f, hole.yMax, width, height - hole.yMax);
            SetRect(shades[2], 0f, hole.yMin, hole.xMin, hole.height);
            SetRect(shades[3], hole.xMax, hole.yMin, width - hole.xMax, hole.height);
            SetRect(ring, hole.xMin - beat, hole.yMin - beat, hole.width + beat * 2f, hole.height + beat * 2f);
        }

        private VisualElement FindTarget()
        {
            foreach (string targetName in step.Targets)
            {
                VisualElement found = panel.visualTree.Q(targetName);
                if (found == null || !IsShown(found)) continue;
                // Yalnızca ilk görüşte kaydırılır; sürekli kaydırmak oyuncunun parmağıyla çekişir.
                if (scrolledTo != targetName)
                {
                    scrolledTo = targetName;
                    found.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(found);
                }

                return found;
            }

            return null;
        }

        /// <summary>Kapanan pencerenin içeriği ağaçta kalır; adı bulunsa bile görünür olmayabilir.</summary>
        private static bool IsShown(VisualElement element)
        {
            if (element.worldBound.width <= 1f || element.worldBound.height <= 1f) return false;
            if (element.resolvedStyle.visibility != Visibility.Visible) return false;
            for (VisualElement current = element; current != null; current = current.parent)
                if (current.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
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
