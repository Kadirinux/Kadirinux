using UnityEngine.UIElements;
using Yawa.Shared.Contracts;

namespace Yawa.Core.UI
{
    /// <summary>Kaydırılabilir oyun ekranlarının ortak tabanı.</summary>
    public abstract class GameScreen : VisualElement
    {
        protected GameScreen(string screenId)
        {
            ScreenId = screenId;
            name = screenId;
            AddToClassList("screen");

            var scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
            };
            scroll.AddToClassList("screen__scroll");
            Content = scroll.contentContainer;
            Content.AddToClassList("screen__content");
            hierarchy.Add(scroll);
        }

        public string ScreenId { get; }

        protected VisualElement Content { get; }

        /// <summary>Oyun durumu değiştiğinde çağrılır.</summary>
        public abstract void Refresh(GameSnapshot snapshot);

        /// <summary>Saniyede bir çağrılır; yalnızca zamana bağlı yazılar güncellenir.</summary>
        public virtual void RefreshClock(SeasonView season)
        {
        }
    }
}
