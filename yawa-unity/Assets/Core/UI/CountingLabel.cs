using System;
using UnityEngine;
using UnityEngine.UIElements;
using Yawa.Core.Settings;

namespace Yawa.Core.UI
{
    /// <summary>Değeri değişince eski sayıdan yenisine akarak ulaşan yazı.</summary>
    public sealed class CountingLabel : Label
    {
        private const float DurationSeconds = 0.4f;
        private const long FrameMs = 16;

        private readonly Func<decimal, string> format;
        private readonly IVisualElementScheduledItem ticker;
        private decimal from;
        private decimal shown;
        private decimal target;
        private int decimals;
        private double startTime;

        public CountingLabel(Func<decimal, string> format, decimal initialValue)
        {
            this.format = format;
            ticker = schedule.Execute(Step).Every(FrameMs);
            ticker.Pause();
            Show(initialValue);
            target = initialValue;
        }

        /// <param name="delaySeconds">Para keseye varmadan sayı artmasın diye beklenen süre.</param>
        public void SetValue(decimal value, float delaySeconds = 0f)
        {
            if (value == target)
            {
                return;
            }

            target = value;
            if (GamePreferences.IsMotionReduced)
            {
                ticker.Pause();
                Show(value);
                return;
            }

            // Ara değerler hedefin basamak sayısıyla yazılır; tam sayıya giderken kuruşlar titremez.
            decimals = decimal.Round(value) == value ? 0 : 2;
            from = shown;
            startTime = Time.realtimeSinceStartupAsDouble + delaySeconds;
            ticker.Resume();
        }

        private void Step()
        {
            float t = Mathf.Clamp01((float)(Time.realtimeSinceStartupAsDouble - startTime) / DurationSeconds);
            if (t >= 1f)
            {
                ticker.Pause();
                Show(target);
                return;
            }

            if (t > 0f)
            {
                float eased = 1f - ((1f - t) * (1f - t) * (1f - t));
                Show(decimal.Round(from + ((target - from) * (decimal)eased), decimals));
            }
        }

        private void Show(decimal value)
        {
            shown = value;
            text = format(value);
        }
    }
}
