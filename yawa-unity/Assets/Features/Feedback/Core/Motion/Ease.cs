using System;
using Yawa.Companions.Core;

namespace Yawa.Feedback.Core
{
    /// <summary>
    /// Zamanlama eğrileri. Girdi 0-1 arasına kırpılır. Girişte yavaşlayan (Out), çıkışta hızlanan (In)
    /// eğri kullanılır; doğrusal hareket yalnızca solmada kalır.
    /// </summary>
    public static class Ease
    {
        public static float InQuad(float t)
        {
            t = Maths.Clamp(t);
            return t * t;
        }

        public static float OutQuad(float t)
        {
            t = 1f - Maths.Clamp(t);
            return 1f - (t * t);
        }

        public static float InCubic(float t)
        {
            t = Maths.Clamp(t);
            return t * t * t;
        }

        public static float OutCubic(float t)
        {
            t = 1f - Maths.Clamp(t);
            return 1f - (t * t * t);
        }

        public static float InOutCubic(float t)
        {
            t = Maths.Clamp(t);
            return t < 0.5f ? 4f * t * t * t : 1f - (4f * (1f - t) * (1f - t) * (1f - t));
        }

        /// <summary>Verilen anda başlayıp verilen sürede biten 0-1 ilerleme.</summary>
        public static float Span(float time, float start, float duration) => Maths.Clamp((time - start) / duration);

        /// <summary>0'dan başlayıp her salınımda sönen yay; bittiğinde tam 0'dır.</summary>
        /// <param name="swings">Süre içindeki tam salınım sayısı.</param>
        public static float Wobble(float t, float swings)
        {
            t = Maths.Clamp(t);
            float fade = 1f - t;
            return Maths.Sin(t * swings * Maths.Tau) * fade * fade;
        }

        /// <summary>Hızla açılıp yavaşça sıfıra dönen vuruş (0 → 1 → 0).</summary>
        public static float Punch(float t)
        {
            const float Peak = 0.28f;
            t = Maths.Clamp(t);
            return t < Peak ? OutQuad(t / Peak) : 1f - Maths.Smooth((t - Peak) / (1f - Peak));
        }

        /// <summary>Bir yarım ton, frekansın 2^(1/12) katıdır.</summary>
        public static float Semitones(int steps) => (float)Math.Pow(2d, steps / 12d);
    }
}
