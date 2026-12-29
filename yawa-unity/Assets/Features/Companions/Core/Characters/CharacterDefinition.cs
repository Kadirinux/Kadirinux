using System;

namespace Yawa.Companions.Core
{
    public enum CompanionId { Tombik, Telas, Hesna, Fiyaka }

    /// <summary>Bir karakterin kimliği ve hareket huyu. Çizimi <see cref="CharacterArtist"/> yapar.</summary>
    public sealed class CharacterDefinition
    {
        public CompanionId Id { get; }
        public string DisplayName { get; }
        public string Role { get; }

        /// <summary>Beklerkenki tempo; 1 olağan, büyük değerler daha kıpır kıpır.</summary>
        public float Energy { get; }
        public float RestingEyeOpen { get; }
        public Reaction Fidget { get; }

        /// <summary>Saniyede yazılan harf. Telaş hızlı, Hesna tane tane konuşur.</summary>
        public float LettersPerSecond { get; }

        /// <summary>İsim etiketinin ve balon vurgusunun rengi.</summary>
        public Ink Accent { get; }
        public Ink AccentLip { get; }

        private CharacterDefinition(CompanionId id, string displayName, string role, float energy, float restingEyeOpen,
            Reaction fidget, float lettersPerSecond, uint accent, uint accentLip)
        {
            Id = id;
            DisplayName = displayName;
            Role = role;
            Energy = energy;
            RestingEyeOpen = restingEyeOpen;
            Fidget = fidget;
            LettersPerSecond = lettersPerSecond;
            Accent = Ink.Hex(accent);
            AccentLip = Ink.Hex(accentLip);
        }

        /// <summary>Kadro dışı kişiler (müşteriler) için; huy yalnızca hareketi etkiler, adları çizen taraf bilir.</summary>
        public static CharacterDefinition Extra(float energy, float restingEyeOpen, Reaction fidget) =>
            new CharacterDefinition(CompanionId.Tombik, string.Empty, string.Empty, energy, restingEyeOpen, fidget, 40f, 0x3A2430, 0x3A2430);

        private static readonly CharacterDefinition[] All =
        {
            new CharacterDefinition(CompanionId.Tombik, "Tombik", "Pazarın eski esnafı, rehberin", 1.1f, 1f,
                Reaction.FidgetCheeks, 38f, 0xB84A00, 0x8A3600),
            new CharacterDefinition(CompanionId.Telas, "Telaş", "Haberci martı", 1.7f, 1.05f,
                Reaction.FidgetFeathers, 50f, 0xC2272D, 0x8E171C),
            new CharacterDefinition(CompanionId.Hesna, "Hesna Hanım", "Defterdar kaplumbağa", 0.6f, 0.72f,
                Reaction.FidgetGlasses, 27f, 0x3E7A1E, 0x2B5714),
            new CharacterDefinition(CompanionId.Fiyaka, "Fiyaka", "Pazarlıkçı tilki", 1f, 0.82f,
                Reaction.FidgetCoin, 36f, 0x7A3B8F, 0x562767)
        };

        public static int Count => All.Length;
        public static CharacterDefinition Get(CompanionId id) => All[(int)id];
    }
}
