#nullable enable
namespace Yawa.Economy
{
    /// <summary>Açılan binanın ticarete kattığı şey. Her binanınki ayrıdır ki hangisini önce açacağı bir karar olsun.</summary>
    public enum PerkKind
    {
        None,

        /// <summary>Her sabah depoya bedava mal gelir; ilk parti bina açılır açılmaz verilir.</summary>
        MorningGoods,

        /// <summary>Bütün söylentileri işi bilen biri söyler, kaynağı belirsiz dedikodu kalmaz.</summary>
        TrustedRumors,

        /// <summary>Bazı müşteriler önce bina sahibinin tezgâhına bakar. Birden çoksa toplanır.</summary>
        LoyalCustomers,

        /// <summary>İlan ücreti alınmaz.</summary>
        FreeListings,

        /// <summary>Toptancı daha ucuza verir.</summary>
        CheaperWholesale,
    }

    public sealed class BuildingPerk
    {
        public static readonly BuildingPerk None = new BuildingPerk(PerkKind.None, 0m);

        public BuildingPerk(PerkKind kind, decimal amount, string productId = "")
        {
            Kind = kind;
            Amount = amount;
            ProductId = productId;
        }

        public PerkKind Kind { get; }

        /// <summary>Sabah malında adet, müşteri ve toptancıda 0 ile 1 arası oran; ötekilerde 1.</summary>
        public decimal Amount { get; }

        /// <summary>Yalnızca sabah malında dolu.</summary>
        public string ProductId { get; }
    }
}
