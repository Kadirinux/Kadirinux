using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Shared.Contracts
{
    public sealed class DreamNeedView
    {
        public DreamNeedView(string productId, int needed, int given)
        {
            ProductId = productId;
            Needed = needed;
            Given = given;
        }

        public string ProductId { get; }

        public int Needed { get; }

        public int Given { get; }

        public int Missing => Math.Max(0, Needed - Given);
    }

    /// <summary>Açılan binanın ticarete kattığı şey.</summary>
    public enum PerkViewKind { None, MorningGoods, TrustedRumors, LoyalCustomers, FreeListings, CheaperWholesale }

    /// <summary>Bir kasabalının hayali ve oyuncunun ona şimdiye dek verdikleri.</summary>
    public sealed class DreamView
    {
        public DreamView(string id, string personName, string placeName, PerkViewKind perk, decimal perkAmount, string perkProductId, IReadOnlyList<DreamNeedView> needs, bool isOpen, bool isCompleted, string placeDreamId = "", decimal points = 0m)
        {
            Id = id;
            PersonName = personName;
            PlaceName = placeName;
            Perk = perk;
            PerkAmount = perkAmount;
            PerkProductId = perkProductId;
            Needs = needs;
            IsOpen = isOpen;
            IsCompleted = isCompleted;
            PlaceDreamId = placeDreamId;
            Points = points;
        }

        public string Id { get; }

        public string PersonName { get; }

        public string PlaceName { get; }

        public PerkViewKind Perk { get; }

        /// <summary>Sabah malında adet, müşteri ve toptancıda 0 ile 1 arası oran.</summary>
        public decimal PerkAmount { get; }

        /// <summary>Sabah bırakılan mal; başka katkılarda boş.</summary>
        public string PerkProductId { get; }

        public IReadOnlyList<DreamNeedView> Needs { get; }

        public bool IsOpen { get; }

        public bool IsCompleted { get; }

        /// <summary>Devam dileğinde, açılmış yerin hayali; ilk hayalde boş.</summary>
        public string PlaceDreamId { get; }

        /// <summary>Hepsi verilince kazanılacak sevgi puanı.</summary>
        public decimal Points { get; }

        /// <summary>0 ile 1 arası. Her ürün eşit sayılır; yoksa yüz ekmek üç arabanın emeğini gizler.</summary>
        public float Progress => Needs.Count == 0 ? 0f : Needs.Average(need => Math.Min(1f, need.Given / (float)need.Needed));
    }
}
