using System;
using Yawa.Feedback.Core;

namespace Yawa.Bazaar.Core
{
    /// <summary>
    /// Saz ve darbukayla çalan kısa çarşı ezgisi. Kayıt değil, nota: pazarlık kızışınca hızlanabilir,
    /// gün sonunda yalnızca saz kalır.
    /// </summary>
    internal sealed class Music
    {
        private const float CalmStep = 0.2f;
        private const float TenseStep = 0.13f;
        private const float DrumVolume = 0.3f;
        private const float StringVolume = 0.26f;
        private const int Rest = -99;

        // Nihavent dizisi (La minör), La'dan yarım ses uzaklığı. Sekizlik adımlarla dört ölçülük iki cümle.
        private static readonly int[] Melody =
        {
            0, Rest, 7, Rest, 8, 7, 5, Rest, 7, Rest, 5, 3, 2, Rest, 0, Rest,
            3, Rest, 5, Rest, 7, 5, 3, 2, 3, Rest, 2, 0, -1, Rest, 0, Rest,
            12, Rest, 10, 8, 7, Rest, 8, 10, 8, Rest, 7, 5, 7, Rest, Rest, Rest,
            5, Rest, 7, 5, 3, Rest, 5, 3, 2, Rest, -1, 2, 0, Rest, Rest, Rest,
        };

        // Düyek usulü: düm tek - tek düm - tek -
        private static readonly int[] Rhythm = { 1, 2, 0, 2, 1, 0, 2, 0 };

        private readonly Action<SoundCue, float, float> play;
        private float untilNext = 0.4f;
        private int step;

        public Music(Action<SoundCue, float, float> play)
        {
            this.play = play;
        }

        /// <summary>0 sakin, 1 pazarlığın en kızgın anı.</summary>
        public float Heat { get; set; }
        public bool HasDrums { get; set; } = true;

        public void Update(float seconds)
        {
            untilNext -= seconds;
            if (untilNext > 0f)
            {
                return;
            }

            untilNext += CalmStep + ((TenseStep - CalmStep) * Heat);
            untilNext = Math.Max(untilNext, 0.02f);
            int note = Melody[step % Melody.Length], beat = Rhythm[step % Rhythm.Length];
            if (note != Rest)
            {
                play(SoundCue.SazString, (float)Math.Pow(2d, note / 12d), StringVolume);
            }

            if (HasDrums && beat != 0)
            {
                play(beat == 1 ? SoundCue.DrumLow : SoundCue.DrumHigh, 1f, DrumVolume);
            }

            step++;
        }
    }
}
