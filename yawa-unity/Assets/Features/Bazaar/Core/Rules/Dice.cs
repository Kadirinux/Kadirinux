namespace Yawa.Bazaar.Core
{
    /// <summary>Durumu kaydedilebilen küçük rastgele üreteç. Aynı tohum hep aynı sezonu verir; hatalar yeniden üretilebilir.</summary>
    public sealed class Dice
    {
        public Dice(uint seed)
        {
            State = seed == 0 ? 2463534242u : seed;
        }

        public uint State { get; private set; }

        /// <summary>0 dahil, 1 hariç.</summary>
        public float Roll()
        {
            uint x = State;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            State = x;
            return (x >> 8) / 16777216f;
        }

        public float Between(float min, float max) => min + ((max - min) * Roll());

        /// <summary>0 ile count - 1 arası.</summary>
        public int Pick(int count) => (int)(Roll() * count);

        public bool Chance(float probability) => Roll() < probability;
    }
}
