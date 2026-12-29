using System.Collections.Generic;
using Yawa.Companions.Core;

namespace Yawa.Feedback.Core
{
    /// <summary>Belirli bir anda başlayıp kendi süresi kadar yaşayan çizim. Zaman 0'dan <see cref="Duration"/> saniyeye akar.</summary>
    internal abstract class StageEffect
    {
        protected StageEffect(float duration)
        {
            Duration = duration;
        }

        public float Duration { get; }

        public abstract void Draw(Painter painter, float time);

        public virtual void CollectTexts(List<TextSprite> texts, float time)
        {
        }
    }
}
