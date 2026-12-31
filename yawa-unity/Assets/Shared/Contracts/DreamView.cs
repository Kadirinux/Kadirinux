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

        public int Missing => Needed - Given;
    }

    /// <summary>Bir kasabalının hayali ve oyuncunun ona şimdiye dek verdikleri.</summary>
    public sealed class DreamView
    {
        public DreamView(string id, string personName, string placeName, string boostedProductId, int quotaBonus, IReadOnlyList<DreamNeedView> needs, bool isOpen, bool isCompleted, string placeDreamId = "", decimal points = 0m)
        {
            Id = id;
            PersonName = personName;
            PlaceName = placeName;
            BoostedProductId = boostedProductId;
            QuotaBonus = quotaBonus;
            Needs = needs;
            IsOpen = isOpen;
            IsCompleted = isCompleted;
            PlaceDreamId = placeDreamId;
            Points = points;
        }

        public string Id { get; }

        public string PersonName { get; }

        public string PlaceName { get; }

        /// <summary>Tamamlanınca toptan hakkı artan ürün; yoksa boş.</summary>
        public string BoostedProductId { get; }

        public int QuotaBonus { get; }

        public IReadOnlyList<DreamNeedView> Needs { get; }

        public bool IsOpen { get; }

        public bool IsCompleted { get; }

        /// <summary>Devam dileğinde, açılmış yerin hayali; ilk hayalde boş.</summary>
        public string PlaceDreamId { get; }

        /// <summary>Hepsi verilince kazanılacak sevgi puanı.</summary>
        public decimal Points { get; }

        /// <summary>0 ile 1 arası. Her ürün eşit sayılır; yoksa yüz ekmek üç arabanın emeğini gizler.</summary>
        public float Progress => Needs.Count == 0 ? 0f : Needs.Average(need => need.Given / (float)need.Needed);
    }
}
