using System;

namespace Yawa.Companions.Core
{
    /// <summary>
    /// Para, kalp, konfeti gibi saçılan nesneler. Konumlar geçen süreden hesaplanır, kare kare
    /// biriktirilmez; bu yüzden düşük kare hızında da aynı yolu izler.
    /// </summary>
    public sealed class EffectPlayer
    {
        private const int MaxBursts = 8;
        private static readonly Ink Outline = Ink.Hex(0x3A2430);
        private static readonly Ink[] Festive =
        {
            Ink.Hex(0x58CC02), Ink.Hex(0xFFC800), Ink.Hex(0xFF4B4B), Ink.Hex(0xCE82FF), Ink.Hex(0xFF9600)
        };

        private struct Burst
        {
            public EffectKind Kind;
            public float Start;
            public int Seed;
        }

        private readonly Burst[] _bursts = new Burst[MaxBursts];
        private int _next;

        public void Schedule(EffectKind kind, float startTime)
        {
            _bursts[_next % MaxBursts] = new Burst { Kind = kind, Start = startTime, Seed = _next * 17 + 3 };
            _next++;
        }

        public void Update(float time)
        {
            for (int i = 0; i < MaxBursts; i++)
                if (_bursts[i].Kind != EffectKind.None && time - _bursts[i].Start > Lifetime(_bursts[i].Kind))
                    _bursts[i].Kind = EffectKind.None;
        }

        public bool IsActive
        {
            get
            {
                for (int i = 0; i < MaxBursts; i++)
                    if (_bursts[i].Kind != EffectKind.None) return true;
                return false;
            }
        }

        private static bool IsBehind(EffectKind kind) =>
            kind == EffectKind.Coins || kind == EffectKind.Confetti || kind == EffectKind.Paper || kind == EffectKind.Stars;

        private static float Lifetime(EffectKind kind)
        {
            switch (kind)
            {
                case EffectKind.Confetti: return 2.1f;
                case EffectKind.FollowerBadge: return 2.2f;
                case EffectKind.Hearts: return 1.6f;
                case EffectKind.Alert: return 1f;
                default: return 1.4f;
            }
        }

        /// <summary>Kutlama nesneleri karakterin arkasından, ona ait olanlar önünden geçer; yüz hiç kapanmaz.</summary>
        public void Draw(Painter p, float time, float halfWidth, float height, bool behind)
        {
            for (int i = 0; i < MaxBursts; i++)
            {
                Burst burst = _bursts[i];
                float age = time - burst.Start;
                if (burst.Kind == EffectKind.None || age < 0f || IsBehind(burst.Kind) != behind) continue;
                float life = age / Lifetime(burst.Kind);
                if (life < 1f) DrawBurst(p, burst, age, life, halfWidth, height);
            }
        }

