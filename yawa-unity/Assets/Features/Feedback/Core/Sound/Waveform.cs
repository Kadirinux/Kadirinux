using System;

namespace Yawa.Feedback.Core
{
    /// <summary>
    /// Seslerin üstüne eklendiği örnek dizisi. Kayıt dosyası yerine kodla üretilir: lisans sorunu olmaz,
    /// pakete yer eklemez, her cihazda aynı çıkar.
    /// </summary>
    internal sealed class Waveform
    {
        public const int SampleRate = 44100;
        private const float FadeOutSeconds = 0.008f;
        private const double Tau = Math.PI * 2d;

        private readonly float[] samples;
        private uint noise;

        public Waveform(float seconds, uint seed)
        {
            samples = new float[(int)(seconds * SampleRate)];
            noise = seed | 1u;
        }

        /// <summary>Sönen sinüs. Ahşap, metal ve çan sesleri bunların toplamıdır.</summary>
        /// <param name="decay">Sesin yaklaşık üçte birine inmesi için geçen saniye.</param>
        /// <param name="endFrequency">Verilirse perde sönme boyunca buraya kayar.</param>
        public Waveform Ring(float start, float frequency, float volume, float decay, float endFrequency = 0f)
        {
            double phase = 0d;
            for (int index = At(start), age = 0; index < samples.Length; index++, age++)
            {
                double time = age / (double)SampleRate;
                double envelope = Math.Exp(-time / decay) * Attack(time);
                double current = endFrequency > 0f
                    ? endFrequency + ((frequency - endFrequency) * Math.Exp(-time / (decay * 0.5d)))
                    : frequency;
                phase += Tau * current / SampleRate;
                samples[index] += (float)(Math.Sin(phase) * envelope * volume);
            }

            return this;
        }

        /// <summary>Süzülmüş hışırtı: kağıt, kalem ve vuruşun ilk anı.</summary>
        /// <param name="low">Bu frekansın altı kesilir.</param>
        /// <param name="high">Bu frekansın üstü kesilir.</param>
        public Waveform Hiss(float start, float length, float low, float high, float volume, float attack = 0.002f)
        {
            double lowState = 0d, highState = 0d;
            double lowStep = 1d - Math.Exp(-Tau * low / SampleRate), highStep = 1d - Math.Exp(-Tau * high / SampleRate);
            int end = Math.Min(samples.Length, At(start + length));
            for (int index = At(start), age = 0; index < end; index++, age++)
            {
                double t = age / (double)Math.Max(1, end - At(start));
                double rise = Math.Min(1d, age / (attack * SampleRate));
                highState += (NextNoise() - highState) * highStep;
                lowState += (highState - lowState) * lowStep;
                samples[index] += (float)((highState - lowState) * rise * (1d - t) * (1d - t) * volume);
            }

            return this;
        }

        /// <summary>Çekilen tel (Karplus-Strong): gürültü dolu kısa bir döngü her turda yumuşar.</summary>
        public Waveform Pluck(float start, float frequency, float volume, float brightness = 0.5f)
        {
            var loop = new float[Math.Max(2, (int)(SampleRate / frequency))];
            float previous = 0f;
            for (int i = 0; i < loop.Length; i++)
            {
                previous += ((float)NextNoise() - previous) * brightness;
                loop[i] = previous;
            }

            for (int index = At(start), at = 0, age = 0; index < samples.Length; index++, age++, at = (at + 1) % loop.Length)
            {
                samples[index] += (float)(loop[at] * volume * Attack(age / (double)SampleRate));
                loop[at] = (loop[at] + loop[(at + 1) % loop.Length]) * 0.498f;
            }

            return this;
        }

        /// <summary>Tepeyi verilen düzeye getirir ve sonunu söndürür; hiçbir ses çıtlayarak kesilmez.</summary>
        public float[] Finish(float peak)
        {
            float loudest = 1e-6f;
            foreach (float sample in samples)
            {
                loudest = Math.Max(loudest, Math.Abs(sample));
            }

            int fade = (int)(FadeOutSeconds * SampleRate);
            for (int index = 0; index < samples.Length; index++)
            {
                float tail = Math.Min(1f, (samples.Length - 1 - index) / (float)fade);
                samples[index] = samples[index] / loudest * peak * tail;
            }

            return samples;
        }

        private static int At(float seconds) => (int)(seconds * SampleRate);

        // İlk milisaniyede yükselme, hoparlördeki "tık" sıçramasını önler.
        private static double Attack(double time) => Math.Min(1d, time / 0.001d);

        private double NextNoise()
        {
            noise ^= noise << 13;
            noise ^= noise >> 17;
            noise ^= noise << 5;
            return (noise / (double)uint.MaxValue * 2d) - 1d;
        }
    }
}
