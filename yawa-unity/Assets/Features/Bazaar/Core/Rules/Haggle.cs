using System;

namespace Yawa.Bazaar.Core
{
    public enum HaggleResult { Cheap, Good, Perfect, Refused, WalkedAway }

    /// <summary>
    /// Tek bir pazarlık. Oyuncu basılı tuttukça fiyat akar, bırakınca teklif edilir. Satışta fiyat yükselir
    /// ve müşterinin gizli tavanını, alışta düşer ve satıcının gizli tabanını aramaya yarar.
    /// </summary>
    public sealed class Haggle
    {
        public const float PerfectRatio = 0.9f;
        private const float GoodRatio = 0.72f;
        private const float StartRatio = 0.55f;
        private const float BuyingStartRatio = 1.5f;
        private const float StepBack = 0.72f;
        private const float SlowSpeed = 0.3f;
        private const float FastSpeed = 0.85f;
        private const float SecondsToFast = 2.6f;

        private readonly float marketValue;
        private readonly float perfectRatio;
        private float heldSeconds;

        public Haggle(int marketValue, float limit, int tea, bool isBuying, float perfectRatio = PerfectRatio)
        {
            if (marketValue <= 0 || limit <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(limit), "Değer ve sınır sıfırdan büyük olmalı.");
            }

            this.marketValue = marketValue;
            this.perfectRatio = perfectRatio;
            Limit = limit;
            Tea = tea;
            IsBuying = isBuying;
            RawPrice = marketValue * (isBuying ? BuyingStartRatio : StartRatio);
        }

        public bool IsBuying { get; }

        /// <summary>Oyuncudan gizlidir; pazarlık bitince gösterilir ki bir sonrakine öğretsin.</summary>
        public float Limit { get; }
        public int LimitPrice => Math.Max(1, IsBuying ? (int)Math.Ceiling(Limit) : (int)Limit);
        public int Tea { get; private set; }
        public float RawPrice { get; private set; }
        public int Price => Math.Max(1, (int)Math.Round(RawPrice));

        /// <summary>Tuttukça hızlanır: risk zamanla büyür.</summary>
        public void Hold(float seconds)
        {
            heldSeconds += seconds;
            float speed = SlowSpeed + ((FastSpeed - SlowSpeed) * Math.Min(1f, heldSeconds / SecondsToFast));
            float step = marketValue * speed * seconds;
            RawPrice = IsBuying ? Math.Max(1f, RawPrice - (step * 0.6f)) : RawPrice + step;
        }

        /// <summary>1 sınırın kendisi, üstü fazla.</summary>
        public float Tension => IsBuying ? Limit / RawPrice : RawPrice / Limit;

        public HaggleResult Release()
        {
            heldSeconds = 0f;
            // Ekranda yazan tam sayı bağlayıcıdır; oyuncu görmediği küsurattan kaybetmez.
            bool isOver = IsBuying ? Price < LimitPrice : Price > LimitPrice;
            if (isOver)
            {
                Tea--;
                if (Tea <= 0)
                {
                    return HaggleResult.WalkedAway;
                }

                RawPrice = IsBuying ? Limit + ((marketValue - Limit) * 0.7f) + 1f : Limit * StepBack;
                return HaggleResult.Refused;
            }

            float ratio = IsBuying ? LimitPrice / (float)Price : Price / (float)LimitPrice;
            return ratio >= perfectRatio ? HaggleResult.Perfect : ratio >= GoodRatio ? HaggleResult.Good : HaggleResult.Cheap;
        }
    }
}