        private static void DrawBurst(Painter p, Burst burst, float age, float life, float halfWidth, float height)
        {
            // Sona doğru solmak yerine küçülerek kaybolur; yarı saydam nesne bulanık görünür.
            float shrink = 1f - Maths.Smooth((life - 0.75f) / 0.25f);
            float pop = Maths.OutBack(age / 0.22f);
            switch (burst.Kind)
            {
                case EffectKind.Coins:
                    for (int i = 0; i < 9; i++)
                    {
                        float side = (i - 4) / 4f, delay = Maths.Hash(burst.Seed, i) * 0.12f, t = Math.Max(0f, age - delay);
                        float x = side * (40f + t * (90f + 50f * Maths.Hash(burst.Seed + 1, i)));
                        float y = -height * 0.72f - t * (410f + 130f * Maths.Hash(burst.Seed + 2, i)) + t * t * 520f;
                        float spin = Maths.Cos(t * (9f + 5f * Maths.Hash(burst.Seed + 3, i)) + i);
                        if (t > 0f) Coin(p, x, y, 17f * shrink, spin);
                    }

                    break;
                case EffectKind.CoinsLost:
                    // Zarar ödül gibi görünmesin: az para, yukarı fışkırmadan ağır ağır düşer.
                    for (int i = 0; i < 3; i++)
                    {
                        float t = Math.Max(0f, age - i * 0.13f), drop = t * t * 420f, floor = height * 0.3f;
                        float x = (i - 1) * (26f + t * 34f) + (i == 1 ? 12f : 0f);
                        float bounce = drop < floor ? drop : floor - Math.Abs(Maths.Sin((t - (float)Math.Sqrt(floor / 420f)) * 9f)) * 16f * (1f - life);
                        if (t > 0f) Coin(p, x, -floor + bounce, 15f * shrink, Maths.Cos(Math.Min(t, 0.75f) * 11f + i));
                    }

                    break;
                case EffectKind.Hearts:
                    for (int i = 0; i < 4; i++)
                    {
                        float t = Math.Max(0f, age - i * 0.16f), rise = t * 105f;
                        float x = (i - 1.5f) * halfWidth * 0.62f + Maths.Sin(t * 4f + i) * 9f;
                        Heart(p, x, -height * (0.92f + 0.08f * (i % 2)) - rise, (i % 2 == 0 ? 15f : 11f) * Maths.OutBack(t / 0.25f) * shrink);
                    }

                    break;
                case EffectKind.Confetti:
                    for (int i = 0; i < 28; i++)
                    {
                        float angle = -Maths.Tau / 4f + (Maths.Hash(burst.Seed, i) - 0.5f) * 2.3f;
                        float speed = 300f + 260f * Maths.Hash(burst.Seed + 1, i);
                        // Hava direnci: hızla çıkar, süzülerek iner.
                        float travel = (1f - (float)Math.Exp(-2.6f * age)) / 2.6f * speed * 1.7f;
                        float x = Maths.Cos(angle) * travel + Maths.Sin(age * 5f + i) * 9f;
                        float y = -height * 0.75f + Maths.Sin(angle) * travel + age * age * 95f;
                        p.Push().Move(x, y).Turn(age * (4f + i % 5) + i).Scale(1f, Maths.Cos(age * 9f + i));
                        if (i % 3 == 0) p.Ellipse(0f, 0f, 6.5f * shrink, 6.5f * shrink).Fill(Festive[i % Festive.Length]);
                        else p.RoundRect(-8f * shrink, -4.5f * shrink, 16f * shrink, 9f * shrink, 1.5f).Fill(Festive[i % Festive.Length]);
                        p.Pop();
                    }

                    break;
                case EffectKind.Sweat:
                    Drop(p, halfWidth * 0.72f, -height * 0.93f + life * 46f, 13f * pop * shrink);
                    break;
                case EffectKind.Alert:
                    p.Push().Move(halfWidth * 0.95f, -height * 1.02f).Turn(0.16f + Maths.Sin(age * 30f) * 0.08f * (1f - life))
                        .Scale(pop * shrink, pop * shrink);
                    p.Begin().To(-9f, -46f).To(9f, -46f).To(5f, -12f).To(-5f, -12f).Stroke(Outline, 11f, -1f, true).Fill(Festive[4]);
                    p.Ellipse(0f, 5f, 7f, 7f).Stroke(Outline, 11f, -1f, true).Fill(Festive[4]);
                    p.Pop();
                    break;
                case EffectKind.Paper:
                    for (int i = 0; i < 4; i++)
                    {
                        float side = i % 2 == 0 ? -1f : 1f;
                        float x = side * (halfWidth * 0.8f + age * (55f + i * 16f)) + Maths.Sin(age * 6f + i) * 16f;
                        float y = -height * 0.9f - Maths.Sin(Math.Min(age * 2.4f, 1.57f)) * (50f + i * 12f) + age * age * 95f;
                        p.Push().Move(x, y).Turn(Maths.Sin(age * 5f + i * 2f) * 0.6f).Scale(shrink, shrink * (0.65f + 0.35f * Maths.Cos(age * 7f + i)));
                        p.RoundRect(-13f, -17f, 26f, 34f, 2f).Solid(Ink.Hex(0xFFF6E0), Ink.Hex(0xE3CDA4), 4f, Outline, 4f);
                        p.Begin().To(-6f, -7f).To(6f, -7f).Stroke(Outline, 2.5f);
                        p.Begin().To(-6f, 0f).To(6f, 0f).Stroke(Outline, 2.5f);
                        p.Pop();
                    }

                    break;
                case EffectKind.Smoke:
                    // Yanan 2 Yawa: önce turuncu kor, sonra küle dönen topaklar.
                    for (int i = 0; i < 5; i++)
                    {
                        float t = Math.Max(0f, age - i * 0.07f), size = 13f * Maths.OutBack(t / 0.2f) * (1f - Maths.Smooth(life));
                        Ink tone = Ink.Mix(Festive[4], Ink.Hex(0x9A8790), Maths.Smooth(t * 2.2f));
                        p.Ellipse(halfWidth * 1.45f + Maths.Sin(i * 2.1f + t * 3f) * 17f, -height * 0.55f - t * 75f - i * 7f, size, size).Fill(tone);
                    }

                    break;
                case EffectKind.Stars:
                    for (int i = 0; i < 5; i++)
                    {
                        float angle = i * Maths.Tau / 5f + age * 1.6f;
                        Star(p, Maths.Cos(angle) * halfWidth * 1.5f, -height * 1.02f + Maths.Sin(angle) * 26f, 15f * pop * shrink, age * 2f + i);
                    }

                    break;
                case EffectKind.FollowerBadge:
                    Badge(p, halfWidth * 1.08f, -height * 1.03f - Maths.Sin(age * 3f) * 4f, pop * shrink);
                    break;
            }
        }

