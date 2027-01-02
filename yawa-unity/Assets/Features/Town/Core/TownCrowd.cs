using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Yawa.Town.Core
{
    /// <summary>Bir insanın ya da kasanın mahalledeki duruşu. Ölçek 0 ise görünmez.</summary>
    public readonly struct TownPose
    {
        public TownPose(Vector3 position, float turn, float scale = 1f)
        {
            Position = position;
            Turn = turn;
            Scale = scale;
        }

        public static TownPose Hidden => default;

        public Vector3 Position { get; }

        /// <summary>Y ekseninde dönüş, radyan.</summary>
        public float Turn { get; }

        public float Scale { get; }

        public bool IsVisible => Scale > 0f;
    }

    /// <summary>Kıyafet, ten ve saç rengi (0xRRGGBB).</summary>
    public readonly struct TownOutfit
    {
        public TownOutfit(int coat, int skin, int hair)
        {
            Coat = coat;
            Skin = skin;
            Hair = hair;
        }

        public int Coat { get; }

        public int Skin { get; }

        public int Hair { get; }
    }

    /// <summary>
    /// Sokaktaki hareket. Kalabalık süs değildir: dükkân önündeki kasalar arzı, kuyruk talebi gösterir,
    /// kürsüde sezonun ilk üçü durur, satışta tezgâha müşteri gelir.
    /// </summary>
    public sealed class TownCrowd
    {
        public const int MAX_QUEUE = 9;
        public const int MAX_CRATES = 8;
        public const int PODIUM_SIZE = 3;

        private const int WALKER_COUNT = 34;
        private const int SHOPPER_COUNT = 4;
        private const float CRATES_PER_DAY_OF_DEMAND = 4f;
        private const float QUEUE_WHEN_BALANCED = MAX_QUEUE / 2f;
        private const float LEAST_DAYS = 0.4f;
        private const float STREET_START = -7f;
        private const float STREET_END = 43f;
        private const float SIDEWALK_OFFSET = 1.4f;
        private const float SHOPPING_SECONDS = 3.4f;
        private const int WALKER_SEED = 97;

        private readonly List<Walker> walkers = new List<Walker>();
        private readonly List<Shopper> shoppers = new List<Shopper>();
        private readonly TownPlace[] shops = TownLayout.Places.Where(place => !place.IsLandmark).ToArray();
        private readonly TownPlace shop = TownLayout.Places.First(place => place.Id == TownLayout.SHOP);
        private readonly TownPlace square = TownLayout.Places.First(place => place.Id == TownLayout.SQUARE);
        private readonly int[] queues;
        private readonly TownPose[] people;
        private readonly TownPose[] crates;
        private readonly TownOutfit[] outfits;
        private int podiumCount;
        private float time;

        public TownCrowd()
        {
            queues = new int[shops.Length];
            crates = new TownPose[shops.Length * MAX_CRATES];
            people = new TownPose[PodiumStart + PODIUM_SIZE];
            outfits = Enumerable.Range(0, people.Length).Select(index => Dress(index, TownPalette.COATS[index * 5 % TownPalette.COATS.Length])).ToArray();

            // Sabit tohum: kalabalık her açılışta aynı düzenle başlar, sınamada da öngörülebilir olur.
            var random = new Random(WALKER_SEED);
            for (int i = 0; i < WALKER_COUNT; i++)
            {
                walkers.Add(new Walker(i % 2 == 0, random));
            }

            Advance(0f);
        }

        public IReadOnlyList<TownPose> People => people;

        public IReadOnlyList<TownOutfit> Outfits => outfits;

        public IReadOnlyList<TownPose> Crates => crates;

        private int ShopperStart => WALKER_COUNT + (shops.Length * MAX_QUEUE);

        private int PodiumStart => ShopperStart + SHOPPER_COUNT;

        /// <summary>Tezgâhlardaki adet ve günlük müşteri, kasa ve kuyruğa dönüşür.</summary>
        public void SetMarket(string productId, int supply, int dailyDemand)
        {
            int index = Array.FindIndex(shops, place => place.Id == productId);
            if (index < 0)
            {
                return; // Koleksiyon ürününün mahallede dükkânı yok.
            }

            float days = supply / (float)Math.Max(1, dailyDemand);
            int crateCount = supply <= 0 ? 0 : Math.Clamp((int)MathF.Round(days * CRATES_PER_DAY_OF_DEMAND), 1, MAX_CRATES);
            queues[index] = Math.Clamp((int)MathF.Round(QUEUE_WHEN_BALANCED / Math.Max(LEAST_DAYS, days)), 1, MAX_QUEUE);
            for (int i = 0; i < MAX_CRATES; i++)
            {
                var local = new Vector3(-2.9f + (i % 2 * 0.8f), i / 4 * 0.5f, 0.6f + (i % 4 / 2 * 0.8f));
                float crookedness = ((i * 7 % 5) - 2) * 0.06f;
                crates[(index * MAX_CRATES) + i] = i < crateCount ? new TownPose(shops[index].ToTown(local), crookedness) : TownPose.Hidden;
            }
        }

        /// <summary>Kürsüdekiler birinciden üçüncüye. Oyuncunun kıyafeti her zaman aynı renktir ki kendini bulsun.</summary>
        public void SetPodium(IReadOnlyList<bool> isPlayer)
        {
            podiumCount = Math.Min(PODIUM_SIZE, isPlayer.Count);
            for (int i = 0; i < podiumCount; i++)
            {
                int coat = isPlayer[i] ? TownPalette.PLAYER_COAT : TownPalette.COATS[((i * 3) + 1) % TownPalette.COATS.Length];
                outfits[PodiumStart + i] = Dress(PodiumStart + i, coat);
            }
        }

        /// <summary>Tezgâhın verilen gözüne bir müşteri yollar. Dördü birden gelmişse yenisi beklemeden geçilir.</summary>
        public void SendShopper(int stallIndex)
        {
            if (shoppers.Count < SHOPPER_COUNT)
            {
                shoppers.Add(new Shopper(TownLayout.StallSlots[Math.Clamp(stallIndex, 0, TownLayout.StallSlots.Count - 1)].X));
            }
        }

        public void Advance(float seconds)
        {
            time += seconds;
            for (int i = 0; i < walkers.Count; i++)
            {
                people[i] = walkers[i].Advance(seconds, time);
            }

            PlaceQueues();
            PlaceShoppers(seconds);
            PlacePodium();
        }

        private static TownOutfit Dress(int index, int coat) =>
            new TownOutfit(coat, TownPalette.SKINS[index % TownPalette.SKINS.Length], TownPalette.HAIRS[index * 3 % TownPalette.HAIRS.Length]);

        private void PlaceQueues()
        {
            for (int k = 0; k < shops.Length; k++)
            {
                for (int i = 0; i < MAX_QUEUE; i++)
                {
                    // İlk üç kişi kapıdan dışarı, gerisi kaldırım boyunca dizilir.
                    var local = new Vector3(0.5f + (i % 2 * 0.16f) + (Math.Max(0, i - 3) * 0.5f), Math.Max(0f, MathF.Sin((time * 2.4f) + (i * 1.9f) + k)) * 0.05f, 2.3f + (Math.Min(i, 3) * 0.52f));
                    people[WALKER_COUNT + (k * MAX_QUEUE) + i] = i < queues[k] ? new TownPose(shops[k].ToTown(local), shops[k].Turn + MathF.PI) : TownPose.Hidden;
                }
            }
        }

        private void PlaceShoppers(float seconds)
        {
            foreach (Shopper shopper in shoppers)
            {
                shopper.Progress += seconds / SHOPPING_SECONDS;
            }

            shoppers.RemoveAll(shopper => shopper.Progress >= 1f);
            for (int i = 0; i < SHOPPER_COUNT; i++)
            {
                people[ShopperStart + i] = i < shoppers.Count ? PlaceShopper(shoppers[i]) : TownPose.Hidden;
            }
        }

        private TownPose PlaceShopper(Shopper shopper)
        {
            // Yaklaşır, tezgâhta durur, uzaklaşır.
            const float ARRIVED = 0.35f, LEAVING = 0.6f;
            float t = shopper.Progress;
            float away = t < ARRIVED ? 1f - (t / ARRIVED) : t < LEAVING ? 0f : -(t - LEAVING) / (1f - LEAVING);
            float hop = MathF.Abs(MathF.Sin(time * 9f)) * (away != 0f ? 0.1f : 0.03f);
            float turn = shop.Turn + (away == 0f ? MathF.PI : -MathF.PI / 2f);
            return new TownPose(shop.ToTown(new Vector3(shopper.StallX + (away * 4.4f), hop, 2.55f + (MathF.Abs(away) * 1.5f))), turn, 1.25f);
        }

        private void PlacePodium()
        {
            for (int i = 0; i < PODIUM_SIZE; i++)
            {
                float hop = i == 0 ? MathF.Abs(MathF.Sin(time * 3f)) * 0.12f : 0f;
                people[PodiumStart + i] = i < podiumCount
                    ? new TownPose(square.ToTown(TownLayout.PodiumSlots[i] + new Vector3(0f, hop, 0f)), square.Turn, 1.45f)
                    : TownPose.Hidden;
            }
        }

        private sealed class Shopper
        {
            public Shopper(float stallX) => StallX = stallX;

            public float StallX { get; }

            public float Progress { get; set; }
        }

        private sealed class Walker
        {
            private readonly bool isAlongX;
            private readonly float line;
            private readonly float speed;
            private readonly float phase;
            private float at;

            public Walker(bool isAlongX, Random random)
            {
                this.isAlongX = isAlongX;
                line = ((random.Next(5) - 0.5f) * TownLayout.BLOCK) + (random.Next(2) == 0 ? -SIDEWALK_OFFSET : SIDEWALK_OFFSET);
                at = STREET_START + ((float)random.NextDouble() * (STREET_END - STREET_START));
                speed = (0.8f + ((float)random.NextDouble() * 0.7f)) * (random.Next(2) == 0 ? 1f : -1f);
                phase = (float)random.NextDouble() * 6f;
            }

            public TownPose Advance(float seconds, float time)
            {
                at += speed * seconds;
                if (at > STREET_END)
                {
                    at = STREET_START;
                }
                else if (at < STREET_START)
                {
                    at = STREET_END;
                }

                float hop = MathF.Abs(MathF.Sin((time * 7f * MathF.Abs(speed)) + phase)) * 0.09f;
                float turn = speed > 0f ? 0f : MathF.PI;
                return isAlongX
                    ? new TownPose(new Vector3(at, hop, line), turn + (MathF.PI / 2f))
                    : new TownPose(new Vector3(line, hop, at), turn);
            }
        }
    }
}
