using System;

namespace Yawa.Feedback.Core
{
    /// <summary>
    /// Çarşı seslerinin tarifleri. Ses düzeyleri burada dengelenir: sık duyulanlar kısık,
    /// seyrek kutlamalar belirgin. Zarar sesi pes ve kısadır, asla neşeli değildir.
    /// </summary>
    public static class SoundBank
    {
        public const int SampleRate = Waveform.SampleRate;

        /// <summary>Tek kanallı, -1 ile 1 arası örnekler. Aynı ses için sonuç hep aynıdır.</summary>
        public static float[] Render(SoundCue cue)
        {
            switch (cue)
            {
                case SoundCue.Tap:
                    return new Waveform(0.09f, 11).Hiss(0f, 0.006f, 1200f, 7000f, 0.5f)
                        .Ring(0f, 820f, 0.8f, 0.012f).Ring(0f, 1610f, 0.3f, 0.007f).Ring(0f, 410f, 0.4f, 0.018f).Finish(0.3f);
                case SoundCue.TabTap:
                    return new Waveform(0.12f, 12).Hiss(0f, 0.006f, 800f, 5000f, 0.4f)
                        .Ring(0f, 560f, 0.8f, 0.018f).Ring(0f, 1130f, 0.25f, 0.009f).Ring(0f, 280f, 0.5f, 0.025f).Finish(0.32f);
                case SoundCue.CoinTick:
                    return AddCoin(new Waveform(0.3f, 13), 0f, 2093f, 1f).Finish(0.3f);
                case SoundCue.Coins:
                    var purse = new Waveform(0.55f, 14);
                    float[] pitches = { 2350f, 2890f, 2110f, 3140f, 2560f };
                    for (int coin = 0; coin < pitches.Length; coin++)
                    {
                        AddCoin(purse, coin * 0.043f, pitches[coin], 1f - (coin * 0.13f));
                    }

                    return purse.Finish(0.38f);
                case SoundCue.Goods:
                    return new Waveform(0.2f, 15).Hiss(0f, 0.03f, 150f, 1600f, 0.7f)
                        .Ring(0f, 240f, 0.9f, 0.035f, 150f).Ring(0f, 520f, 0.3f, 0.018f).Finish(0.5f);
                case SoundCue.Stamp:
                    return new Waveform(0.28f, 16).Hiss(0f, 0.02f, 400f, 5000f, 0.8f)
                        .Ring(0f, 190f, 1f, 0.05f, 95f).Ring(0f, 430f, 0.4f, 0.02f).Finish(0.62f);
                case SoundCue.Paper:
                    return new Waveform(0.3f, 17).Hiss(0f, 0.13f, 1800f, 7500f, 0.6f, 0.03f)
                        .Hiss(0.09f, 0.16f, 2500f, 9000f, 0.8f, 0.02f).Finish(0.2f);
                case SoundCue.DoorBell:
                    var bell = new Waveform(1f, 18);
                    AddBell(bell, 0f, 1318.5f, 1f);
                    AddBell(bell, 0.14f, 1046.5f, 0.85f);
                    return bell.Finish(0.34f);
                case SoundCue.Follow:
                    return new Waveform(0.32f, 19).Pluck(0f, 587.3f, 0.9f).Pluck(0.075f, 880f, 0.9f).Finish(0.4f);
                case SoundCue.SmallLoss:
                    return new Waveform(0.36f, 20).Hiss(0f, 0.012f, 200f, 1500f, 0.4f)
                        .Ring(0f, 210f, 1f, 0.07f, 150f).Ring(0f, 395f, 0.35f, 0.04f, 290f).Finish(0.5f);
                case SoundCue.BigLoss:
                    // 160 Hz'in altı telefon hoparlöründe duyulmaz; ağırlığı üst tınılar taşır.
                    return new Waveform(0.85f, 21).Hiss(0f, 0.05f, 150f, 2200f, 0.8f)
                        .Ring(0f, 170f, 1f, 0.12f, 82f).Ring(0f, 340f, 0.6f, 0.08f, 190f)
                        .Ring(0.3f, 262f, 0.5f, 0.13f, 235f).Ring(0.3f, 311f, 0.4f, 0.13f, 279f).Finish(0.7f);
                case SoundCue.Pencil:
                    var pencil = new Waveform(0.42f, 22);
                    for (int stroke = 0; stroke < 4; stroke++)
                    {
                        pencil.Hiss(stroke * 0.09f, 0.08f, 2200f + (stroke % 2 * 700f), 6500f, 0.7f, 0.015f);
                    }

                    return pencil.Finish(0.2f);
                case SoundCue.Reject:
                    return new Waveform(0.24f, 23).Ring(0f, 233f, 0.9f, 0.035f, 210f).Ring(0f, 466f, 0.25f, 0.02f)
                        .Ring(0.09f, 196f, 1f, 0.045f, 175f).Ring(0.09f, 392f, 0.25f, 0.025f).Finish(0.45f);
                case SoundCue.Seal:
                    return new Waveform(0.6f, 24).Hiss(0f, 0.04f, 120f, 3000f, 1f)
                        .Ring(0f, 180f, 1f, 0.12f, 70f).Ring(0f, 360f, 0.5f, 0.05f, 210f).Ring(0.02f, 620f, 0.2f, 0.03f).Finish(0.75f);
                case SoundCue.Fanfare:
                    return RenderFanfare();
                case SoundCue.SazString:
                    return new Waveform(1.1f, 26).Pluck(0f, 220f, 0.8f, 0.55f).Pluck(0.006f, 440f, 0.35f, 0.7f).Finish(0.4f);
                case SoundCue.DrumLow:
                    return new Waveform(0.3f, 27).Hiss(0f, 0.012f, 100f, 1800f, 0.4f)
                        .Ring(0f, 190f, 1f, 0.07f, 105f).Ring(0f, 330f, 0.35f, 0.03f).Finish(0.42f);
                case SoundCue.DrumHigh:
                    return new Waveform(0.13f, 28).Hiss(0f, 0.02f, 1500f, 8000f, 0.6f)
                        .Ring(0f, 720f, 0.6f, 0.02f).Ring(0f, 1490f, 0.3f, 0.012f).Finish(0.3f);
                case SoundCue.Perfect:
                    var perfect = new Waveform(0.95f, 29);
                    AddCoin(perfect, 0.16f, 2637f, 0.7f);
                    AddCoin(perfect, 0.24f, 3520f, 0.6f);
                    return perfect.Pluck(0f, 440f, 0.8f, 0.7f).Pluck(0.08f, 554.4f, 0.8f, 0.7f).Pluck(0.16f, 659.3f, 0.9f, 0.7f)
                        .Pluck(0.24f, 880f, 1f, 0.75f).Finish(0.6f);
                case SoundCue.Whistle:
                    var whistle = new Waveform(0.5f, 30);
                    for (int trill = 0; trill < 8; trill++)
                    {
                        whistle.Ring(trill * 0.045f, trill % 2 == 0 ? 2350f : 2520f, 0.6f, 0.05f);
                    }

                    return whistle.Finish(0.35f);
                case SoundCue.TeaSpill:
                    return new Waveform(0.5f, 31).Ring(0f, 2730f, 0.6f, 0.06f).Ring(0.05f, 3340f, 0.45f, 0.05f)
                        .Hiss(0.08f, 0.3f, 500f, 3500f, 0.5f, 0.06f).Finish(0.36f);
                case SoundCue.Shutter:
                    var shutter = new Waveform(0.42f, 32);
                    for (int slat = 0; slat < 7; slat++)
                    {
                        shutter.Hiss(slat * 0.045f, 0.03f, 300f, 3200f, 0.7f).Ring(slat * 0.045f, 250f + (slat * 22f), 0.4f, 0.015f);
                    }

                    return shutter.Finish(0.35f);
                default:
                    throw new ArgumentOutOfRangeException(nameof(cue), cue, "Bilinmeyen ses.");
            }
        }