        // ---------------------------------------------------------------- küçük nesneler

        /// <summary>Üzerinde "Y" kabartması olan Yawa parası. spin -1..1 arası yüz genişliğidir.</summary>
        public static void Coin(Painter p, float x, float y, float radius, float spin)
        {
            if (radius < 2.5f) return;
            float face = Math.Max(0.16f, Math.Abs(spin));
            Ink rim = Ink.Hex(0xE09600), front = Ink.Hex(0xFFC800), light = Ink.Hex(0xFFE27A);
            p.Push().Move(x, y).Scale(face, 1f);
            p.Ellipse(0f, 0f, radius, radius).Fill(rim).Stroke(Outline, radius * 0.24f, -1f, true);
            p.Ellipse(0f, 0f, radius * 0.77f, radius * 0.77f).Fill(front).Shade(light, radius * 0.2f, -0.6f, -0.8f);
            float arm = radius * 0.36f, thick = radius * 0.2f;
            p.Begin().To(-arm, -arm).To(0f, 0f).Stroke(Outline, thick);
            p.Begin().To(arm, -arm).To(0f, 0f).To(0f, arm * 1.15f).Stroke(Outline, thick);
            p.Pop();
        }

        private static void Heart(Painter p, float x, float y, float size)
        {
            if (size < 0.6f) return;
            p.Push().Move(x, y).Scale(size / 10f, size / 10f);
            p.Begin().To(0f, 11f).To(-9f, 2.5f).To(-11f, -4f).To(-6.5f, -9.5f).To(-1.6f, -7.5f).To(0f, -4.5f)
                .To(1.6f, -7.5f).To(6.5f, -9.5f).To(11f, -4f).To(9f, 2.5f).Blob();
            p.Solid(Ink.Hex(0xFF4B4B), Ink.Hex(0xC92A35), 4f, Outline, 3.4f);
            p.Ellipse(-5.5f, -4.5f, 2f, 1.5f, -0.6f).Fill(Ink.Hex(0xFFFCF5));
            p.Pop();
        }

        private static void Drop(Painter p, float x, float y, float size)
        {
            if (size < 0.6f) return;
            p.Push().Move(x, y).Scale(size / 10f, size / 10f);
            p.Begin().To(0f, -14f).To(6f, -2f).To(7f, 5f).To(0f, 10f).To(-7f, 5f).To(-6f, -2f).Blob();
            p.Solid(Ink.Hex(0xBFD9F2), Ink.Hex(0x7FA8D6), 4f, Outline, 3.6f);
            p.Pop();
        }

        private static void Star(Painter p, float x, float y, float size, float rotation)
        {
            if (size < 0.6f) return;
            p.Push().Move(x, y).Turn(rotation).Begin();
            for (int i = 0; i < 10; i++)
            {
                float angle = i * Maths.Tau / 10f, radius = i % 2 == 0 ? size : size * 0.5f;
                p.To(Maths.Cos(angle) * radius, Maths.Sin(angle) * radius);
            }

            p.Stroke(Outline, 7f, -1f, true).Fill(Ink.Hex(0xFFC800)).Pop();
        }

        /// <summary>Yeni takipçi rozeti: yeşil daire, kişi simgesi ve artı işareti.</summary>
        private static void Badge(Painter p, float x, float y, float scale)
        {
            if (scale < 0.03f) return;
            var white = Ink.Hex(0xFFFCF5);
            p.Push().Move(x, y).Scale(scale, scale);
            p.Ellipse(0f, 5f, 33f, 33f).Fill(Ink.Hex(0x46A302)).Stroke(Outline, 5.5f, -1f, true);
            p.Ellipse(0f, 0f, 31f, 31f).Fill(Ink.Hex(0x58CC02));
            p.Ellipse(-5f, -8f, 8.5f, 8.5f).Fill(white);
            p.Begin().To(-21f, 16f).To(-17f, 5f).To(-5f, 2f).To(7f, 5f).To(11f, 16f).Fill(white);
            p.Begin().To(18f, -14f).To(18f, 0f).Stroke(white, 5f);
            p.Begin().To(11f, -7f).To(25f, -7f).Stroke(white, 5f);
            p.Pop();
        }
    }
}
