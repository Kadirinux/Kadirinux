using System;
using System.Collections.Generic;

namespace Yawa.Bazaar.Core
{
    public enum CustomerKind { Dog, Mouse, Goat, Bear, Cat, Hen, Crow }

    /// <summary>
    /// Müşterinin yüzünde görünen ipuçları (0-1). Oyunun asıl becerisi bunları okumaktır:
    /// her huyun ipucu farklıdır ve oyuncu tanıdıkça sınırı daha iyi tahmin eder.
    /// </summary>
    public readonly struct Tell
    {
        public Tell(float worry, float sweat, float shake, float twitch)
        {
            Worry = worry;
            Sweat = sweat;
            Shake = shake;
            Twitch = twitch;
        }

        /// <summary>Kaş ve ağız: gülümsemeden somurtmaya.</summary>
        public float Worry { get; }
        public float Sweat { get; }
        public float Shake { get; }

        /// <summary>Göz seğirmesi; yalnızca poker suratlılarda.</summary>
        public float Twitch { get; }
    }

    public sealed class Temper
    {
        public Temper(CustomerKind kind, string name, string trait, string secret, float minGenerosity, float maxGenerosity, int tea, float hurrySeconds)
        {
            Kind = kind;
            Name = name;
            Trait = trait;
            Secret = secret;
            MinGenerosity = minGenerosity;
            MaxGenerosity = maxGenerosity;
            Tea = tea;
            HurrySeconds = hurrySeconds;
        }

        public CustomerKind Kind { get; }
        public string Name { get; }

        /// <summary>Tek kelimelik huy; isim etiketinde yazar.</summary>
        public string Trait { get; }

        /// <summary>Deftere, müşteri tanınınca yazılan ipucu.</summary>
        public string Secret { get; }
        public float MinGenerosity { get; }
        public float MaxGenerosity { get; }

        /// <summary>Sabır: kaç kez sınırı aşabilirsin.</summary>
        public int Tea { get; }

        /// <summary>0 ise acelesi yoktur.</summary>
        public float HurrySeconds { get; }

        /// <param name="tension">Fiyatın gizli sınıra oranı; 1 sınırın kendisi.</param>
        public Tell Read(float tension)
        {
            switch (Kind)
            {
                case CustomerKind.Goat:
                    // Erkenden telaş yapar, gerçekten sınıra gelince susar.
                    float drama = Ramp(tension, 0.42f, 0.56f) * (1f - Ramp(tension, 0.88f, 0.94f));
                    return new Tell(drama, drama, drama * 0.35f, 0f);
                case CustomerKind.Bear:
                    return new Tell(Ramp(tension, 0.92f, 1f) * 0.4f, 0f, 0f, Ramp(tension, 0.87f, 0.9f));
                case CustomerKind.Cat:
                    return new Tell(Ramp(tension, 0.74f, 0.95f), 0f, 0f, 0f);
                case CustomerKind.Hen:
                    return new Tell(Ramp(tension, 0.5f, 0.85f), Ramp(tension, 0.86f, 0.93f), Ramp(tension, 0.6f, 1f), 0f);
                default:
                    return new Tell(Ramp(tension, 0.55f, 0.85f), Ramp(tension, 0.8f, 0.92f), Ramp(tension, 0.92f, 1f) * 0.6f, 0f);
            }
        }

        private static float Ramp(float value, float from, float to) => Math.Max(0f, Math.Min(1f, (value - from) / (to - from)));

        private static readonly Temper[] All =
        {
            new Temper(CustomerKind.Dog, "Karabaş", "Dürüst", "Terlemeye başladıysa sınıra geldin.", 1.35f, 1.75f, 2, 0f),
            new Temper(CustomerKind.Mouse, "Cimcime", "Cimri", "Az öder ama yüzü yalan söylemez.", 1.05f, 1.35f, 2, 0f),
            new Temper(CustomerKind.Goat, "Nazlı", "Kaprisli", "Erkenden sızlanır. Sakinleştiği an gerçek sınırıdır.", 1.45f, 1.95f, 2, 0f),
            new Temper(CustomerKind.Bear, "Koca", "Poker surat", "Hiç renk vermez. Yalnızca gözü seğirir.", 1.5f, 2f, 2, 0f),
            new Temper(CustomerKind.Cat, "Paşa", "Zengin", "Çok öder. Kaşları çatılınca dur.", 1.9f, 2.7f, 1, 0f),
            new Temper(CustomerKind.Hen, "Acele", "Telaşlı", "Titremesi acelesindendir. Tere bak, oyalanma.", 1.4f, 1.8f, 1, 6f),
            new Temper(CustomerKind.Crow, "Kuruş", "Antikacı", "Fiyat inerken terlerse dibe yaklaştın.", 0.5f, 0.8f, 2, 0f),
        };

        public static IReadOnlyList<Temper> Everyone => All;
        public static Temper Get(CustomerKind kind) => All[(int)kind];
    }

    /// <summary>Tezgâha gelen tek bir müşteri ya da hazine satıcısı.</summary>
    public sealed class Customer
    {
        public Customer(CustomerKind kind, GoodId wish, float generosity, int tea, TreasureId? treasure = null)
        {
            Kind = kind;
            Wish = wish;
            Generosity = generosity;
            Tea = tea;
            Treasure = treasure;
        }

        public CustomerKind Kind { get; }
        public GoodId Wish { get; }
        public float Generosity { get; }

        /// <summary>Kalan çay; biterse müşteri kalkar.</summary>
        public int Tea { get; internal set; }

        /// <summary>Doluysa müşteri almaya değil, hazine satmaya gelmiştir.</summary>
        public TreasureId? Treasure { get; }
        public bool IsSeller => Treasure.HasValue;
        public Temper Temper => Temper.Get(Kind);
    }
}
