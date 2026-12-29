using System;

namespace Yawa.Companions.Core
{
    /// <summary>Motor bağımsız 2B nokta. Y ekseni aşağı doğru artar (UI Toolkit ile aynı).</summary>
    public readonly struct Point
    {
        public readonly float X;
        public readonly float Y;

        public Point(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float Length => (float)Math.Sqrt(X * X + Y * Y);

        public static Point operator +(Point a, Point b) => new Point(a.X + b.X, a.Y + b.Y);
        public static Point operator -(Point a, Point b) => new Point(a.X - b.X, a.Y - b.Y);
        public static Point operator *(Point a, float k) => new Point(a.X * k, a.Y * k);

        public static Point Lerp(Point a, Point b, float t) => a + (b - a) * t;
    }

    /// <summary>0-1 aralığında doğrusal kanallı renk.</summary>
    public readonly struct Ink
    {
        public readonly float R;
        public readonly float G;
        public readonly float B;
        public readonly float A;

        public Ink(float r, float g, float b, float a = 1f)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        /// <summary>0xRRGGBB biçiminden renk üretir.</summary>
        public static Ink Hex(uint rgb) =>
            new Ink(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        public Ink Fade(float alpha) => new Ink(R, G, B, A * alpha);

        public static Ink Mix(Ink a, Ink b, float t) =>
            new Ink(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);
    }

    /// <summary>Tek bir çizimde kullanılan ortak matematik yardımcıları.</summary>
    public static class Maths
    {
        public const float Tau = 6.2831853f;

        public static float Sin(float x) => (float)Math.Sin(x);
        public static float Cos(float x) => (float)Math.Cos(x);
        public static float Clamp(float x, float min = 0f, float max = 1f) => x < min ? min : x > max ? max : x;
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;

        /// <summary>Başı ve sonu yumuşak geçiş (0-1).</summary>
        public static float Smooth(float t)
        {
            t = Clamp(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Hedefi biraz aşıp geri oturan geçiş; balon ve karakter girişinde kullanılır.</summary>
        public static float OutBack(float t)
        {
            const float Overshoot = 1.9f;
            t = Clamp(t) - 1f;
            return 1f + t * t * ((Overshoot + 1f) * t + Overshoot);
        }

        /// <summary>Aynı girdi için hep aynı sonucu veren 0-1 arası sözde rastgele değer.</summary>
        public static float Hash(int seed, int index)
        {
            unchecked
            {
                int n = seed * 374761393 + index * 668265263;
                n = (n ^ (int)((uint)n >> 13)) * 1274126177;
                n ^= (int)((uint)n >> 16);
                return (n & 0x7fffffff) / 2147483647f;
            }
        }

        /// <summary>-1 ile 1 arasında yumuşak gürültü; cansız durmayı önleyen küçük salınımlar için.</summary>
        public static float Noise(float x, int seed)
        {
            int cell = (int)Math.Floor(x);
            return Lerp(Hash(seed, cell), Hash(seed, cell + 1), Smooth(x - cell)) * 2f - 1f;
        }
    }
}
