#nullable enable
using System;

namespace Yawa.Economy
{
    /// <summary>
    /// SplitMix64 üreteci. System.Random kullanılmaz, çünkü çıktısı çalışma ortamına göre
    /// değişebilir. Aynı tohum telefonda ve sunucuda aynı sonucu vermelidir.
    /// </summary>
    public sealed class DeterministicRandom
    {
        private const ulong INCREMENT = 0x9E3779B97F4A7C15UL;
        private const int FRACTION_STEPS = 1_000_000;

        public DeterministicRandom(ulong state)
        {
            State = state;
        }

        /// <summary>Kayıt dosyasına yazılan iç durum.</summary>
        public ulong State { get; private set; }

        /// <summary>0 (dahil) ile <paramref name="exclusiveMax"/> (hariç) arasında tam sayı.</summary>
        public int NextInt(int exclusiveMax)
        {
            if (exclusiveMax <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(exclusiveMax));
            }

            return (int)(NextRaw() % (ulong)exclusiveMax);
        }

        /// <summary>0 (dahil) ile 1 (hariç) arasında sayı.</summary>
        public decimal NextFraction() => NextInt(FRACTION_STEPS) / (decimal)FRACTION_STEPS;

        public decimal NextBetween(decimal min, decimal max) => min + ((max - min) * NextFraction());

        public bool Chance(decimal probability) => NextFraction() < probability;

        private ulong NextRaw()
        {
            unchecked
            {
                State += INCREMENT;
                ulong mixed = State;
                mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
                mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL;
                return mixed ^ (mixed >> 31);
            }
        }
    }
}