        // Metal paranın tınıları tam katlar değildir; "çın" sesini bu uyumsuzluk verir.
        private static Waveform AddCoin(Waveform wave, float start, float frequency, float volume) => wave
            .Hiss(start, 0.004f, 3000f, 12000f, 0.3f * volume)
            .Ring(start, frequency, 0.7f * volume, 0.055f)
            .Ring(start, frequency * 1.52f, 0.45f * volume, 0.04f)
            .Ring(start, frequency * 2.41f, 0.25f * volume, 0.022f);

        private static void AddBell(Waveform wave, float start, float frequency, float volume) => wave
            .Ring(start, frequency, volume, 0.24f)
            .Ring(start, frequency * 2.02f, 0.4f * volume, 0.14f)
            .Ring(start, frequency * 3.01f, 0.16f * volume, 0.07f);

        /// <summary>Hicaz dizisinde kısa saz cümlesi (Re, Mi bemol, Fa diyez, Sol, La) ve kapanış akoru.</summary>
        private static float[] RenderFanfare()
        {
            const float Beat = 0.115f;
            var wave = new Waveform(1.9f, 25);
            float[] melody = { 293.7f, 311.1f, 370f, 392f, 440f, 392f, 440f };
            for (int note = 0; note < melody.Length; note++)
            {
                wave.Pluck(note * Beat, melody[note], 0.7f, 0.6f).Pluck((note * Beat) + 0.008f, melody[note] * 2f, 0.35f, 0.7f);
            }

            float end = melody.Length * Beat;
            foreach (float chord in new[] { 146.8f, 293.7f, 440f, 587.3f, 740f })
            {
                wave.Pluck(end, chord, 0.6f, 0.6f);
            }

            // Def vuruşları cümleyi taşır.
            foreach (float hit in new[] { 0f, 2f * Beat, 4f * Beat, 6f * Beat, end })
            {
                wave.Hiss(hit, 0.03f, 300f, 4000f, 0.35f).Ring(hit, 165f, 0.35f, 0.05f, 120f);
            }

            return wave.Finish(0.6f);
        }
    }
}
